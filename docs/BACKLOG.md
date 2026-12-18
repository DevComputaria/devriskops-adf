# Backlog de trabalho — DevRiskOps ADF

Criado em 18/12/2026 para a baseline v0.2.0 + Knowledge Pack 1.0.0. IDs ADF-001 a ADF-022 são estáveis para rastreabilidade. Situação inicial dos tickets: abertos, não implementados. Consultar o GitHub para status atual.

P0: requisito bloqueante de segurança/confiabilidade. P1: entrega importante para evolução. P1 não significa dispensável se o gate da versão exigir sua conclusão. Não implica prazo nem licença aprovada.

A Fase 3 original é acompanhada no [EPIC #27](https://github.com/DevComputaria/devriskops-adf/issues/27) e em [PHASE-3-AGENT-ORCHESTRATION.md](PHASE-3-AGENT-ORCHESTRATION.md). O epic não é uma 23ª task de implementação.

## Tarefas e critérios de aceite

### ADF-001 — Contrato HTTP e decisões auditáveis

- **Issue:** [ADF-001 #4](https://github.com/DevComputaria/devriskops-adf/issues/4) | **Versão-alvo:** v0.2.1 | **Prioridade:** P0
- **Dependências:** Baseline.
- **Áreas candidatas:** src/Adf.Api/Program.cs; tests; README.md; docs/USAGE.md.
- **Escopo:** Definir envelope estável com reasonCode, caseId, correlationId e sem dados sensíveis; mapear autenticação/role, negação de policy, conflito de estado, TTL e validação. GET de caso negado continua consulta válida.
- **Aceite:** Testes HTTP dos fluxos positivos e negativos: 401/403/409/400 ou 422 conforme contrato documentado; negação persistida no journal; demo e live-lab existentes continuam passando.

### ADF-002 — Fortalecer binding de proposta e aprovação

- **Issue:** [ADF-002 #5](https://github.com/DevComputaria/devriskops-adf/issues/5) | **Versão-alvo:** v0.2.1 | **Prioridade:** P0
- **Dependências:** Baseline.
- **Áreas candidatas:** src/Adf.Core/Models.cs; DefenseEngine.cs; Policy.cs; policies/response.rego.
- **Escopo:** Vincular digest canônico do snapshot de evidências, assessment, contexto, escopo/UID, ação, modo, expiração e identidade; bind da versão/digest da política efetivamente avaliada, distinguindo versão não verificável do OPA remoto. Legacy journal legível, autorização legacy não reutilizável.
- **Aceite:** Qualquer alteração em evidência, alvo, TTL, política ou binding invalida autorização; replay e restart compatíveis; OPA não concede permissões novas; testes de race e expiração.

### ADF-003 — Checkpoint independente do journal

- **Issue:** [ADF-003 #6](https://github.com/DevComputaria/devriskops-adf/issues/6) | **Versão-alvo:** v0.2.1 | **Prioridade:** P0
- **Dependências:** Baseline.
- **Áreas candidatas:** src/Adf.Core/Journal.cs; docs/SECURITY.md ou SECURITY.md; tests.
- **Escopo:** Preservar a cadeia SHA-256 existente; especificar exportação/verificação de checkpoints sequência+hash obtidos fora do domínio do escritor; tratar truncamento final e reescrita de toda a cadeia; não alegar imutabilidade externa neste incremento.
- **Aceite:** Teste detecta truncamento/recomputação quando checkpoint independente confiável é fornecido; ausência de checkpoint é explicitamente não ancorada; replay anterior e fail-closed preservados.

### ADF-004 — SBOM, proveniência e CI de supply chain

- **Issue:** [ADF-004 #7](https://github.com/DevComputaria/devriskops-adf/issues/7) | **Versão-alvo:** v0.2.1 | **Prioridade:** P1
- **Dependências:** Baseline.
- **Áreas candidatas:** .github/workflows/; azure-pipelines.yml; docs/TESTING.md.
- **Escopo:** Gerar CycloneDX para .NET e imagem OCI, associar ao digest, inventariar dependências, ações pinadas após revisão; preparar atestação/assinatura verificável; nenhum release/tag automático não aprovado.
- **Aceite:** CI gera e valida SBOM, armazena artefatos, verifica digest/proveniência na pipeline homologada, negativa de assinatura inválida; documenta limites e execução real.

### ADF-005 — ADR de licença e contribuição (decisão do mantenedor)

- **Issue:** [ADF-005 #8](https://github.com/DevComputaria/devriskops-adf/issues/8) | **Versão-alvo:** v0.2.1 | **Prioridade:** P1
- **Dependências:** Baseline.
- **Áreas candidatas:** docs/adr/; README.md.
- **Escopo:** Registrar opções Apache-2.0, MIT e manter sem licença; inventariar autoria, contribuições e licenças de dependências/fontes; aguardar autorização explícita do titular antes de publicar LICENSE.
- **Aceite:** ADR revisado pelo mantenedor; decisão documentada; sem adicionar licença ou conceder direitos sem aprovação explícita.

### ADF-006 — Testes de propriedade e adversariais do kernel

- **Issue:** [ADF-006 #9](https://github.com/DevComputaria/devriskops-adf/issues/9) | **Versão-alvo:** v0.2.1 | **Prioridade:** P0
- **Dependências:** [ADF-001 #4](https://github.com/DevComputaria/devriskops-adf/issues/4), [ADF-002 #5](https://github.com/DevComputaria/devriskops-adf/issues/5), [ADF-003 #6](https://github.com/DevComputaria/devriskops-adf/issues/6).
- **Áreas candidatas:** tests/Adf.Tests; tests/Adf.Phase2.Tests; policies; fixtures.
- **Escopo:** Modelar invariantes de transição, autorização, TTL, falha OPA, replay, identidade, binding e resultado ambíguo; fuzzing de entrada (fixtures sintéticas), seeds reproduzíveis, corpus de regressão.
- **Aceite:** Nenhuma transição proibida nos casos gerados; reprodução por seed; regressões .NET, Rego, Python e kind CI verdes; incluir resultados e limitações em PR.

### ADF-007 — Identidade OIDC e isolamento de tenant

- **Issue:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10) | **Versão-alvo:** v0.3.0 | **Prioridade:** P0
- **Dependências:** [ADF-002 #5](https://github.com/DevComputaria/devriskops-adf/issues/5), [ADF-006 #9](https://github.com/DevComputaria/devriskops-adf/issues/9).
- **Áreas candidatas:** src/Adf.Api; src/Adf.Core; deploy/; policies/.
- **Escopo:** Trocar tokens compartilhados fora do lab por identidade individual, validar issuer/audience/expiração, mapear roles e tenant autorizado no servidor; approvals assinados ou atestados e vinculados; negar self-approval e acesso cross-tenant.
- **Aceite:** Testes com IdP de teste para token inválido, cross-tenant, impersonação, aprovações reutilizadas, rotação; verificar assinatura/atestação criptográfica vinculada ao issuer, subject, tenant, proposal binding, policy e expiração, rejeitar assinatura inválida, replay e revogação conforme contrato; nenhuma credencial real; lab legacy isolado.

### ADF-008 — PostgreSQL, outbox e coordenação durável

- **Issue:** [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11) | **Versão-alvo:** v0.3.0 | **Prioridade:** P0
- **Dependências:** [ADF-002 #5](https://github.com/DevComputaria/devriskops-adf/issues/5), [ADF-003 #6](https://github.com/DevComputaria/devriskops-adf/issues/6), [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10).
- **Áreas candidatas:** src/Adf.Core; src/Adf.Api; migrations/; .devcontainer/.
- **Escopo:** ADR armazenamento; tenant-scoped journal append transacional, dedupe/idempotency, versão otimista, outbox/leases com fencing, reconciliar uncertain via readback; migração e rollback do JSONL; não prometer exactly-once externo.
- **Aceite:** Teste concorrente com duas instâncias, crash antes/depois de efeito, lease expirado, restauração e retry sem efeito duplicado; PostgreSQL no devcontainer e migrações CI.

### ADF-009 — Cadeia de custódia e auditoria externa

- **Issue:** [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12) | **Versão-alvo:** v0.3.0 | **Prioridade:** P0
- **Dependências:** [ADF-003 #6](https://github.com/DevComputaria/devriskops-adf/issues/6), [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11).
- **Áreas candidatas:** src/Adf.Core; deploy/; docs/.
- **Escopo:** Exportar checkpoints/artefatos protegidos a domínio de confiança separado; definir assinatura, rotação, verificação, retenção, ACL e redaction; trilha de aprovação e decisão versionada.
- **Aceite:** Teste de integridade contra rewrite/truncamento, falha de armazenamento, rotação, restauração e validação por verificador independente; política de retenção revisada.

### ADF-010 — Coleta autenticada e normalização DevRiskOps

- **Issue:** [ADF-010 #13](https://github.com/DevComputaria/devriskops-adf/issues/13) | **Versão-alvo:** v0.4.0 | **Prioridade:** P1
- **Dependências:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12).
- **Áreas candidatas:** integrations/; knowledge/collection-contracts.json; src/Adf.Core/Context.cs.
- **Escopo:** Priorizar Wazuh/Elastic, Cloud Armor/Pub/Sub, AWS WAF/ALB, EKS/GKE audit, OTEL .NET e TEA/Dependency-Track; só leitura; origem, freshness, escopo, IDs e minimização validados; contratos para SQL/Pix sem dados financeiros.
- **Aceite:** Primeiro fluxo real read-only em staging autorizado, depois outros por adaptador e matriz de campos; testes de atrasos, amostragem, duplicatas, identidade/ativo desconhecido, redaction; preview não equivale a bloqueio.

### ADF-011 — Detection as Code — piloto Sigma/EQL e curadoria MITRE

- **Issue:** [ADF-011 #14](https://github.com/DevComputaria/devriskops-adf/issues/14) | **Versão-alvo:** v0.4.0 | **Prioridade:** P1
- **Dependências:** [ADF-010 #13](https://github.com/DevComputaria/devriskops-adf/issues/13).
- **Áreas candidatas:** detection/; knowledge/; scripts/catalog.py; tests/catalog/.
- **Escopo:** Implementar loader/validação, compilação para backend homologado, versionamento, provenance e promoção revisão→shadow; piloto identidade, borda, runtime K8s e supply chain; fixar release ATT&CK e revisar Engage/D3FEND/ATLAS com atribuição.
- **Aceite:** Pelo menos quatro regras representativas avaliadas contra corpus positivo/negativo e eventos staging; resultados e versão de regras registrados; Navigator distingue mapeamento de cobertura medida; não importar procedimentos ofensivos.

### ADF-012 — Grafo de conhecimento e proveniência

- **Issue:** [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15) | **Versão-alvo:** v0.4.0 | **Prioridade:** P1
- **Dependências:** [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-010 #13](https://github.com/DevComputaria/devriskops-adf/issues/13).
- **Áreas candidatas:** src/Adf.Core; knowledge/; schemas/.
- **Escopo:** Modelar Asset, Identity, Evidence, Event, Case, Detection, Playbook, Policy, Decision, Action e Verification; arestas temporais com fonte, confiança e tenant; avaliar grafo relacional vs dedicado; TEA como fonte contextual.
- **Aceite:** Consultas reproduzíveis evento→ativo→identidade→evidência→decisão, conflitos/freshness explícitos, isolamento tenant, teste de correlação com fatos ausentes e fonte conflitante.

### ADF-013 — Workers isolados e MCP Tool Broker

- **Issue:** [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16) | **Versão-alvo:** v0.5.0 | **Prioridade:** P1
- **Dependências:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15).
- **Áreas candidatas:** src/; agents/; deploy/; policies/.
- **Escopo:** Separar processos com identidade e capacidades mínimas; MCP somente ferramentas tipadas allowlisted, orçamento, deadline, limites de payload, egress e sanitização; sem shell ou execução arbitrária; modelo não autoriza ação.
- **Aceite:** Teste de prompt injection em tool output, tool não autorizada, timeout, quota, rede negada e worker comprometido; agente não consegue chamar atuador nem acessar tenant alheio. Entregar cliente e servidor MCP de teste com contrato read-only, autenticação e allowlist ponta a ponta; ADF-021 cobre scheduler e orçamento agregado.

### ADF-014 — Orquestração executável de playbooks

- **Issue:** [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17) | **Versão-alvo:** v0.5.0 | **Prioridade:** P1
- **Dependências:** [ADF-011 #14](https://github.com/DevComputaria/devriskops-adf/issues/14), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24), [ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25).
- **Áreas candidatas:** playbooks/catalog.json; policies/catalog; src/Adf.Core; tests.
- **Escopo:** Converter catálogo versionado em workflow de coleta/investigação com etapas tipadas, evidência obrigatória, checkpoint, stop conditions, escalation e review; invalidar quando fonte/ativo não verificável; sem autorização de execução pelo catálogo.
- **Aceite:** Pelo menos três playbooks em staging read-only (identidade, API e K8s), workflow resumível e determinístico no replay; OPA review_ready nunca autoriza live; testes de fontes faltantes.

### ADF-015 — Action Broker e contenção granular em sandbox

- **Issue:** [ADF-015 #18](https://github.com/DevComputaria/devriskops-adf/issues/18) | **Versão-alvo:** v0.6.0 | **Prioridade:** P1
- **Dependências:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17), [ADF-022 #26](https://github.com/DevComputaria/devriskops-adf/issues/26).
- **Áreas candidatas:** src/; policies/; deploy/; fixtures/.
- **Escopo:** ADR de capacidade para isolamento restrito de recurso descartável: allowlist de alvo/UID, preflight/diff, aprovação humana, TTL, kill switch, outbox, readback independente e rollback; avaliar WAF e identidade apenas em sandboxes dedicadas em PRs independentes.
- **Aceite:** Uma ação reversível homologada de ponta a ponta na sandbox, rollback e falhas parciais testados, scope/RBAC mínimo; nenhuma credencial/produção/mutação financeira; não confundir scale-to-zero com contenção universal.

### ADF-016 — Deception e Identity Deception — MITRE Engage

- **Issue:** [ADF-016 #19](https://github.com/DevComputaria/devriskops-adf/issues/19) | **Versão-alvo:** v0.6.0 | **Prioridade:** P1
- **Dependências:** [ADF-010 #13](https://github.com/DevComputaria/devriskops-adf/issues/13), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15), [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17), [ADF-015 #18](https://github.com/DevComputaria/devriskops-adf/issues/18).
- **Áreas candidatas:** knowledge/engage-mappings.json; playbooks/; policies/catalog; deploy/.
- **Escopo:** Planejamento Engage com objetivos, gating, honeytokens/decoys sintéticos próprios, isolamento, monitoramento e after-action; alerta de uso indevido de identidade sintética; não interagir com terceiros nem usar identidades reais falsas.
- **Aceite:** Detecção e coleta admitidas apenas em sandbox segregada; teste de fuga/stop, expiração/limpeza, correlacionar sinais, revisão humana; nenhum token real ou acesso externo.

### ADF-017 — Shadow mode, avaliação e melhoria supervisionada

- **Issue:** [ADF-017 #20](https://github.com/DevComputaria/devriskops-adf/issues/20) | **Versão-alvo:** v0.7.0 | **Prioridade:** P1
- **Dependências:** [ADF-011 #14](https://github.com/DevComputaria/devriskops-adf/issues/14), [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17), [ADF-022 #26](https://github.com/DevComputaria/devriskops-adf/issues/26).
- **Áreas candidatas:** tests/; docs/; observability/.
- **Escopo:** Corpus versionado com truth labels, casos falsos positivos/negativos, drift, replay e custo; medir precisão, recall, cobertura testada, latência, disponibilidade, carga de revisão e evidência; mudanças via PR (sem self-modification). Iniciar corpus no v0.4.
- **Aceite:** Baseline e período shadow aprovados; 100% das propostas com evidência/versão rastreáveis e zero ações não autorizadas nos testes; thresholds calibrados por domínio e dono; relatório de regressão e feedback.

### ADF-018 — Homologação de infraestrutura e critérios de promoção

- **Issue:** [ADF-018 #21](https://github.com/DevComputaria/devriskops-adf/issues/21) | **Versão-alvo:** v0.7.0 | **Prioridade:** P1
- **Dependências:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12), [ADF-015 #18](https://github.com/DevComputaria/devriskops-adf/issues/18), [ADF-017 #20](https://github.com/DevComputaria/devriskops-adf/issues/20).
- **Áreas candidatas:** deploy/; .devcontainer/; docs/DEPLOY-AWS-EKS.md; docs/DEPLOY-GCP-GKE.md; docs/DEPLOY-GCP-CLOUD-RUN.md.
- **Escopo:** Desenvolver infra reproduzível em kind e staging EKS/GKE; Cloud Run apenas serviços stateless read-only/gov com persistência externa, sem kubectl/live executor; workload identity, secret manager, rede, backup/restore, OTel/FinOps e plano de incidentes.
- **Aceite:** Homologação por ambiente e autorização do proprietário antes de provisionar; testes de DR, quotas, egress, isolamento, operação e custo; produção continua bloqueada até revisão independente e gate explícito.

### ADF-019 — OpenTelemetry end-to-end e correlação de auditoria

- **Issue:** [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23) | **Versão-alvo:** v0.3.0 | **Prioridade:** P0
- **Dependências:** [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12).
- **Áreas candidatas:** src/Adf.Core/AdfTelemetry.cs; src/Adf.Api; compose.lab.yml; deploy/; docs/TESTING.md.
- **Escopo:** Expandir OTEL existente (ActivitySource/Meter, traces de workers e métricas de contexto) com contrato de instrumentação dos sete planos e correlação tenant/case/plan/evidence/decision sem dados sensíveis; spans de transição, tempo, erros/fail-closed, OPA, journal/outbox e verificação; medir cardinalidade, gaps e saúde do collector. Learning só instrumenta replay/revisão atualmente disponível; futuros planos estendem o contrato. Telemetria operacional não substitui a auditoria durável.
- **Aceite:** Testar trace completo do lab e correlação com journal/decisão, propagação assíncrona, collector indisponível, ausência de tokens/payload/PII e cardinalidade limitada; matriz dos sete planos identifica cobertura real e lacunas. CI verifica exportação em collector de teste; falha de telemetria não apaga auditoria nem concede ação; extensão ao planner/scheduler em ADF-020/021.

### ADF-020 — Objective Planner persistente e plano de investigação versionado

- **Issue:** [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24) | **Versão-alvo:** v0.5.0 | **Prioridade:** P1
- **Dependências:** [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15).
- **Áreas candidatas:** src/Adf.Core/Investigation.cs; Models.cs; agents/catalog.yaml; schemas/; tests/.
- **Escopo:** Evoluir DefensePlanner determinístico sem substituir fixture provider: objetivos defensivos tipados, Plan/Step/Dependency/ExpectedEvidence/StopCondition, schema versionado, snapshot digest, source references e tenant; persistir plano e estado em store ADF-008, validar DAG acíclico, allowlist de worker, limites e plano congelado antes do despacho. Model advisor pode sugerir candidato estruturado sem autorização, comandos ou ferramenta livre; plano inválido requer revisão.
- **Aceite:** Plano persistido e legível após restart; serialização/digest determinísticos para mesmos inputs e versões; rejeitar ciclo, worker desconhecido, objetivo/escopo inválido, evidência cruzada, orçamento excessivo e plano adulterado; registros e logs correlacionados; nenhuma mudança de política/atuador; teste de regressão do planner atual.

### ADF-021 — Scheduler concorrente bounded e orçamento de investigação

- **Issue:** [ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25) | **Versão-alvo:** v0.5.0 | **Prioridade:** P1
- **Dependências:** [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23), [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24).
- **Áreas candidatas:** src/Adf.Core; agents/; deploy/; tests/.
- **Escopo:** Despachar etapas planejadas somente para workers registrados e isolados do broker ADF-013: concorrência global/tenant/case, filas limitadas e backpressure, prioridade explícita, deadline e cancellation, lease/fencing e checkpoint por etapa; controlar orçamento de chamadas/tempo/tokens quando aplicável, impedir dupla reserva, retry restrito a leitura idempotente, agregação determinística e estado partial/expired/uncertain. Timeout cooperativo não é isolamento: testar enforcement no processo/worker; nunca despachar atuador.
- **Aceite:** Testes com dois schedulers e workers de teste: fan-out/fan-in, limite de concorrência, saturação, timeout de worker que ignora cancelamento, crash/restart, lease perdido, duplicata, budget exhaustion e tenant cruzado; replay conserva ordenação determinística; status parcial bloqueia prontidão quando evidência obrigatória falta; zero efeito externo.

### ADF-022 — Harness de replay determinístico e avaliação adversarial de agentes

- **Issue:** [ADF-022 #26](https://github.com/DevComputaria/devriskops-adf/issues/26) | **Versão-alvo:** v0.5.0 | **Prioridade:** P0
- **Dependências:** [ADF-006 #9](https://github.com/DevComputaria/devriskops-adf/issues/9), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15), [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17), [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23), [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24), [ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25).
- **Áreas candidatas:** tests/; fixtures/; agents/; playbooks/; docs/TESTING.md.
- **Escopo:** Criar harness de avaliação da orquestração, não repetir suíte de kernel ADF-006: preservar plano/versão, snapshots, inputs normalizados, resultados de ferramentas redigidos, policy/decision e seeds; replay offline não chama modelo, MCP externo, cloud ou atuador. Exercitar tool output não confiável, prompt injection, evidência inventada, mixed tenant, mudança de policy, indisponibilidade, budget/deadline e resultados parciais; baseline para feedback de ADF-017.
- **Aceite:** Comparar trajetória e decisão esperadas com replay; detectar divergência de plano/evidência/versão; fixtures positivas e negativas reproduzíveis, sem novas ações nem PII; nenhuma conclusão sem evidência mínima; CI publica matriz de regressão e limitações, sem confundir replay com inexplicável reprodução de LLM remoto.

## Relação entre fases e fluxo de entrega

Primeira fila: ADF-001, ADF-002 e ADF-003 (PRs pequenos e revisados; evitar conflito em arquivos comuns), ADF-004 e ADF-005 em trilhas distintas; ADF-006 fecha os invariantes. ADF-007→ADF-008→ADF-009→ADF-019 conclui o trusted runtime. Coleta ADF-010 habilita ADF-011 e ADF-012; ADF-013 (MCP e isolamento) e ADF-020 (planner) precedem ADF-021 (scheduler), que junto ao catálogo precede ADF-014 (playbooks); ADF-022 encerra o replay adversarial. ADF-015 e ADF-016 ficam bloqueados até suas dependências, encerramento do epic #27 e autorização de sandbox. ADF-017 pode começar com desenho do corpus na fase de detecção; sua avaliação longitudinal usa ADF-022 e a homologação final requer as dependências satisfeitas.

Não executar tickets futuros simplesmente porque estão abertos. As dependências são técnicas mínimas; as gates do [roadmap](ROADMAP.md) e revisão de escopo permanecem soberanas.

Para o ciclo inicial, use [ADF-001-CODEX.md](tasks/ADF-001-CODEX.md). Para cada nova tarefa, seguir o [plano](WORK-PLAN.md).
