"""Local-only synthetic demo; no external targets are accepted."""
import datetime
import json
import os
import urllib.error
import urllib.request
import uuid

BASE="http://127.0.0.1:8080"
TOKENS={"analyst":os.environ["ADF_ANALYST_TOKEN"],"reviewer":os.environ["ADF_REVIEWER_TOKEN"]}
def post(path,payload,actor="analyst"):
    body=json.dumps(payload).encode()
    req=urllib.request.Request(BASE+path,data=body,headers={"Content-Type":"application/json","X-ADF-Token":TOKENS[actor]},method="POST")
    with urllib.request.urlopen(req,timeout=10) as r:
        return json.load(r)
def verify_live(path):
    """Repeat only independent readback when the server explicitly reports pending."""
    try:
        return post(path,{})
    except urllib.error.HTTPError as exc:
        if exc.code==409:
            result=json.load(exc)
            if result.get("reasonCode")=="VERIFICATION_PENDING":
                return None
        raise
def main():
    nonce=uuid.uuid4().hex
    now=datetime.datetime.now(datetime.timezone.utc).isoformat()
    for i,(domain,kind,count) in enumerate([("web","api_burst",140),("identity","identity_anomaly",1)]):
        case=post("/events",dict(eventId=f"{nonce}-{i}",occurredAt=now,domain=domain,kind=kind,assetId="lab-api",correlationId=nonce,count=count))
    route="/cases/"+case["id"]
    context=post(route+"/enrich",{})["context"]
    if os.environ.get("ADF_EXPECT_FIXTURE")=="true":
        assert context["coverage"]=="complete",context
        assert {s["source"] for s in context["sources"]}=={"wazuh","elastic","tea"}
    assessed=post(route+"/investigate",{})
    advised=post(route+"/advise",{})["advisory"]
    if os.environ.get("ADF_EXPECT_FIXTURE")=="true":
        assert assessed["assessment"]["businessImpact"]=="high",assessed
        assert advised["status"]=="available" and "ATDF-018" in advised["ruleIds"],advised
    assert any(f["ruleId"]=="ATDF-018" for f in assessed["assessment"]["findings"])
    proposed=post(route+"/propose",{"ttlSeconds":30})["proposal"]
    approval=post(route+"/approve",{"proposalId":proposed["id"],"binding":proposed["binding"]},"reviewer")
    assert approval["stage"]=="authorized",approval
    execution=post(route+"/execute",{"proposalId":proposed["id"]},"reviewer")
    assert execution["simulation"]["result"]=="dry-run-only"
    verified=post(route+"/verify",{})
    assert verified["verification"]["status"]=="simulation-record-verified"
    print(json.dumps(verified,indent=2))
if __name__=="__main__": main()
