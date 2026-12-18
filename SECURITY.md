# Security model — lab only

- Explicit ADF_LAB_MODE, loopback host default; two distinct operator-provided lab tokens. Reviewers cannot propose; analysts cannot authorize or execute. A combined token is rejected at startup. No production IAM, real user identity, mTLS or secret vault integration yet.
- Only structured enum-like sensor domain/kind and bounded IDs/counts are accepted; no arbitrary text commands. No model, shell, internet enrichment, or external execution adapter in this release. A future provider must treat tool output and telemetry as untrusted data and validate proposed actions independently.
- Local deterministic policy denies unknown targets, unsupported actions, unbound approvals, wrong reviewer, expired approvals and invalid TTL. Optional OPA adds a veto, not additional permissions. Policy denial is persisted.
- Every accepted state transition appends a complete snapshot with sequence and SHA-256 hash chain; writes flush before return. Single writer/process only; not a signed or immutable external store. A party with write access to the entire file can recompute the chain. Restrict journal filesystem access and keep it out of Git.
- Replay detects malformed/truncated or inconsistent journal; fail closed. This lab has no retention job, encryption at rest, remote audit service, external time authority, distributed locks or multi-tenant separation.
- No real containment, even when allowed. Verification confirms a simulation record only. TTL describes the simulated scope, not a scheduled firewall operation.
- In an actual regulated environment use stronger identity and approval binding (OIDC, signed identities, scoped roles), external immutable audit, TLS, rate limiting, telemetry redaction, storage limits, disaster recovery, threat model and approval before any actuator can be enabled.
- Never include real personal data, secrets, customer information, production resource identifiers or regulated telemetry in demo fixtures.


## Phase 2 boundary
Default simulation is unchanged. Explicit Kubernetes lab opt-in enables only Scale GET/PUT for the disposable adf-lab/adf-quarantine-target with fixed UID, reviewer approval, mandatory OPA and restricted RBAC. This is not production authorization. Ambiguous effects require manual reconciliation. See docs/USAGE.md and docs/INFRASTRUCTURE.md.

## ADF-001 — contrato de erro HTTP
A negação de policy já persistida é apresentada como 403; conflitos e efeitos incertos como 409; falhas de dependência distinguíveis como 503. Nenhuma alteração de autorização, dados do journal ou capacidade live. O envelope não inclui payload de evidência, configuração, tokens nem detalhes de exceção. O identificador da requisição é gerado pelo servidor e não substitui a correlação do evento/auditoria. Erros de autenticação/papel não consultam casos e não geram um case fictício. O journal continua sendo fonte de verdade para transições avaliadas; rejeições de transporte/role/entrada não são novas transições. Consulte [contrato HTTP](docs/API-HTTP-CONTRACT.md).
