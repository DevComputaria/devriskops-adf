import copy
import hashlib
import importlib.util
import json
import unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location("adf_catalog",ROOT/"scripts/catalog.py")
mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod)

class CatalogTests(unittest.TestCase):
    def setUp(self):
        self.items,self.report=mod.content()

    def test_catalog(self):
        self.assertGreaterEqual(self.report["playbooks"],34)
        self.assertEqual(self.report["collection_contracts"],21)

    def test_navigator_is_mapping_not_coverage(self):
        layer=mod.navigator(self.items[0]["adf_content"]["playbooks"])
        self.assertEqual(len(layer["techniques"]),12)
        self.assertTrue(all("score" not in item for item in layer["techniques"]))
        self.assertEqual(layer,mod.read(ROOT/"knowledge/attack-navigator.json"))

    def test_duplicate_member(self):
        with self.assertRaises(ValueError):
            mod.decode(b'{"x":1,"x":2}')

    def mutate(self,key,fn):
        items=copy.deepcopy(self.items)
        fn(items[0]["adf_content"]["playbooks"][key])
        with self.assertRaises(Exception):
            mod.validate_content(*items)

    def test_bad_source(self):
        self.mutate("ADF-PB-001", lambda p:p["required_evidence"][0].update(source="unknown"))

    def test_independence(self):
        self.mutate("ADF-PB-001", lambda p:p["required_evidence"][1].update(source="idp"))

    def test_duplicate_key(self):
        self.mutate("ADF-PB-001", lambda p:p["required_evidence"][1].update(key="auth"))

    def test_unmapped_mitre(self):
        self.mutate("ADF-PB-001", lambda p:p["mappings"]["attack"].append("T9999"))

    def test_unmapped_engage(self):
        self.mutate("ADF-PB-028", lambda p:p["mappings"]["engage"].append("unknown"))

    def test_unresolved_ref(self):
        self.mutate("ADF-PB-001", lambda p:p["references"].append("unknown"))

    def test_catalog_never_executes(self):
        self.mutate("ADF-PB-001", lambda p:p["response"].update(execution="automatic"))

    def test_financial_no_mutation(self):
        self.mutate("ADF-PB-032", lambda p:p["response"].update(action="change-balance"))

    def test_input_schema(self):
        val=mod.read(ROOT/"fixtures/catalog/honeytoken-review.json")
        mod.schema_validate(val,"catalog-review-input.schema.json")
        val["secret"]="must not be accepted"
        with self.assertRaises(Exception):
            mod.schema_validate(val,"catalog-review-input.schema.json")

    def stix(self, revoked=False):
        # Synthetic test only. No external snapshot data is vendored.
        return json.dumps({"type":"bundle","objects":[{"type":"attack-pattern","id":"attack-pattern--11111111-1111-4111-8111-111111111111",
            "name":"Fixture only","modified":"2026-01-01T00:00:00Z","revoked":revoked,
            "external_references":[{"source_name":"mitre-attack","external_id":"T1110"}]}]}).encode()

    def test_import(self):
        raw=self.stix()
        out=mod.import_attack(raw,hashlib.sha256(raw).hexdigest(),"19.0",{"T1110"})
        self.assertEqual(out["techniques"]["T1110"]["name"],"Fixture only")
        self.assertEqual(out["review_status"],"candidate-not-promoted")

    def test_import_hash(self):
        with self.assertRaises(ValueError):
            mod.import_attack(self.stix(),"0"*64,"19.0",{"T1110"})

    def test_import_revoked(self):
        raw=self.stix(True)
        with self.assertRaises(ValueError):
            mod.import_attack(raw,hashlib.sha256(raw).hexdigest(),"19.0",{"T1110"})

    def test_import_missing(self):
        raw=self.stix()
        with self.assertRaises(ValueError):
            mod.import_attack(raw,hashlib.sha256(raw).hexdigest(),"19.0",{"T1078"})

    def test_import_ambiguous(self):
        raw=self.stix()
        data=json.loads(raw)
        item=copy.deepcopy(data["objects"][0]);item["name"]="Different fixture"
        data["objects"].append(item);raw=json.dumps(data).encode()
        with self.assertRaises(ValueError):
            mod.import_attack(raw,hashlib.sha256(raw).hexdigest(),"19.0",{"T1110"})

if __name__=="__main__":
    unittest.main()
