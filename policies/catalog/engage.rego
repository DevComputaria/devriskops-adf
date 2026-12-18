package adf.catalog

import rego.v1

engage_ready if {
    input.environment == "lab"
    e := input.engagement_context
    valid_id(e.engagement_id)
    e.case_id == input.case_id
    e.asset_id == input.asset_id
    e.objective_approved == true
    e.gating_approved == true
    e.isolated_environment == true
    e.synthetic_only == true
    e.stop_plan_approved == true
    e.no_external_contact == true
}
deny contains "ENGAGE_GATING_NOT_CONFIRMED" if {
    pb.family == "engage"
    not engage_ready
}
manual_escalation if pb.family == "engage"
