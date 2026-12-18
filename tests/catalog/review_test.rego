package adf.catalog

import rego.v1

# A distinct digest per requirement in the synthetic test; this is not actual evidence.
valid_input(pid) := {
    "playbook_id": pid, "case_id": "case-lab", "asset_id": "asset-lab",
    "trigger": playbook.trigger, "environment": "lab", "intent": "review",
    "now_unix": 1800000000, "scope_confirmed": true,
    "asset_context": {"owner_confirmed": true, "criticality": "medium", "protected": false},
    "engagement_context": {"engagement_id":"engagement-lab","case_id":"case-lab","asset_id":"asset-lab",
       "objective_approved":true,"gating_approved":true,"isolated_environment":true,
       "synthetic_only":true,"stop_plan_approved":true,"no_external_contact":true},
    "evidence": [{
        "key": r.key, "source": r.source, "id": sprintf("e-%d", [i]),
        "case_id": "case-lab", "asset_id": "asset-lab",
        "observed_unix": 1799999990, "digest": crypto.sha256(r.key), "status": "verified"
    } | some i, r in playbook.required_evidence]
} if {
    playbook := data.adf_content.playbooks[pid]
}

base := valid_input("ADF-PB-001")

test_all_catalog_entries_review_only if {
    count(data.adf_content.playbooks) >= 34
    every id, _ in data.adf_content.playbooks {
        candidate := valid_input(id)
        d := decision with input as candidate
        d.review_ready
        not d.execution_authorized
        count(d.reason_codes) == 0
    }
}
test_missing_evidence if {
    d := decision with input as object.union(base, {"evidence": []})
    not d.review_ready
    "MISSING_REQUIRED_EVIDENCE" in d.reason_codes
    "INSUFFICIENT_INDEPENDENT_SOURCES" in d.reason_codes
}
test_unknown_playbook if {
    d := decision with input as object.union(base, {"playbook_id":"ADF-PB-999"})
    not d.review_ready
    "UNKNOWN_PLAYBOOK" in d.reason_codes
}
test_wrong_trigger if {
    d := decision with input as object.union(base, {"trigger":"other"})
    not d.review_ready
    "TRIGGER_MISMATCH" in d.reason_codes
}
test_execute_intent_denied if {
    d := decision with input as object.union(base, {"intent":"execute"})
    not d.review_ready
    not d.execution_authorized
    "NOT_REVIEW_INTENT" in d.reason_codes
}
test_scope_required if {
    d := decision with input as object.union(base, {"scope_confirmed":false})
    not d.review_ready
    "UNCONFIRMED_SCOPE" in d.reason_codes
}
test_owner_unknown if {
    d := decision with input as object.union(base, {"asset_context":{"owner_confirmed":false,"criticality":"unknown","protected":false}})
    not d.review_ready
    "ASSET_CONTEXT_UNVERIFIED" in d.reason_codes
}
test_stale_evidence if {
    evidence := [object.union(base.evidence[0], {"observed_unix":1799900000}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_future_evidence if {
    evidence := [object.union(base.evidence[0], {"observed_unix":1800000001}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_cross_asset if {
    evidence := [object.union(base.evidence[0], {"asset_id":"different"}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_cross_case if {
    evidence := [object.union(base.evidence[0], {"case_id":"different"}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_conflicting_evidence if {
    evidence := [object.union(base.evidence[0], {"status":"conflicting"}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_unverified_evidence if {
    evidence := [object.union(base.evidence[0], {"status":"unverified"}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_invalid_digest if {
    evidence := [object.union(base.evidence[0], {"digest":"not-a-digest"}), base.evidence[1]]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INVALID_EVIDENCE" in d.reason_codes
}
test_duplicate_record if {
    evidence := [base.evidence[0], object.union(base.evidence[1], {"id":base.evidence[0].id})]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "DUPLICATE_EVIDENCE_ID_OR_KEY" in d.reason_codes
}
test_replayed_digest if {
    evidence := [base.evidence[0], object.union(base.evidence[1], {"digest":base.evidence[0].digest})]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "DUPLICATE_EVIDENCE_DIGEST" in d.reason_codes
}
test_wrong_source if {
    evidence := [base.evidence[0], object.union(base.evidence[1], {"source":"idp"})]
    d := decision with input as object.union(base, {"evidence":evidence})
    not d.review_ready
    "INSUFFICIENT_INDEPENDENT_SOURCES" in d.reason_codes
}
test_production_escalates_not_authorizes if {
    d := decision with input as object.union(base, {"environment":"production"})
    d.review_ready
    d.manual_escalation
    not d.execution_authorized
}
test_protected_asset_escalates if {
    d := decision with input as object.union(base, {"asset_context":{"owner_confirmed":true,"criticality":"medium","protected":true}})
    d.review_ready
    d.manual_escalation
    not d.execution_authorized
}
test_financial_case_manual_only if {
    d := decision with input as valid_input("ADF-PB-032")
    d.review_ready
    d.manual_escalation
    not d.execution_authorized
}
test_empty_input_fails_closed if {
    d := decision with input as {}
    not d.review_ready
    not d.execution_authorized
}
test_untrusted_action_does_not_authorize if {
    d := decision with input as object.union(base, {"action":"arbitrary"})
    not d.execution_authorized
}

test_engage_requires_gating if {
    candidate := valid_input("ADF-PB-028")
    context := object.union(candidate.engagement_context, {"gating_approved":false})
    d := decision with input as object.union(candidate, {"engagement_context":context})
    not d.review_ready
    "ENGAGE_GATING_NOT_CONFIRMED" in d.reason_codes
}
test_engage_cannot_leave_lab if {
    candidate := valid_input("ADF-PB-029")
    d := decision with input as object.union(candidate, {"environment":"production"})
    not d.review_ready
    not d.execution_authorized
    "ENGAGE_GATING_NOT_CONFIRMED" in d.reason_codes
}
test_engage_must_be_synthetic if {
    candidate := valid_input("ADF-PB-030")
    context := object.union(candidate.engagement_context, {"synthetic_only":false})
    d := decision with input as object.union(candidate, {"engagement_context":context})
    not d.review_ready
    "ENGAGE_GATING_NOT_CONFIRMED" in d.reason_codes
}
