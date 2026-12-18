package adf.catalog

import rego.v1

# This is an offline readiness decision. It is NOT a response authorization.
# Catalog and source-contract data are deployment-owned reviewed files.
default known := false
known if {
    is_string(input.playbook_id)
    data.adf_content.playbooks[input.playbook_id].implementation == "catalog-review-only"
}
pb := data.adf_content.playbooks[input.playbook_id] if known

valid_id(x) if {
    is_string(x)
    regex.match("^[A-Za-z0-9][A-Za-z0-9_.:-]{0,95}$", x)
}
valid_time(x) if {
    is_number(x)
    x == floor(x)
    x > 0
    x <= 4102444800
}
valid_case if {
    valid_id(input.case_id)
    valid_id(input.asset_id)
    input.environment in {"lab", "staging", "production"}
    valid_time(input.now_unix)
    is_array(input.evidence)
    count(input.evidence) <= 8
}
valid_asset if {
    input.asset_context.owner_confirmed == true
    input.asset_context.criticality in {"low", "medium", "high", "critical"}
    is_boolean(input.asset_context.protected)
}
valid_digest(x) if {
    is_string(x)
    regex.match("^[a-f0-9]{64}$", x)
}
valid_evidence(e) if {
    is_object(e)
    valid_id(e.id)
    e.case_id == input.case_id
    e.asset_id == input.asset_id
    e.status == "verified"
    valid_digest(e.digest)
    valid_time(e.observed_unix)
    e.observed_unix <= input.now_unix
    input.now_unix - e.observed_unix <= pb.max_evidence_age_seconds
    some req in pb.required_evidence
    e.key == req.key
    e.source == req.source
    is_string(data.sources[e.source].trust_domain)
}
record_ids := {e.id | some e in input.evidence}
evidence_keys := {e.key | some e in input.evidence}
evidence_digests := {e.digest | some e in input.evidence}
valid_keys := {e.key | some e in input.evidence; valid_evidence(e)}
valid_domains := {data.sources[e.source].trust_domain | some e in input.evidence; valid_evidence(e)}
required_keys := {r.key | some r in pb.required_evidence}

deny contains "UNKNOWN_PLAYBOOK" if not known
deny contains "INVALID_CASE" if not valid_case
deny contains "NOT_REVIEW_INTENT" if not input.intent == "review"
deny contains "TRIGGER_MISMATCH" if {
    known
    not input.trigger == pb.trigger
}
deny contains "UNCONFIRMED_SCOPE" if not input.scope_confirmed == true
deny contains "ASSET_CONTEXT_UNVERIFIED" if not valid_asset
deny contains "INVALID_EVIDENCE" if {
    known
    some e in input.evidence
    not valid_evidence(e)
}
deny contains "MISSING_REQUIRED_EVIDENCE" if {
    known
    count(required_keys - valid_keys) > 0
}
deny contains "DUPLICATE_EVIDENCE_ID_OR_KEY" if {
    valid_case
    count(record_ids) != count(input.evidence)
}
deny contains "DUPLICATE_EVIDENCE_ID_OR_KEY" if {
    valid_case
    count(evidence_keys) != count(input.evidence)
}
deny contains "DUPLICATE_EVIDENCE_DIGEST" if {
    valid_case
    count(evidence_digests) != count(input.evidence)
}
deny contains "INSUFFICIENT_INDEPENDENT_SOURCES" if {
    known
    count(valid_domains) < pb.min_independent_sources
}
default manual_escalation := false
manual_escalation if input.environment == "production"
manual_escalation if input.asset_context.protected == true
manual_escalation if input.asset_context.criticality == "critical"
manual_escalation if pb.sensitive_workflow
manual_escalation if pb.priority == "critical"
default review_ready := false
review_ready if {
    known
    valid_case
    valid_asset
    count(deny) == 0
}
decision := {
    "review_ready": review_ready,
    "execution_authorized": false,
    "manual_escalation": manual_escalation,
    "reason_codes": sort(deny),
    "policy_version": "catalog-review-v1"
}
