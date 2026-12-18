# Roadmap

## v0.1 — deterministic safety kernel
- [x] API, normalized event validation and case correlation
- [x] investigation provider contract and deterministic findings
- [x] policy, review, simulation, rollback, verification
- [x] local journal and executable acceptance checks
- [ ] validate all CI checks before release

## v0.2 — real defensive context (read-only)
- [ ] Wazuh/Elastic read-only connectors with contract tests and redaction
- [ ] TEA asset, identities and criticality snapshot via typed interface
- [ ] controlled model provider with structured outputs, no tool autonomy by default
- [ ] agent scheduler and tool budgets with hard deadlines
- [ ] Sigma/EQL/Wazuh rule generation, evaluation and review workflows
- [ ] telemetry coverage and missing evidence semantics

## v0.3 — agent orchestration
- [ ] persisted objective planner and concurrent bounded workers
- [ ] shared security graph and provenance
- [ ] MCP servers/clients with least privilege and allowlisted typed tools
- [ ] secure event/decision store, OIDC, signed approvals, tenant isolation
- [ ] OpenTelemetry traces, metrics and audit; replay and adversarial evaluation

## v0.4 — governed response lab
- [ ] isolate actuator service and policy enforcement
- [ ] test WAF/identity/Kubernetes connectors against dedicated sandbox only
- [ ] pre-approved reversible actions, expiry sweeps, circuit breakers
- [ ] independent verification against lab resources and rollback
- [ ] production use blocked until security review and explicit governance approval
