# DevRiskOps ADF — Agentic Defensive Framework

**v0.2.0 — governed defensive lab with optional real Kubernetes containment.** A governed, evidence-first implementation of the planner / investigator / policy / response / verification pattern. No offensive execution, actual firewall changes, unrestricted workload mutation, credential revocation, unrestricted tool calling or production access.

## Quick start

Requires .NET SDK 10 and Python 3 (demo client). Set two distinct lab secrets (at least 24 characters); do not reuse production credentials. Example below uses local shell-generated tokens.

```sh
export ADF_LAB_MODE=true
export ADF_ANALYST_TOKEN="$(python3 -c 'import secrets; print(secrets.token_hex(24))')"
export ADF_REVIEWER_TOKEN="$(python3 -c 'import secrets; print(secrets.token_hex(24))')"
dotnet run --project src/Adf.Api
```

In a second shell with the same two environment variables:

```sh
python3 fixtures/demo.py
```

The demo submits synthetic web and identity events, investigates, proposes a bounded dry run on the allowlisted lab asset, approves with the reviewer credential, simulates and verifies the record. The API defaults to localhost:8080 and requires explicit lab mode. Health endpoints are unauthenticated; other endpoints require X-ADF-Token. The journal defaults to data/cases.jsonl. For a clean demo use a fresh ADF_JOURNAL path. No LLM subscription or cloud credentials are needed.

## Validate

```sh
dotnet build src/Adf.Api/Adf.Api.csproj -c Release
dotnet run --project tests/Adf.Tests/Adf.Tests.csproj -c Release
dotnet run --project tests/Adf.Phase2.Tests/Adf.Phase2.Tests.csproj -c Release
dotnet run --project tests/Adf.HttpContract.Tests/Adf.HttpContract.Tests.csproj -c Release
python3 tests/http_contract.py
opa test policies -v
```

Tests are executable assertions (nonzero exit on failure), not a claim of an external test runner. CI uses GitHub Actions; Azure DevOps template builds/runs .NET checks. The authoring environment did not provide .NET SDK, Docker or OPA; GitHub Actions is the source of runtime validation. CI includes a localhost API smoke test.

## API

| Method / path | Actor | Result |
|---|---|---|
| POST /events | analyst | normalized event and case |
| GET /cases, GET /cases/{id} | either | case evidence |
| POST /cases/{id}/investigate | analyst | assessment |
| POST /cases/{id}/propose | analyst | bound proposal, ttlSeconds |
| POST /cases/{id}/approve | reviewer | proposalId and binding |
| POST /cases/{id}/execute | reviewer | simulation, proposalId |
| POST /cases/{id}/verify | analyst | independent journal consistency check |
| POST /cases/{id}/rollback | reviewer | simulated rollback |
| GET /health/start, /health/live, /health/read | any | health |
| GET /info, /diag | either | redacted metadata |

**HTTP contract change (ADF-001, unreleased v0.2.1 work):** successful operations retain the original snapshot; policy-denied transitions return 403, invalid state/binding returns 409, invalid input returns 400, and distinguishable dependency failures return 503. Error responses provide `error`, `reasonCode`, `caseId`, server-generated `correlationId` and `stage` when available, without returning the evidence snapshot. Authorized GET of a denied case remains 200; use GET to inspect its persisted decision. Readback pending/drift returns 409 with `VERIFICATION_PENDING`; repeat only the independent readback, never an uncertain action. See [API contract](docs/API-HTTP-CONTRACT.md). Simulation does not change external controls; Kubernetes lab execution remains explicit opt-in and disabled by default.

## Seven planes

- **Perception:** strict normalized event contract; synthetic fixtures.
- **Knowledge:** case context and evidence IDs; read-only Wazuh, Elastic and TEA adapters; graph deferred.
- **Reasoning:** bounded planner, typed deterministic workers and rule correlation with recorded worker executions.
- **Governance:** role separation, allowlisted target, policy version, proposal-bound approval and expiry; optional OPA additional veto.
- **Action:** simulated containment by default; explicit Kubernetes lab Scale action, verification and rollback.
- **Verification:** independent simulation consistency check or Kubernetes Scale readback for the live lab.
- **Learning:** replayable journal; supervised improvement, no self-modifying policies.

By default local policy is enforced. To require OPA as a second gate, launch an operator-controlled OPA instance with policies/ and set ADF_OPA_URL to its /v1/data/adf/response/allow decision endpoint. Missing/invalid results fail closed. The endpoint is operator configuration, not event/model input.

## Phase 2 documentation

- [Testes e devcontainer](docs/TESTING.md)
- [Modo de uso e operação](docs/USAGE.md)
- [Infraestrutura e laboratório de contenção real](docs/INFRASTRUCTURE.md)
- [AWS EKS](docs/DEPLOY-AWS-EKS.md)
- [GCP GKE](docs/DEPLOY-GCP-GKE.md)
- [GCP Cloud Run](docs/DEPLOY-GCP-CLOUD-RUN.md)

## Documentation

- [Architecture and boundaries](docs/ARCHITECTURE.md)
- [HTTP API contract](docs/API-HTTP-CONTRACT.md)
- [Changelog](CHANGELOG.md)
- [Roadmap and maturity gates](docs/ROADMAP.md)
- [Engineering backlog and GitHub issues](docs/BACKLOG.md)
- [Work plan](docs/WORK-PLAN.md)
- [Original Phase 3 — Agent Orchestration](docs/PHASE-3-AGENT-ORCHESTRATION.md)
- [First Codex task — ADF-001](docs/tasks/ADF-001-CODEX.md)
- [Detection catalog](detection/catalog.yaml)
- [Agent manifests](agents/catalog.yaml)
- [Integration contracts](integrations/README.md)
- [Security model](SECURITY.md)
- [Acceptance matrix](docs/ACCEPTANCE.md)
- [Demo](fixtures/demo.py)

Docker Compose is a disposable lab with a tmpfs journal; use the host run with a local persistent journal for replay testing. It binds the published port to loopback. Do not deploy this as a production SOC. A license has not been selected; public visibility does not grant an open-source license.

## Knowledge Pack 1.0.0 — Playbook & Policy as Code

34 structured defensive investigation playbooks, MITRE ATT&CK/Engage references, collection contracts, independent evidence gates, offline OPA review and tests. This content layer does not enable new active responses. See [catalog index](playbooks/INDEX.md), [knowledge pack](docs/KNOWLEDGE-PACKS.md) and [evidence collection](docs/EVIDENCE-COLLECTION.md).
