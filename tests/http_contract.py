"""ADF-001 HTTP integration suite. Starts only a disposable local API and OPA stub."""
import datetime as dt
import hashlib
import http.client
import http.server
import json
import os
from pathlib import Path
import re
import secrets
import socket
import subprocess
import tempfile
import threading
import time
import uuid

ROOT = Path(__file__).resolve().parents[1]
API = ROOT / "src/Adf.Api/bin/Release/net10.0/Adf.Api.dll"
UTC = dt.timezone.utc

class OpaStub(http.server.ThreadingHTTPServer):
    mode = "allow"
    calls = 0

class OpaHandler(http.server.BaseHTTPRequestHandler):
    def log_message(self, *_args):
        pass

    def response(self, status, body):
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        self.response(200 if self.path == "/health" else 404, b"{}")

    def do_POST(self):
        if self.path != "/v1/data/adf/response/allow":
            self.response(404, b"{}")
            return
        # HttpClient.PostAsJsonAsync can stream with Transfer-Encoding: chunked.
        # Bound the test fixture's reader and accept both standard HTTP framings.
        limit = 16384
        try:
            if self.headers.get("Transfer-Encoding", "").lower() == "chunked":
                body = bytearray()
                while True:
                    size = int(self.rfile.readline(128).split(b";", 1)[0].strip(), 16)
                    if size < 0 or len(body) + size > limit:
                        raise ValueError("oversized chunk")
                    if size == 0:
                        if self.rfile.readline(128) != b"\r\n":
                            raise ValueError("unexpected trailer")
                        break
                    chunk = self.rfile.read(size)
                    if len(chunk) != size or self.rfile.read(2) != b"\r\n":
                        raise ValueError("invalid chunk")
                    body.extend(chunk)
            else:
                length = int(self.headers.get("Content-Length", "0"))
                if not 0 < length <= limit:
                    raise ValueError("invalid content length")
                body = self.rfile.read(length)
            if not isinstance(json.loads(body).get("input"), dict):
                raise ValueError("missing policy input")
        except (ValueError, TypeError, AttributeError):
            self.response(400, b'{}')
            return
        self.server.calls += 1
        mode = self.server.mode
        status, body = {
            "allow": (200, b'{"result":true}'),
            "deny": (200, b'{"result":false}'),
            "undefined": (200, b'{}'),
            "malformed": (200, b'not-json'),
            "error": (503, b'{}'),
        }[mode]
        self.response(status, body)

def seed_expired_case(journal):
    """Test fixture only: one synthetic, already-expired proposal in a fresh journal."""
    case_id = uuid.uuid4().hex
    event_id = uuid.uuid4().hex
    past = dt.datetime.now(UTC) - dt.timedelta(minutes=15)
    proposal = dict(Id=uuid.uuid4().hex, CaseId=case_id, Target="lab-api",
                    Action="temporary-containment", Mode="simulate", PolicyVersion="lab-v1",
                    RequestedBy="analyst", ExpiresAt=(past + dt.timedelta(minutes=10)).isoformat(),
                    TtlSeconds=30)
    payload = json.dumps(dict(Id=case_id, CorrelationId=event_id, AssetId="lab-api",
                              Stage="proposed", Events=[dict(EventId=event_id,
                                  OccurredAt=past.isoformat(), Domain="deception", Kind="honeytoken_used",
                                  AssetId="lab-api", CorrelationId=event_id, Count=1)],
                              Proposal=proposal), separators=(",", ":"))
    previous = "0" * 64
    digest = hashlib.sha256(f"1\n{previous}\n{payload}".encode()).hexdigest()
    journal.write_text(json.dumps(dict(Sequence=1, Previous=previous, Payload=payload, Hash=digest)) + "\n",
                       encoding="utf-8")
    return case_id

