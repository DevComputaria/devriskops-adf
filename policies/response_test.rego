package adf.response

import rego.v1

valid := {"mode":"simulate","action":"temporary-containment","target":"lab-api","policy_version":"lab-v1","ttl_seconds":30,"expires_unix":200,"now_unix":100,"proposal_id":"p","approved_proposal_id":"p","binding":"b","approved_binding":"b","actor":"reviewer","requested_by":"analyst"}

test_valid if { allow with input as valid }
test_no_production if { not allow with input as object.union(valid, {"mode":"live"}) }
test_wrong_target if { not allow with input as object.union(valid, {"target":"production"}) }
test_expired if { not allow with input as object.union(valid, {"now_unix":200}) }
test_self_approval if { not allow with input as object.union(valid, {"requested_by":"reviewer"}) }
test_binding if { not allow with input as object.union(valid, {"approved_binding":"different"}) }
test_missing_input if { not allow with input as {} }
