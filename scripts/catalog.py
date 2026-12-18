#!/usr/bin/env python3
"""Offline DevRiskOps content validation, read-only review and STIX import."""
import argparse
import hashlib
import json
import re
import subprocess
import sys
from collections import Counter
from pathlib import Path

from jsonschema import Draft202012Validator

ROOT = Path(__file__).resolve().parents[1]
CAT = ROOT / "playbooks/catalog.json"
CONTRACTS = ROOT / "knowledge/collection-contracts.json"
REFERENCES = ROOT / "knowledge/sources.json"
ATTACK = ROOT / "knowledge/attack-references.json"
ENGAGE = ROOT / "knowledge/engage-mappings.json"
POLICY = ROOT / "policies/catalog"
MAX_CONTENT = 104857600

def unique_pairs(pairs):
    result = {}
    for k, v in pairs:
        if k in result:
            raise ValueError("Duplicate JSON member")
        result[k] = v
    return result

def read_bytes(path, limit=MAX_CONTENT):
    p = Path(path)
    with p.open("rb") as f:
        raw = f.read(limit + 1)
    if len(raw) > limit:
        raise ValueError("File exceeds size limit")
    return raw

def decode(raw):
    return json.loads(raw, object_pairs_hook=unique_pairs)

def read(path, limit=MAX_CONTENT):
    return decode(read_bytes(path, limit))

def schema_validate(value, filename):
    validator = Draft202012Validator(read(ROOT / "schemas" / filename))
    validator.validate(value)

def validate_content(catalog, contracts, refs, attack, engage):
    schema_validate(catalog, "playbook-catalog.schema.json")
    cfg = catalog["adf_content"]
    pbs = cfg["playbooks"]
    sources = contracts["sources"]
    refmap = refs["sources"]
    techniques = attack["techniques"]
    activities = engage["activities"]
    seen_triggers = set()
    for pid, p in pbs.items():
        if p["trigger"] in seen_triggers:
            raise ValueError(f"{pid}: duplicate trigger")
        seen_triggers.add(p["trigger"])
        ev = p["required_evidence"]
        keys = {x["key"] for x in ev}
        if len(keys) != len(ev):
            raise ValueError(f"{pid}: duplicate evidence role")
        if not all(x["source"] in sources for x in ev):
            raise ValueError(f"{pid}: unknown collection source")
        domains = {sources[x["source"]]["trust_domain"] for x in ev}
        if len(domains) < p["min_independent_sources"]:
            raise ValueError(f"{pid}: insufficient independent source domains")
        if not set(p["references"]) <= set(refmap):
            raise ValueError(f"{pid}: unresolved source reference")
        if not set(p["mappings"]["attack"]) <= set(techniques):
            raise ValueError(f"{pid}: unmapped ATT&CK ID")
        if not set(p["mappings"]["engage"]) <= set(activities):
            raise ValueError(f"{pid}: unmapped Engage activity")
        if p["mappings"]["attack"] and "mitre-attack" not in p["references"]:
            raise ValueError(f"{pid}: missing ATT&CK provenance")
        if p["mappings"]["engage"] and "mitre-engage" not in p["references"]:
            raise ValueError(f"{pid}: missing Engage provenance")
        if p["family"] == "financial" and (not p["sensitive_workflow"] or p["response"]["action"] != "escalate-financial-incident"):
            raise ValueError(f"{pid}: financial cases must escalate without a financial mutation")
    for key, source in sources.items():
        for field in ("trust_domain", "description", "canonical_fields", "minimization"):
            if not source.get(field):
                raise ValueError(f"{key}: incomplete source contract")
    for key, item in refmap.items():
        if not item.get("url", "").startswith("https://") or not item.get("purpose"):
            raise ValueError(f"{key}: incomplete source provenance")
    return {"catalog_version": cfg["version"], "playbooks":len(pbs),
            "families":dict(sorted(Counter(p["family"] for p in pbs.values()).items())),
            "collection_contracts":len(sources), "source_references":len(refmap),
            "attack_techniques":len(techniques), "engage_activities":len(activities)}

def content():
    items = tuple(read(p) for p in (CAT, CONTRACTS, REFERENCES, ATTACK, ENGAGE))
    summary = validate_content(*items)
    return items, summary