class Contract:
    def __init__(self, port, tokens, journal):
        self.port, self.tokens, self.journal = port, tokens, journal
        self.checks = 0
        self.correlation_ids = set()

    def call(self, method, path, payload=None, actor="analyst", status=200,
             reason=None, case_id=None, stage=None, raw=None, content_type="application/json"):
        # Never allow arbitrary hosts. Do not log authorization headers or payloads.
        headers = {"X-ADF-Correlation-Id": "untrusted-correlation"}
        if actor is not None:
            headers["X-ADF-Token"] = self.tokens.get(actor, "invalid-test-token")
        body = raw if raw is not None else json.dumps(payload).encode() if payload is not None else None
        if body is not None:
            headers["Content-Type"] = content_type
        with_connection = http.client.HTTPConnection("127.0.0.1", self.port, timeout=10)
        try:
            with_connection.request(method, path, body=body, headers=headers)
            response = with_connection.getresponse()
            actual = response.status
            header = response.getheader("X-ADF-Correlation-Id")
            data = response.read()
        finally:
            with_connection.close()
        assert actual == status, f"{method} {path}: expected {status}, got {actual}"
        assert header and re.fullmatch(r"[0-9a-f]{32}", header)
        assert header not in self.correlation_ids, "correlation identifier reused"
        self.correlation_ids.add(header)
        result = json.loads(data)
        if reason is not None:
            assert set(result) == {"error", "reasonCode", "caseId", "correlationId", "stage"}, result
            assert result["reasonCode"] == reason, result
            assert result["caseId"] == case_id and result["stage"] == stage, result
            assert result["correlationId"] == header and result["error"], result
            assert all(t.encode() not in data for t in self.tokens.values())
            assert b"untrusted-correlation" not in data and b"DO_NOT_ECHO" not in data
        self.checks += 1
        return result

    def post(self, path, payload=None, **kw):
        return self.call("POST", path, {} if payload is None else payload, **kw)

    def latest(self, case_id):
        snapshots = (json.loads(json.loads(line)["Payload"])
                     for line in self.journal.read_text(encoding="utf-8").splitlines())
        return [s for s in snapshots if s["Id"] == case_id][-1]

    def case(self, asset="lab-api", kind="honeytoken_used", domain="deception"):
        nonce = uuid.uuid4().hex
        ev = dict(eventId=nonce, occurredAt=dt.datetime.now(UTC).isoformat(),
                  domain=domain, kind=kind, assetId=asset, correlationId=nonce, count=1)
        snapshot = self.post("/events", ev)
        return "/cases/" + snapshot["id"], snapshot["id"], ev

    def propose(self, asset="lab-api"):
        path, cid, ev = self.case(asset)
        self.post(path + "/investigate")
        proposal = self.post(path + "/propose", {"ttlSeconds": 30})["proposal"]
        return path, cid, proposal, ev

    def approve(self, path, proposal, **kw):
        return self.post(path + "/approve", {"proposalId": proposal["id"], "binding": proposal["binding"]},
                         actor="reviewer", **kw)

    def denied(self, path, cid, proposal, status=403, reason="POLICY_DENIED"):
        self.approve(path, proposal, status=status, reason=reason, case_id=cid, stage="denied")
        saved = self.latest(cid)
        assert saved["Stage"] == "denied" and not saved["Decision"]["Allowed"]
        assert saved["Approval"] is None and saved["Simulation"] is None and saved["LiveAction"] is None
        assert self.call("GET", path)["stage"] == "denied"

    def run(self, opa, expired):
        # Auth errors are not case decisions; no fabricated case identifier.
        self.call("GET", "/cases", actor=None, status=401, reason="AUTHENTICATION_REQUIRED")
        self.call("GET", "/cases", actor="invalid", status=401, reason="AUTHENTICATION_REQUIRED")
        self.call("GET", "/cases/" + uuid.uuid4().hex, status=404, reason="NOT_FOUND")
        self.post("/events", actor="reviewer", status=403, reason="ROLE_FORBIDDEN")
        self.post("/events", raw=b'{"invalid": "DO_NOT_ECHO"', status=400, reason="INVALID_REQUEST")
        self.post("/events", {"unexpected": "DO_NOT_ECHO"}, status=400, reason="INVALID_REQUEST")
        self.post("/events", raw=b"{}", content_type="text/plain", status=415, reason="UNSUPPORTED_MEDIA_TYPE")
        self.post("/events", {}, status=400, reason="INVALID_REQUEST")

        path, cid, ev = self.case()
        self.post("/events", dict(ev, count=2), status=409, reason="STATE_CONFLICT")
        self.post(path + "/propose", {"ttlSeconds": 30}, status=409, reason="STATE_CONFLICT", case_id=cid)
        self.post(path + "/investigate")
        for ttl in (4, 301):
            self.post(path + "/propose", {"ttlSeconds": ttl}, status=400, reason="INVALID_REQUEST", case_id=cid)
        self.post(path + "/propose", {"ttlSeconds": 30, "mode": "unknown"}, status=400,
                  reason="INVALID_REQUEST", case_id=cid)
        self.post(path + "/propose", {"ttlSeconds": 30, "mode": "kubernetes-lab"}, status=409,
                  reason="STATE_CONFLICT", case_id=cid)
        self.post(path + "/propose", {"ttlSeconds": 30}, actor="reviewer", status=403, reason="ROLE_FORBIDDEN")
        proposal = self.post(path + "/propose", {"ttlSeconds": 30})["proposal"]
        body = {"proposalId": proposal["id"], "binding": proposal["binding"]}
        for suffix in ("/approve", "/approve/", "/execute", "/execute-live", "/rollback", "/rollback-live"):
            self.post(path + suffix, body, status=403, reason="ROLE_FORBIDDEN")
        self.post(path + "/approve", {"proposalId": proposal["id"]}, actor="reviewer",
                  status=400, reason="INVALID_REQUEST", case_id=cid)
        self.post(path + "/approve", dict(body, binding="incorrect"), actor="reviewer",
                  status=409, reason="STATE_CONFLICT", case_id=cid)
        self.post(path + "/execute", {"proposalId": proposal["id"]}, actor="reviewer",
                  status=409, reason="STATE_CONFLICT", case_id=cid)
        assert self.latest(cid)["Stage"] == "proposed"
        assert self.approve(path, proposal)["stage"] == "authorized"
        self.approve(path, proposal, status=409, reason="STATE_CONFLICT", case_id=cid)
        self.post(path + "/execute-live", {"proposalId": proposal["id"]}, actor="reviewer",
                  status=409, reason="STATE_CONFLICT", case_id=cid)
        execution = self.post(path + "/execute", {"proposalId": proposal["id"]}, actor="reviewer")
        assert execution["simulation"]["result"] == "dry-run-only"
        repeat = self.post(path + "/execute", {"proposalId": proposal["id"]}, actor="reviewer")
        assert repeat["simulation"] == execution["simulation"]
        verified = self.post(path + "/verify")
        assert verified["verification"]["status"] == "simulation-record-verified"
        rollback = self.post(path + "/rollback", actor="reviewer")
        assert rollback["stage"] == "rolled-back" and rollback["simulation"]["rolledBack"]

        # Local target and expired proposal veto before consulting OPA.
        path, cid, proposal, ev = self.propose("lab-unapproved")
        before = opa.calls
        self.denied(path, cid, proposal)
        assert opa.calls == before
        assert self.post("/events", ev)["stage"] == "denied"  # idempotent ingestion, not a new policy decision
        path = "/cases/" + expired
        proposal = self.call("GET", path)["proposal"]
        self.denied(path, expired, proposal)
        assert opa.calls == before

        # OPA's existing decision deliberately groups explicit veto, missing and error.
        for mode in ("deny", "undefined", "malformed", "error"):
            opa.mode = mode
            path, cid, proposal, _ = self.propose()
            self.denied(path, cid, proposal)
        opa.mode = "allow"
        path, cid, proposal, _ = self.propose()
        assert self.approve(path, proposal)["stage"] == "authorized"
        opa.mode = "deny"
        self.post(path + "/execute", {"proposalId": proposal["id"]}, actor="reviewer",
                  status=403, reason="POLICY_DENIED", case_id=cid, stage="denied")
        saved = self.latest(cid)
        assert saved["Stage"] == "denied" and not saved["Decision"]["Allowed"] and saved["Simulation"] is None
        assert self.call("GET", path)["stage"] == "denied"
        opa.mode = "allow"

