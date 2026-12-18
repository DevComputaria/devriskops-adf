"""CI-only acceptance: real mutations restricted to the runner's disposable adf-ci kind cluster."""
import datetime
import subprocess
import time
import uuid
from demo import post, verify_live

if __name__ == "__main__":
    assert subprocess.check_output(["kubectl","config","current-context"],text=True).strip()=="kind-adf-ci"
    nonce=uuid.uuid4().hex
    c=post("/events",dict(eventId=nonce,occurredAt=datetime.datetime.now(datetime.timezone.utc).isoformat(),
                          domain="deception",kind="honeytoken_used",assetId="lab-api",correlationId=nonce,count=1))
    base="/cases/"+c["id"]
    post(base+"/investigate",{})
    p=post(base+"/propose",{"ttlSeconds":120,"mode":"kubernetes-lab"})["proposal"]
    assert post(base+"/approve",{"proposalId":p["id"],"binding":p["binding"]},"reviewer")["stage"]=="authorized"
    live=post(base+"/execute-live",{"proposalId":p["id"]},"reviewer")
    assert live["liveAction"]["state"]=="applied",live
    def verify():
        for _ in range(35):
            result=verify_live(base+"/verify-live")
            if result is not None and result["verification"]["status"]=="live-replica-count-verified":return
            time.sleep(2)
        raise AssertionError("Scale status did not converge")
    verify()
    replicas=lambda:subprocess.check_output(["kubectl","-n","adf-lab","get","deploy","adf-quarantine-target","-o","jsonpath={.spec.replicas}"],text=True)
    assert replicas()=="0"
    restored=post(base+"/rollback-live",{},"reviewer")
    assert restored["liveAction"]["state"]=="rolled-back",restored
    verify()
    assert replicas()=="1"
    print("Actual kind Deployment scaled to zero and restored; independent API verification passed.")
