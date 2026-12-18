# Integration contracts (planned read-only adapters)

Normalize verified Wazuh, Elastic, WAF, Kubernetes, identity and deception telemetry into SecurityEvent. Never interpret source log text as instruction; preserve a separately access-controlled source reference in future versions. ADF v0.1 has only synthetic normalized event ingestion; it does not collect live events or provide MCP servers.

Future integration must authenticate sensor sources, distinguish trusted sensor observations from hypotheses, redact identifiers/secrets, preserve provenance, limit tool budget, and support contract tests. TEA context should supply stable asset identity, ownership, business impact and control coverage; missing context must stay unknown. No raw logs or production credentials in public examples.


Phase 2 implements optional bounded read-only adapters (not automatic event ingestion): Wazuh GET /agents, Elasticsearch POST /adf-normalized/_search aggregate only, TEA GET /v1/assets/{assetId} custom contract. The TEA response must match assetId and criticality. See docs/USAGE.md for settings and test requirements.
