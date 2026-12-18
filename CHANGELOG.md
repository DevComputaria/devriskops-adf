# Changelog — DevRiskOps ADF

Registro cumulativo do trabalho, com histórico da baseline e incrementos por task. Versões-alvo do roadmap não são tags/releases publicadas. A versão de runtime permanece 0.2.0 até gate formal de v0.2.1. Cada entrega registra issue, mudanças, migração, testes e limites; não marcar release ou homologação cloud sem evidência.

## Unreleased — v0.2.1 Kernel Hardening

### ADF-001 — Contrato HTTP e decisões auditáveis ([#4](https://github.com/DevComputaria/devriskops-adf/issues/4))

**Base:** main após PR #28 em ae0ae16b1bc8d4bbe9535a3b4abb43c7bbd71713. Primeira task da fila v0.2.1.

#### Added
- Envelope JSON de erro estável: `error`, `reasonCode`, caseId confirmado ou null, correlationId de requisição gerado no servidor, stage quando aplicável.
- Cabeçalho `X-ADF-Correlation-Id`; tratamento redigido de erros de binding, estado e infraestrutura.
- Suíte de integração HTTP real em loopback com journal descartável, OPA stub, fixture de expiração e testes de negação persistida/GET.
- Suíte .NET de mapeamento de snapshots e estados live sem executar mutações; integração dos testes na CI GitHub e definição Azure DevOps.
- Documentação do [contrato HTTP](docs/API-HTTP-CONTRACT.md) e deste changelog.

#### Changed
- Approve/execute/execute-live negados: 200 → 403; binding e transições incompatíveis: 409; input inválido: 400 (sem 422).
- Live preflight indisponível: 503; alvo incompatível e ação uncertain/prepared: 409; readback pendente/drift/falha: 409; readback indisponível: 503.
- GET autenticado de caso denied e ingestão idempotente continuam 200. Sucesso preserva snapshot; erro não devolve evidências nem detalhes internos.
- Polling dos demos e kind entende VERIFICATION_PENDING, repetindo apenas verificação independente, nunca mutation. Normalização de barra final para autorização de papel.
- README, SECURITY, USAGE, TESTING atualizados para a semântica nova.

#### Security / compatibility
- Nenhuma mudança de política, approval binding, journal hash-chain, role, TTL, RBAC, executor ou permissão cloud. OPA continua veto adicional; falha/veto indistinguíveis resultam em 403.
- O consumidor anterior que confiava em 200 para policy denial deve ler reasonCode e recuperar snapshot por GET com autorização; não fazer retry automático de mutações.
- Falhas de transporte antes do middleware não têm garantia de envelope. Resultados incertos exigem reconciliação humana. Tokens não são retornados/logados pelo novo handler.

