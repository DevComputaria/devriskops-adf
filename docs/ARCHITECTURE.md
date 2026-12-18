# Architecture

```mermaid
flowchart TD
  A[Synthetic sensors / normalized event] --> B[Journal and case correlation]
  B --> C[Deterministic investigator]
  C --> D[Findings and proposal]
  D --> E[Separate reviewer]
  E --> F[Local policy + optional OPA veto]
  F -->|Allowed| G[Simulated action]
  F -->|Denied| H[Audited denial]
  G --> I[Independent record verification]
  G --> J[Simulated rollback]
  I --> B
```

The API coordinates the core via dependency injection. The journal serializes event and case snapshots. Investigation has a cancellation budget for its deterministic provider; it is cooperative, not an OS enforcement boundary. Model providers and external tools require separate capability isolation before adoption.

Cases share asset and correlation ID while observed/investigated. A proposal freezes that case; subsequent correlated events enter a new observed case. IDs are globally deduplicated within the persisted journal. The database is intentionally a single-process lab event journal, not a scalable SIEM.

## ADR-001 — deterministic vertical slice
A no-key provider makes outcomes reproducible and tests meaningful. It is not a live multi-LLM agent framework yet; IInvestigator is the provider interface. DefensePlanner selects registered IDefensiveWorker instances from observed domains; each worker receives a read-only shared evidence snapshot. Executions and evidence IDs are recorded per worker and checked against the case. These run in-process, not isolated model workers.

## ADR-002 — conservative policy boundary
Baseline policy always checks scope, reviewer, digest, time and simulation mode. OPA is optional extra deny-by-default validation. The simulated actuator never calls a real environment. Approvals expire after ten minutes; actions declare simulation TTL 5–300 seconds.

## ADR-003 — operational limits
Single process and bounded events per case, limited request body. Future work: indexed persistence, quotas, retention, tenant boundaries, event freshness, secure clock, metrics/traces and actual telemetry connectors. No unsupported production-readiness or compliance claims.


## Phase 2 update
The original diagram describes the simulation baseline. Optional read-only adapters, constrained advisor and a fixed Kubernetes lab executor are introduced in [usage](USAGE.md) and [infrastructure](INFRASTRUCTURE.md). Production operation remains unsupported.