def main():
    assert API.is_file(), "Build src/Adf.Api in Release before running this test"
    with tempfile.TemporaryDirectory(prefix="adf-http-contract-") as directory:
        base = Path(directory)
        journal = base / "cases.jsonl"
        expired = seed_expired_case(journal)
        tokens = {role: secrets.token_hex(24) for role in ("analyst", "reviewer")}
        with OpaStub(("127.0.0.1", 0), OpaHandler) as opa:
            worker = threading.Thread(target=opa.serve_forever, daemon=True)
            worker.start()
            with socket.socket() as reserved:
                reserved.bind(("127.0.0.1", 0))
                port = reserved.getsockname()[1]
            env = {k: v for k, v in os.environ.items()
                   if not k.startswith(("ADF_", "OTEL_", "ASPNETCORE_"))}
            env.update(ADF_LAB_MODE="true", ADF_ACTION_MODE="disabled",
                       ADF_ANALYST_TOKEN=tokens["analyst"], ADF_REVIEWER_TOKEN=tokens["reviewer"],
                       ADF_LISTEN=f"http://127.0.0.1:{port}", ADF_JOURNAL=str(journal),
                       ADF_OPA_URL=f"http://127.0.0.1:{opa.server_port}/v1/data/adf/response/allow",
                       ADF_CONTEXT_MODE="disabled", ADF_ADVISOR_MODE="disabled",
                       ASPNETCORE_ENVIRONMENT="Production", DOTNET_ENVIRONMENT="Production",
                       NO_PROXY="127.0.0.1,localhost")
            log_path = base / "api.log"
            with log_path.open("wb") as log:
                process = subprocess.Popen(["dotnet", str(API)], cwd=ROOT, env=env,
                                           stdout=log, stderr=subprocess.STDOUT)
                try:
                    suite = Contract(port, tokens, journal)
                    for _ in range(60):
                        if process.poll() is not None:
                            raise AssertionError("Disposable API exited before readiness")
                        try:
                            suite.call("GET", "/health/read", actor=None)
                            break
                        except (OSError, AssertionError, json.JSONDecodeError):
                            time.sleep(0.5)
                    else:
                        raise AssertionError("Disposable API did not become ready")
                    suite.run(opa, expired)
                    # True connection failure after the stub stops, not just a 503 response.
                    opa.shutdown()
                    opa.server_close()
                    worker.join(timeout=5)
                    path, cid, proposal, _ = suite.propose()
                    suite.denied(path, cid, proposal)
                    suite.call("GET", "/health/read", actor=None, status=503, reason="SERVICE_UNAVAILABLE")
                    print(f"{suite.checks} real HTTP contract responses checked; journal and fail-closed assertions passed")
                finally:
                    process.terminate()
                    try:
                        process.wait(timeout=10)
                    except subprocess.TimeoutExpired:
                        process.kill()
                        process.wait()
                    # Check actual logs without printing secrets or request bodies.
                    logged = log_path.read_bytes()
                    assert all(t.encode() not in logged for t in tokens.values()), "credential logged"
                    assert b"DO_NOT_ECHO" not in logged, "invalid input leaked to logs"
                    if worker.is_alive():
                        opa.shutdown()
                        worker.join(timeout=5)

if __name__ == "__main__":
    main()
