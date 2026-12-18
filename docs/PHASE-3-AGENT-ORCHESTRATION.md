# Fase 3 original — Agent Orchestration

**Estado:** planejada, não iniciada. **Acompanhamento:** [EPIC #27](https://github.com/DevComputaria/devriskops-adf/issues/27).  
**Baseline:** main após PR #22, [b9d8e738](https://github.com/DevComputaria/devriskops-adf/commit/b9d8e7386c8018028334dec30b04f5bcc5227dd1).  
**Origem:** [roadmap anterior](https://github.com/DevComputaria/devriskops-adf/blob/b5decbede13fb841d7e2327fe2701a85dd6b5d04/docs/ROADMAP.md), seção v0.3 — agent orchestration.

Este plano é um complemento ao [roadmap](ROADMAP.md), não outra nomenclatura de release. Preserva a terceira fase inicialmente pendente e separa seus pré-requisitos do runtime de agentes. A execução vem **depois** do aceite documental e das dependências de v0.2.1. O Knowledge Pack 1.0.0 é conteúdo de investigação, não prova de orquestração.

## 1. Rastreabilidade dos requisitos originais

| Requisito original | Estado baseline | Tickets / destino |
|---|---|---|
| Persisted objective planner and concurrent bounded workers | DefensePlanner e worker budget de cinco, execução sequencial in-process em fixtures; sem planner persistido nem scheduler distribuído | [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24), [ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16) (v0.5) |
| Shared security graph and provenance | Contexto/evidence IDs; grafo compartilhado temporal não implementado | [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15) (v0.4), com [ADF-010 #13](https://github.com/DevComputaria/devriskops-adf/issues/13) |
| MCP servers/clients, least privilege and allowlisted typed tools | Sem MCP runtime; advisor restrito e workers determinísticos in-process | [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16) (v0.5); contrato read-only testado ponta a ponta |
| Secure event/decision store, OIDC, signed approvals, tenant isolation | Journal SHA-256 local, tokens compartilhados de lab; identidade e storage multi-instance pendentes | [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12) (v0.3) |
| OpenTelemetry traces, metrics and audit; replay and adversarial evaluation | OTLP e instrumentos iniciais, replay de journal e regressões; falta contrato end-to-end e replay da orquestração | [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23) (v0.3), [ADF-006 #9](https://github.com/DevComputaria/devriskops-adf/issues/9) (v0.2.1 kernel), [ADF-022 #26](https://github.com/DevComputaria/devriskops-adf/issues/26) (v0.5), [ADF-017 #20](https://github.com/DevComputaria/devriskops-adf/issues/20) (v0.7 longitudinal) |

O requisito de scheduler, budgets e hard deadlines que também aparecia na v0.2 inicial fica explicitamente em ADF-021. O workflow do catálogo é ADF-014 e não duplica planner/scheduler.

## 2. Arquitetura-alvo proposta (não implementada)

```mermaid
flowchart TD
  A[Eventos e contexto autorizado] --> B[Store e grafo com provenance]
  B --> C[Objective Planner persistente]
  C --> D[Validador de plano e orçamento]
  D -->|Plano válido| E[Scheduler bounded e checkpoints]
  D -->|Inválido| X[Negação auditada]
  E --> F[Workers isolados read-only]
  F --> G[MCP Tool Broker allowlist]
  G --> H[Fontes homologadas]
  H --> G
  G --> F
  F --> I[Resultados estruturados e evidências]
  I --> J[Workflow do catálogo]
  J --> K[Policy review e revisão humana]
  K --> L[Proposta para kernel existente]
  B --> M[Audit externo]
  E --> M
  K --> M
  M --> N[Replay offline e avaliação]
```

Nenhuma conexão do planner/scheduler/MCP ao atuador. O kernel mantém sua fronteira de autorização; review_ready do catálogo não é execution_authorized. O caminho acima só investiga/propõe. As capacidades de resposta atuais e futuras continuam sob gates separados.

## 3. Plano de trabalho e ordem

| Incremento | Tickets | Resultado verificável |
|---|---|---|
| Pré-condição | #4–#9 (v0.2.1) | Kernel reforçado, CI e contratos aprovados |
| 3A — Trusted Runtime | #10 → #11 → #12 → #23 | Store, identidade/tenant, approvals criptograficamente verificáveis, cadeia de custódia e OTEL correlacionados |
| 3B — Knowledge | #13 → #14 e #15 | Coleta read-only autorizada, regras piloto, grafo provenance |
| 3C — Planner e broker | #24 e #16 depois dos pré-requisitos | Planos persistidos validados; MCP cliente/servidor read-only e workers isolados |
| 3D — Scheduler | #25 após #23/#24/#16 | Concorrência bounded, quotas por tenant/case, deadline, checkpoint/lease, resultados parciais |
| 3E — Workflow de investigação | #17 após #14/#15/#16/#24/#25 | Três playbooks piloto de identidade, API e K8s com evidências verificadas, retomada e escalonamento |
| 3F — Adversarial replay | #26 após #9/#15/#16/#17/#23/#24/#25 | Reprodução offline sem side effects, matriz de riscos, CI verde |
| Gate de saída | #27 | Somente após evidências de todos os tickets em main, revisão independente e ambiente autorizado |

Depois do gate: ADF-015/016 (v0.6) em sandbox autorizada, ADF-017/018 (v0.7) com avaliação longitudinal e homologação. Não há prazo definido nem provisionamento automático.

## 4. Tasks complementares

### ADF-019 — OpenTelemetry end-to-end e correlação de auditoria

[ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23) — v0.3.0, P0.

- **Entrada:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12) concluídas, gate da versão e autorização aplicável.
- **Trabalho:** Expandir OTEL existente (ActivitySource/Meter, traces de workers e métricas de contexto) com contrato de instrumentação dos sete planos e correlação tenant/case/plan/evidence/decision sem dados sensíveis; spans de transição, tempo, erros/fail-closed, OPA, journal/outbox e verificação; medir cardinalidade, gaps e saúde do collector. Learning só instrumenta replay/revisão atualmente disponível; futuros planos estendem o contrato. Telemetria operacional não substitui a auditoria durável.
- **Saída:** Testar trace completo do lab e correlação com journal/decisão, propagação assíncrona, collector indisponível, ausência de tokens/payload/PII e cardinalidade limitada; matriz dos sete planos identifica cobertura real e lacunas. CI verifica exportação em collector de teste; falha de telemetria não apaga auditoria nem concede ação; extensão ao planner/scheduler em ADF-020/021.
- **Código candidato:** src/Adf.Core/AdfTelemetry.cs; src/Adf.Api; compose.lab.yml; deploy/; docs/TESTING.md.
- **Entrega:** PR independente com contrato, testes e evidências em conformidade com AGENTS.md; somente fechar a issue quando o aceite estiver cumprido.

### ADF-020 — Objective Planner persistente e plano de investigação versionado

[ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24) — v0.5.0, P1.

- **Entrada:** [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15) concluídas, gate da versão e autorização aplicável.
- **Trabalho:** Evoluir DefensePlanner determinístico sem substituir fixture provider: objetivos defensivos tipados, Plan/Step/Dependency/ExpectedEvidence/StopCondition, schema versionado, snapshot digest, source references e tenant; persistir plano e estado em store ADF-008, validar DAG acíclico, allowlist de worker, limites e plano congelado antes do despacho. Model advisor pode sugerir candidato estruturado sem autorização, comandos ou ferramenta livre; plano inválido requer revisão.
- **Saída:** Plano persistido e legível após restart; serialização/digest determinísticos para mesmos inputs e versões; rejeitar ciclo, worker desconhecido, objetivo/escopo inválido, evidência cruzada, orçamento excessivo e plano adulterado; registros e logs correlacionados; nenhuma mudança de política/atuador; teste de regressão do planner atual.
- **Código candidato:** src/Adf.Core/Investigation.cs; Models.cs; agents/catalog.yaml; schemas/; tests/.
- **Entrega:** PR independente com contrato, testes e evidências em conformidade com AGENTS.md; somente fechar a issue quando o aceite estiver cumprido.

### ADF-021 — Scheduler concorrente bounded e orçamento de investigação

[ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25) — v0.5.0, P1.

- **Entrada:** [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23), [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24) concluídas, gate da versão e autorização aplicável.
- **Trabalho:** Despachar etapas planejadas somente para workers registrados e isolados do broker ADF-013: concorrência global/tenant/case, filas limitadas e backpressure, prioridade explícita, deadline e cancellation, lease/fencing e checkpoint por etapa; controlar orçamento de chamadas/tempo/tokens quando aplicável, impedir dupla reserva, retry restrito a leitura idempotente, agregação determinística e estado partial/expired/uncertain. Timeout cooperativo não é isolamento: testar enforcement no processo/worker; nunca despachar atuador.
- **Saída:** Testes com dois schedulers e workers de teste: fan-out/fan-in, limite de concorrência, saturação, timeout de worker que ignora cancelamento, crash/restart, lease perdido, duplicata, budget exhaustion e tenant cruzado; replay conserva ordenação determinística; status parcial bloqueia prontidão quando evidência obrigatória falta; zero efeito externo.
- **Código candidato:** src/Adf.Core; agents/; deploy/; tests/.
- **Entrega:** PR independente com contrato, testes e evidências em conformidade com AGENTS.md; somente fechar a issue quando o aceite estiver cumprido.

### ADF-022 — Harness de replay determinístico e avaliação adversarial de agentes

[ADF-022 #26](https://github.com/DevComputaria/devriskops-adf/issues/26) — v0.5.0, P0.

- **Entrada:** [ADF-006 #9](https://github.com/DevComputaria/devriskops-adf/issues/9), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17), [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23), [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24), [ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25) concluídas, gate da versão e autorização aplicável.
- **Trabalho:** Criar harness de avaliação da orquestração, não repetir suíte de kernel ADF-006: preservar plano/versão, snapshots, inputs normalizados, resultados de ferramentas redigidos, policy/decision e seeds; replay offline não chama modelo, MCP externo, cloud ou atuador. Exercitar tool output não confiável, prompt injection, evidência inventada, mixed tenant, mudança de policy, indisponibilidade, budget/deadline e resultados parciais; baseline para feedback de ADF-017.
- **Saída:** Comparar trajetória e decisão esperadas com replay; detectar divergência de plano/evidência/versão; fixtures positivas e negativas reproduzíveis, sem novas ações nem PII; nenhuma conclusão sem evidência mínima; CI publica matriz de regressão e limitações, sem confundir replay com inexplicável reprodução de LLM remoto.
- **Código candidato:** tests/; fixtures/; agents/; playbooks/; docs/TESTING.md.
- **Entrega:** PR independente com contrato, testes e evidências em conformidade com AGENTS.md; somente fechar a issue quando o aceite estiver cumprido.

## 5. Gate e invariantes

- Plano é tipado, registrado com versão/digest e escopo; nunca aceita comandos arbitrários ou resolver ferramentas desconhecidas.
- Identidade, tenant, fontes, autorização e policy continuam referências verificadas pelo servidor, não afirmações de um modelo.
- O scheduler não confere permissão; não excede orçamento/concorrência scopeados, não repete efeitos incertos e não considera resultado parcial como sucesso se evidência obrigatória falta.
- MCP faz leitura autorizada, com mínimo privilégio, isolamento e validação de tool output não confiável.
- Métricas OTEL se correlacionam a journal/audit, sem exportação de segredos ou dados financeiros, e não substituem cadeia de custódia.
- Replay offline não chama fontes live, modelo remoto ou atuador; divergências são reportadas, não corrigidas automaticamente.
- Três playbooks piloto com testes positivos/negativos e CI/review do mantenedor; zero ações indevidas no corpus testado, sem reivindicar segurança absoluta.
- Encerrar EPIC #27 explicitamente após checagem de evidências. Gates L0–L5 do roadmap permanecem; não habilitar produção nem novos atuadores nesta fase.

## 6. Operação e referência

O [plano de trabalho](WORK-PLAN.md) governa DoR/DoD; o [backlog](BACKLOG.md) mantém as tasks rastreáveis. O GitHub Issues é a fonte de status. Não iniciar código nesta atualização. A primeira tarefa da fila do programa permanece [ADF-001](tasks/ADF-001-CODEX.md).
