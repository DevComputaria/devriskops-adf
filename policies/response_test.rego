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

live := object.union(valid, {"mode":"kubernetes-lab","action":"scale-to-zero","policy_version":"kube-lab-v1","scope":"kubernetes/adf-lab/adf-quarantine-target/00000000-0000-0000-0000-000000000001"})
test_live_lab if { allow with input as live }
test_live_wrong_scope if { not allow with input as object.union(live, {"scope":"kubernetes/prod/api/00000000-0000-0000-0000-000000000001"}) }
test_live_short_ttl if { not allow with input as object.union(live, {"ttl_seconds":5}) }
