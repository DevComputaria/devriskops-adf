"""Execute approved containment only via a local port-forward to the dedicated lab."""
import datetime
import json
import os
import time
import uuid
from demo import post, verify_live

if __name__ == "__main__":
    if os.environ.get("ADF_CONFIRM_LIVE_LAB") != "adf-lab/adf-quarantine-target":
        raise SystemExit("Explicit authorization for disposable target required")
    nonce=uuid.uuid4().hex
    now=datetime.datetime.now(datetime.timezone.utc).isoformat()
    case=post("/events",dict(eventId=nonce,occurredAt=now,domain="deception",kind="honeytoken_used",assetId="lab-api",correlationId=nonce,count=1))
    route="/cases/"+case["id"]
    post(route+"/investigate",{})
    p=post(route+"/propose",{"ttlSeconds":120,"mode":"kubernetes-lab"})["proposal"]
    assert p["scope"].startswith("kubernetes/adf-lab/adf-quarantine-target/")
    print("Case:",case["id"],"Scope:",p["scope"],flush=True)
    # Human must approve; no automatic reviewer token use without opt-in + manual checkpoint.
    if input("Confirm reviewer approval for this disposable target (type APPROVE): ")!="APPROVE":
        raise SystemExit("Not approved")
    a=post(route+"/approve",{"proposalId":p["id"],"binding":p["binding"]},"reviewer")
    assert a["stage"]=="authorized",a
    action=post(route+"/execute-live",{"proposalId":p["id"]},"reviewer")
    assert action["liveAction"]["state"]=="applied",action
    for _ in range(15):
        v=verify_live(route+"/verify-live")
        if v is not None and v["verification"]["status"]=="live-replica-count-verified":
            print(json.dumps(v["liveAction"],indent=2));break
        time.sleep(2)
    else: raise SystemExit("Verification pending; inspect case and TTL rollback")
    print("Use reviewer rollback-live now, or observe automatic TTL rollback.")