#### Verification
- `dotnet build src/Adf.Api/Adf.Api.csproj -c Release`
- `dotnet run --project tests/Adf.HttpContract.Tests -c Release`
- `python3 tests/http_contract.py`; os testes verificam status/payload, role, correlação, expiração, negação journaled, reavaliação e falha OPA, redaction e idempotência.
- Regressão .NET core/phase2, OPA response/catálogo, Python catálogo, demo HTTP real, manifests e kind live-lab na CI existente. Resultado efetivo registrado nos runs da PR; Azure DevOps não alegado como executado.
- Validação local realizada: compilação sintática Python dos quatro scripts, digest do journal sintético, cinco modos do stub OPA, framing HTTP Content-Length/chunked e parsing YAML dos workflows. Primeiro run revelou que PostAsJsonAsync envia chunked; a fixture foi corrigida, sem alterar a policy ou o comportamento real da API. Sem SDK .NET/Docker/OPA no ambiente de autoria; não declarar execução local dessas suítes. Sem deploy ou release.
- **Evidência CI aprovada no commit de implementação `e0fdee7961f9a5646ad61f7e720e3858029a8455`:** [ADF CI (push)](https://github.com/DevComputaria/devriskops-adf/actions/runs/50292621685), [Knowledge and Policy CI (push)](https://github.com/DevComputaria/devriskops-adf/actions/runs/50292621566), [ADF CI (PR)](https://github.com/DevComputaria/devriskops-adf/actions/runs/50292629668) e [Knowledge and Policy CI (PR)](https://github.com/DevComputaria/devriskops-adf/actions/runs/50292629719). Build 0 warnings/0 errors; 23 checks kernel, 16 phase2, 18 mapeamentos HTTP, 76 respostas HTTP reais verificadas, OPA 10/10, smoke e manifestos aprovados; kind escalou o deployment descartável para zero e restaurou uma réplica com readback independente. A atualização de evidências é somente documental.
- ADF-002 a ADF-006 são próximas tarefas abertas; issue #4 só encerra após revisão/merge e evidência de aceite.

## Planning — roadmap e Phase 3 original (18/12/2026)

### [PR #28](https://github.com/DevComputaria/devriskops-adf/pull/28) — Fase 3 original
- Preserva cinco requisitos de agent orchestration no [plano](docs/PHASE-3-AGENT-ORCHESTRATION.md): identidade/store, grafo, MCP, planner e scheduler, OTEL/replay.
- ADF-019 a ADF-022 (#23–#26), epic #27 e precedências; 22 tasks de engenharia e um epic.
- Somente documentação e backlog; sem código ou nova autorização.

### [PR #22](https://github.com/DevComputaria/devriskops-adf/pull/22) — Engineering roadmap
- Roadmap v0.2.1–v0.7.0, critérios L0–L5, fases, Definition of Ready/Done, métricas e plano de infraestrutura.
- 18 tasks iniciais (#4–#21); primeira task ADF-001. Sem execução de trabalho, alteração de licença ou deploy.

## Knowledge Pack 1.0.0 — [PR #3](https://github.com/DevComputaria/devriskops-adf/pull/3) (18/12/2026)

- 34 playbooks em 12 famílias, 21 contratos de coleta, 29 referências, 12 hipóteses MITRE ATT&CK, oito atividades MITRE Engage.
- Catálogo versionado, schema, CLI offline de validação/review/importação STIX e camada Navigator de associação (não cobertura medida).
- OPA de prontidão para revisão, testes de falta/frescor/independência da evidência e escalation de ativos protegidos/financeiros/deception.
- CI do catálogo, documentação de evidências e fontes; não amplia autorização de execução e não habilita novos atuadores.
- Knowledge Pack tem versão própria; runtime permanece v0.2.0.

## v0.2.0 — Governed defensive lab — [PR #2](https://github.com/DevComputaria/devriskops-adf/pull/2) (18/12/2026)

- Fontes read-only opcionais e tipadas Wazuh/Elastic/TEA, modo fixture/disabled, assessor estruturado restrito, evidência e contexto, OTLP traces/metrics.
- Contenção real opt-in exclusivamente para deployment descartável Kubernetes lab, Scale GET/PUT com UID/RBAC mínimo, aprovação e OPA obrigatório, journal de intenção, readback independente, estado uncertain e rollback/expiry.
- Compose/Dev Container, overlays EKS/GKE/live-lab, plano Cloud Run, documentação de testes/uso/infra, CI kind com scale-to-zero e restore; cloud não homologada.
- Simulação default, sem produção, credenciais reais, ações genéricas ou autonomia de modelo.

## v0.1.0 — Deterministic safety kernel — [PR #1](https://github.com/DevComputaria/devriskops-adf/pull/1) (18/12/2026)

- Kernel .NET 10: eventos normalizados, dedupe, correlação, investigação determinística e workers in-process, proposta vinculada, analyst/reviewer, TTL, OPA veto opcional, simulação, verificação e rollback.
- Journal JSONL local com sequência e hash chain SHA-256, replay e integridade; não ancoragem externa.
- API, fixtures, catálogos declarativos iniciais, Rego, testes, GitHub Actions/Azure Pipeline e documentação de arquitetura/segurança.
- Somente simulação; capacidades live introduzidas depois em v0.2.0.
