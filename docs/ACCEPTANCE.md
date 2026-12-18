# v0.1.0 acceptance matrix

| Requirement | Code/evidence | Verification |
|---|---|---|
| Normalized events | Input and SecurityEvent | executable assertions: unknown kind and ID conflicts |
| Correlation | DefenseEngine, FixtureInvestigator | cross-domain lab assertions |
| No data != no threat | telemetry confidence | tests for unknown and gaps |
| Bounded scope | LabPolicy, response.rego | unknown target and expired approvals |
| Separate reviewer | API tokens, LabPolicy | self-approval, binding tests |
| No production mutation | Simulation record only | dry-run, rollback, idempotency tests |
| OPA fail closed | OpaPolicy | malformed/undefined responses |
| Durable replay | Journal | restart and tamper test |
| Documentation | README, SECURITY, Architecture | source review |
| CI | GitHub Actions, Azure Pipelines | observe actual run |
| Live and model integrations | contracts, not implemented | future work |

No claims of local runtime verification: the authoring environment lacks the SDK and OPA.