def import_attack(raw, expected_hash, version, requested_ids):
    digest = hashlib.sha256(raw).hexdigest()
    if not re.fullmatch(r"[a-f0-9]{64}", expected_hash) or digest != expected_hash:
        raise ValueError("ATT&CK snapshot SHA-256 mismatch")
    if not re.fullmatch(r"[0-9]+\.[0-9]+(?:\.[0-9]+)?", version):
        raise ValueError("Use a declared ATT&CK release version (e.g. 19.0)")
    bundle = decode(raw)
    if bundle.get("type") != "bundle" or not isinstance(bundle.get("objects"), list):
        raise ValueError("Expected STIX bundle")
    found = {}
    for item in bundle["objects"]:
        if not isinstance(item, dict) or item.get("type") != "attack-pattern" or item.get("revoked") or item.get("x_mitre_deprecated"):
            continue
        for ref in item.get("external_references", []):
            key = ref.get("external_id")
            if ref.get("source_name") != "mitre-attack" or key not in requested_ids:
                continue
            name = item.get("name")
            if not isinstance(name,str) or not name or len(name)>200 or not isinstance(item.get("id"),str):
                raise ValueError(f"Malformed ATT&CK object {key}")
            new = {"id":key, "name":name, "stix_id":item["id"], "modified":item.get("modified"),
                   "url":"https://attack.mitre.org/techniques/"+key.replace(".","/")+"/"}
            if key in found and found[key] != new:
                raise ValueError(f"Ambiguous ATT&CK ID {key}")
            found[key]=new
    missing = sorted(set(requested_ids)-set(found))
    if missing:
        raise ValueError("Requested IDs missing, deprecated or revoked: "+", ".join(missing))
    return {"source":"mitre-attack-stix", "declared_release":version, "sha256":digest,
            "attribution":"MITRE ATT&CK is maintained by The MITRE Corporation.",
            "terms_url":"https://attack.mitre.org/resources/terms-of-use/",
            "techniques":dict(sorted(found.items())), "review_status":"candidate-not-promoted"}

def navigator(pbs):
    mapped = {}
    for pid,pb in pbs.items():
        for tid in pb["mappings"]["attack"]:
            mapped.setdefault(tid,[]).append(pid)
    return {"name":"DevRiskOps ADF — ATT&CK investigation hypotheses",
            "description":"Playbook associations only; NOT tested detection coverage, effectiveness or attribution. ATT&CK is maintained by MITRE.",
            "domain":"enterprise-attack","versions":{"navigator":"4.9.0","layer":"4.5"},
            "techniques":[{"techniqueID":k,"comment":", ".join(v),"color":"#8BA3CC","enabled":True} for k,v in sorted(mapped.items())]}

def review(path):
    val=read(path, 65536)
    schema_validate(val, "catalog-review-input.schema.json")
    content()  # validated, deployment-owned source data
    cmd=["opa","eval","--fail","--strict-builtin-errors","--format","json",
         "-d",str(POLICY),"-d",str(CAT),"-d",str(CONTRACTS),
         "-i",str(Path(path).resolve()),"data.adf.catalog.decision"]
    result=subprocess.run(cmd, capture_output=True, text=True, timeout=10, check=True)
    decision=json.loads(result.stdout)["result"][0]["expressions"][0]["value"]
    if decision.get("execution_authorized") is not False or type(decision.get("review_ready")) is not bool:
        raise ValueError("Unexpected decision contract")
    return decision

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    sub=parser.add_subparsers(dest="command",required=True)
    sub.add_parser("validate")
    sub.add_parser("navigator")
    ls=sub.add_parser("list");ls.add_argument("--family")
    show=sub.add_parser("show");show.add_argument("id")
    r=sub.add_parser("review");r.add_argument("file",type=Path)
    imp=sub.add_parser("import-attack");imp.add_argument("file",type=Path)
    imp.add_argument("--version",required=True);imp.add_argument("--sha256",required=True)
    args=parser.parse_args()
    items, report=content()
    pbs=items[0]["adf_content"]["playbooks"]
    if args.command=="validate":
        result=report
    elif args.command=="navigator":
        result=navigator(pbs)
    elif args.command=="list":
        result=[{"id":k,"title":v["title"],"family":v["family"],"trigger":v["trigger"],"priority":v["priority"]}
                for k,v in pbs.items() if not args.family or v["family"]==args.family]
    elif args.command=="show":
        if args.id not in pbs:
            raise ValueError("Unknown playbook")
        result=pbs[args.id]
    elif args.command=="review":
        result=review(args.file)
        print(json.dumps(result,indent=2,ensure_ascii=False))
        return 0 if result["review_ready"] else 2
    else:
        result=import_attack(read_bytes(args.file), args.sha256, args.version, items[3]["techniques"])
    print(json.dumps(result,indent=2,ensure_ascii=False))
    return 0

if __name__=="__main__":
    try:
        sys.exit(main())
    except Exception as e:
        # Fail closed. Don't echo schema validation values, raw evidence, or OPA output.
        message=str(e) if type(e) is ValueError else type(e).__name__
        print(json.dumps({"review_ready":False,"execution_authorized":False,"error":message}),file=sys.stderr)
        sys.exit(1)
