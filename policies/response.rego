package adf.response

import rego.v1

default allow := false

allow if {
    input.mode == "simulate"
    input.action == "temporary-containment"
    input.target == "lab-api"
    input.policy_version == "lab-v1"
    input.ttl_seconds >= 5
    input.ttl_seconds <= 300
    input.expires_unix > input.now_unix
    input.proposal_id == input.approved_proposal_id
    input.binding == input.approved_binding
    input.actor == "reviewer"
    input.actor != input.requested_by
}
