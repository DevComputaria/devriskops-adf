# Plano de trabalho — DevRiskOps ADF

## 1. Objetivo e cadência

Entregar defesa agêntica utilizável com evidência e atuação em ambientes autorizados, sem deixar o laboratório estagnar nem relaxar sua governança. Baseline 18/12/2026. A ordem é proposta, sem estimativas de calendário desde que capacidade da equipe e ambientes não foram informados. Revisar escopo por incremento.

| Incremento | Trabalho concreto | Evidência de entrega |
|---|---|---|
| I1 | ADF-001: corrigir contrato HTTP | PR pequeno, localhost/API smoke incluindo recusas, documentação |
| I2 | ADF-002: bind de evidências e política | testes de alteração de snapshot + política + TTL e replay legacy |
| I3 | ADF-003: checkpoint externo verificável | casos de rewrite/truncamento, procedimento do operador |
| I4 | ADF-004: SBOM/proveniência; ADF-005: ADR licença | artefatos CI verificáveis; decisão do mantenedor (não publicar licença sem autorização) |
| I5 | ADF-006: adversarial/property suite e regressão | relatório com seeds, testes negativos e CI incluindo kind |
| I6+ | Trusted Runtime: ADF-007/008/009/019 | identidade, store, audit e OTEL correlacionados |
| I7+ | Detection & Knowledge: ADF-010/011/012 | coleta homologada, regras piloto, grafo |
| I8+ | Agent Orchestration: ADF-013 + ADF-020 → ADF-021 → ADF-014 → ADF-022 | planner/scheduler/worker/replay; gate Fase 3 original (EPIC #27) |
| I9+ | ADF-015/016 e ADF-017/018 somente após gates aplicáveis | sandbox autorizada, shadow e homologação; PRs individuais |

## 2. Workflow de engenharia (humano, Codex ou outro coding agent)

1. Ler AGENTS.md, issue, roadmap, backlog, arquitetura, segurança e testes do repositório na main atual. Confirmar base SHA e verificar se a implementação já existe. Não replicar o journal hash-chain existente.
2. Elaborar plano curto do PR (escopo, arquivos, limites de confiança, riscos, testes, compatibilidade). Se faltar aprovação de licença, cloud, credencial ou sandbox, registrar blocker e aguardar decisão.
3. Implementar em branch isolada `feature/adf-NNN-descricao`. Uma tarefa ou fatia coerente por PR; nenhum push direto na main.
4. Testar positivo, negativo, limites, falhas de dependências e regressão. Preservar fixtures sintéticas e integração kind.
5. Revisar diffs de permissões, secrets, dependências e policies. Atualizar documentação/API/runbook correspondente.
6. Abrir PR referenciando issue. Usar `Closes #N` somente quando todos os critérios de aceite forem realmente atendidos e o fechamento ocorrer no merge; senão, `Refs #N`.
7. Anexar evidências (comandos, versão, resultados, CI, artefatos sem dados sensíveis, testes não executados). Revisão independente do autor; decisão final do mantenedor.
8. Após merge, confirmar CI na main, atualizar status e evidência, reavaliar o gate da fase. Em falha, abrir regressão e manter execução bloqueada.

### Definition of Ready

- Issue tem finalidade, critérios objetivos, precedências, riscos, responsáveis a designar e fronteiras com itens fora de escopo.
- Ambiente, dados e permissões necessários estão disponíveis/autorizados; dependências técnicas satisfeitas.
- Plano de migração/compatibilidade e rollback quando aplicável.
- Para detecção: fonte, campos, corpus rotulado, domínio independente e métrica de aceitação definidos.
- Para ação real: proprietário, alvo imutável, test sandbox, preflight, autorização, blast radius, readback e rollback documentados antes de código/live.

### Definition of Done

- Contrato/ADR/testes e documentação estão versionados; todos os critérios da issue atendidos ou ticket permanece aberto.
- CI integral da API, core, phase2, policies, catálogo e kind passa quando afetado. Não classificar teste não executado como sucesso.
- Invariantes: nenhum bypass de role, tenant, binding, TTL, escopo, veto OPA; zero ações não autorizadas nos casos de teste; resultado incerto não aciona retry cego.
- Nenhuma credencial real, payload financeiro, dado pessoal bruto ou identificador produtivo em repo/artefatos.
- Revisão do mantenedor e evidência do commit em main; verificar o resultado do merge. Para mudanças de risco elevado, revisão de segurança adicional.
- Não alegar conformidade regulatória, produção pronta ou cobertura ATT&CK apenas com associação a técnicas.

## 3. Trilhas transversais

| Trilha | Entregáveis |
|---|---|
| Kernel e governance | Estado/HTTP, binding canônico, identity/tenant, approval e policy decision ID/digest, OPA tests |
| Evidence & persistence | Proveniência, freshness, hash/anchor, armazenamento e outbox, DR, evidência externa |
| Perception & Detection | Wazuh/Elastic + TEA, WAF/Cloud Armor, K8s audit, .NET/OTEL, regras revisadas e corpus |
| Knowledge & playbooks | ATT&CK, Engage, D3FEND, ATLAS, fontes NIST/CISA/OWASP e CACAO/STIX/OCSF; relações e versionamento |
| Agents & MCP | Objective planner persistente e versionado, scheduler bounded, workers isolados, tool broker allowlist, quotas, replay e feedback humano |
| Active defense | Somente sandbox autorizada, ações tipadas e reversíveis, blast radius, kill switch, verificação |
| Platform & supply chain | devcontainer, CI/CD, SBOM/provenance, EKS/GKE/Cloud Run, observabilidade, FinOps |

Referências e termos de uso: usar [sources.json](../knowledge/sources.json) e [estratégia de coleta](EVIDENCE-COLLECTION.md) como ponto de partida. Wazuh/Elastic continuam como fontes; TEA/Dependency-Track contextualiza a exposição. Para referências de produto (Vigil, Tracecat, Argus, AiSOC, Torq/Tines/XSOAR), uma comparação documental é atividade de pesquisa, não obrigação de portar código ou alegar equivalência. Revisar autoria e condições de uso antes de incorporar qualquer material.

## 4. Testes e evidências de aceitação

| Camada | Baseline / incremento |
|---|---|
| Unit e contract | Executáveis .NET existentes; testes HTTP negativos, binding, freshness, serialização e compatibilidade |
| Policy | OPA response + catálogo, malformed/timeout e invariantes geradas; aprovação de policy distinta da aprovação de ação |
| Persistência | Journal replay e tamper existentes; checkpoint independente, migração PG, concorrência e crash/reconcile |
| Detection | Corpus positivo/negativo, replay, precisão por domínio e consulta verificável; regras de piloto com versões |
| Agent & tools | Injection em telemetry e tool output tratados como dados; ferramenta/tenant proibido, quotas, isolamento e timeout; persistência do plano, concorrência e replay adversarial offline (ADF-020/021/022) |
| Telemetria | Contrato ADF-019 dos sete planos, correlação com audit, collector indisponível, redaction e teste de cardinalidade; sem substituir o journal |
| E2E | Demo simulado e kind com ação real descartável existentes; novas capacidades somente em sandbox própria com rollback e readback |
| Operations | DR, backup restore, rotação de chaves, audit independent, observabilidade e alertas |

Consultar [TESTING.md](TESTING.md) para comandos atuais. Para validar baseline: build/run dos dois projetos de teste .NET, OPA response/catalog e Python catalog; smoke API; workflow kind. A execução de CI no commit é evidência, documentação sozinha não é teste.

## 5. Estratégia de ambientes

| Ambiente | Infraestrutura e fronteira |
|---|---|
| Devcontainer / kind | .NET 10, Python, OPA, Docker/K8s de teste, fixtures, OTEL collector existente. Adicionar Postgres e IdP teste em v0.3 por PR controlado; evidência externa emulada separadamente com limitação explícita |
| AWS EKS | Usar overlay e plano existentes. Staging isolado, workload identity, egress mínimo, storage gerenciado, secrets manager, métricas, custos e backup. Nenhum provisionamento sem autorização. Wazuh/ALB/WAF CloudTrail como fontes read-only quando homologadas |
| GCP GKE | Staging isolado, identidade de workload, egress restrito, armazenamento/auditoria segregada, Cloud Audit Logs; Cloud Armor → sink/Pub/Sub para coleta autorizada |
| GCP Cloud Run | Relacionar somente API/serviços stateless de governança/ingestão read-only com persistência externa e autenticação; não hospedar atuador Kubernetes nem assumir durabilidade de filesystem local |
| Produção | Bloqueada neste plano. Revisão formal de risco, dono do ativo, privacidade, DR, suporte, change control e autorização específica |

Planos atuais: [infra](INFRASTRUCTURE.md), [EKS](DEPLOY-AWS-EKS.md), [GKE](DEPLOY-GCP-GKE.md), [Cloud Run](DEPLOY-GCP-CLOUD-RUN.md). Os planos não significam deploy executado. Infra futura e FinOps devem ser validados com contas e limites autorizados.

## 6. Métricas e feedback

As metas abaixo são critérios propostos; não são medidas de desempenho do código atual. Definir valores por fonte/domínio antes do piloto com equipe SOC/dono do ambiente.

| Métrica | Cálculo / critério |
|---|---|
| Autorização indevida | Número de ações sem autorização válida; zero em testes e operação autorizada |
| Rastreabilidade | Propostas com evidence IDs, snapshot/digests, versão de policy, sujeito e timestamps verificáveis / total; objetivo 100% para o piloto |
| Freshness/completude | Evidências atendendo janela e requisitos / evidências exigidas; gaps bloqueiam ou escalam |
| Precision / recall | TP/(TP+FP), TP/(TP+FN) em corpus rotulado; publicar tamanho e limitações; calibrar limiares |
| Cobertura de detecção comprovada | Técnicas testadas positivamente e negativamente / conjunto explicitamente em escopo; não usar mapeamentos como numerador |
| Tempo e carga de revisão | P50/P95 do tempo de investigação/verificação, volume de escalonamentos e falsos positivos; definir SLO após baseline |
| Efetividade e segurança de resposta | Efeitos confirmados por readback, rollbacks verificados, estados uncertain, incidentes colaterais; uncertain exige reconciliação |
| Custo | Ingestão/storage, processamento, LLM/tool calls autorizadas, e segurança de operação por caso/ambiente |

Feedback revisado gera mudança de catálogo, regra ou política por PR, corpus atualizado e regressão; **não** autopromoção de regras ou self-modifying policies.

## 7. Riscos e decisões pendentes

| Risco | Mitigação / ticket |
|---|---|
| Journal inteiramente reescrito por escritor privilegiado | ADF-003/009: checkpoints independentes, cadeia de custódia, não confundir hash local com imutabilidade |
| Identidade compartilhada / conflito de tenant | ADF-007 e ADF-008: identidade, storage scoped, testes negativos |
| Duplicação de efeito externo após crash | ADF-008/015: lease/fencing, idempotência quando suportada e reconciliação, não prometer exactly-once |
| Detecção fraca, falso positivo, evidência não verificada | ADF-010/011/012/017: provenance, corpus e shadow |
| Agente privilegiado ou prompt injection | ADF-013/014: broker tipado, isolamento, veto, revisão |
| Contenção causa indisponibilidade | ADF-015/016: sandbox, scope/budget, blast radius e verificação independente |
| Licença e reutilização | ADF-005: decisão pelo mantenedor, sem alteração de licença neste roadmap |
| Lab eterno / escopo cresce sem entregas | Gates do roadmap, slices verticais, revisão de métricas, prioridade dos tickets |

## 8. Fase 3 original

A [organização anterior](PHASE-3-AGENT-ORCHESTRATION.md) está preservada no [EPIC #27](https://github.com/DevComputaria/devriskops-adf/issues/27). ADF-019/020/021/022 complementam os tickets existentes, sem duplicar seu escopo. ADF-014 depende do planner e scheduler; ADF-015 depende do harness adversarial e do gate do epic; ADF-017 consome o harness para avaliação longitudinal. A fase permanece pendente. Não iniciar o kernel ou os agentes enquanto o mantenedor estiver revisando a organização do trabalho.

## 9. Próxima ação

Executar [ADF-001](tasks/ADF-001-CODEX.md) em novo PR após aprovação deste planejamento. Os outros tickets já estão disponíveis no [backlog](BACKLOG.md). Sem iniciar implementação de versões futuras nesta etapa documental.
