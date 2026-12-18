# Roadmap — DevRiskOps ADF

Baseline revisada em 18/12/2026. Versão de runtime: v0.2.0 (conforme README); conteúdo: Knowledge Pack 1.0.0. As próximas versões são alvos propostos, não releases publicadas, prazos contratados nem autorização operacional.

## 1. Estado atual comprovado

Baseline `main`: [b5decbede](https://github.com/DevComputaria/devriskops-adf/commit/b5decbede13fb841d7e2327fe2701a85dd6b5d04).

| Entrega | Estado | Limite |
|---|---|---|
| [v0.1 / PR #1](https://github.com/DevComputaria/devriskops-adf/pull/1) | Incorporado | Kernel determinístico, eventos/cases, investigação, políticas, aprovação, simulação, rollback, replay |
| [v0.2 / PR #2](https://github.com/DevComputaria/devriskops-adf/pull/2) | Incorporado | Wazuh/Elastic/TEA read-only opcionais, advisor restrito, OTLP, devcontainer/Compose, overlays EKS/GKE, plano Cloud Run; Scale real somente no deployment descartável do lab |
| [Knowledge Pack / PR #3](https://github.com/DevComputaria/devriskops-adf/pull/3) | Incorporado | 34 playbooks, 21 contratos de evidência, 29 fontes, 12 hipóteses ATT&CK, oito atividades Engage; schema, CLI e OPA review-only, não um motor de execução |
| [CI do runtime](https://github.com/DevComputaria/devriskops-adf/actions/runs/50222447787) e [CI de conhecimento](https://github.com/DevComputaria/devriskops-adf/actions/runs/50222447796) | Ambas concluídas com sucesso na baseline | Inclui teste de lab Kubernetes e regressões de catálogo; não prova implantação cloud ou segurança de produção |

O journal já encadeia snapshots SHA-256 e sequência; o problema é não possuir ancoragem independente e armazenamento multi-instância. Dois tokens de lab não caracterizam identidade individual. As regras e workers existentes são determinísticos e declarativos, não um runtime Sigma/EQL/MCP. Ver [arquitetura](ARCHITECTURE.md), [segurança](../SECURITY.md) e [catálogo](KNOWLEDGE-PACKS.md).

## 2. Princípios de evolução

- Evidência antes da hipótese, hipótese antes da proposta, governança antes da ação, verificação independente após ação.
- ADF complementa Wazuh, Elastic, TEA e ferramentas especializadas; não pretende substituir um SIEM/SOAR inteiro.
- Um LLM/advisor nunca é autoridade de execução ou fonte de identidade, escopo e autorização.
- Policy local obrigatória; OPA como veto adicional. Para live lab, preservar OPA obrigatório, aprovação vinculada e fail-closed.
- Separar aprovação humana de autorização de execução e de efetiva verificação. Não repetir automaticamente efeito incerto.
- Evoluir por fatias verticais testáveis; simulação é etapa, não finalidade. Leitura real autorizada, shadow mode e contenção sandbox real são metas verificáveis.
- Nenhuma automação de saldo, Pix, SPI/SPB, bloqueio financeiro, credenciais reais ou ativos protegidos. Mudanças em ativos críticos permanecem manuais e fora do executor.
- Nenhuma promoção a produção, licença pública, criação de infraestrutura faturável ou novos atuadores sem autorização e revisão explícita.

## 3. Versões propostas e critérios de saída

| Versão | Objetivo | Issues | Gate de saída |
|---|---|---|---|
| v0.2.1 Kernel Hardening | HTTP, binding, integridade, testes, supply chain e decisão de licença | [ADF-001 #4](https://github.com/DevComputaria/devriskops-adf/issues/4), [ADF-002 #5](https://github.com/DevComputaria/devriskops-adf/issues/5), [ADF-003 #6](https://github.com/DevComputaria/devriskops-adf/issues/6), [ADF-004 #7](https://github.com/DevComputaria/devriskops-adf/issues/7), [ADF-005 #8](https://github.com/DevComputaria/devriskops-adf/issues/8), [ADF-006 #9](https://github.com/DevComputaria/devriskops-adf/issues/9) | Contratos e invariantes testados; checkpoint verificado; SBOM gerada; decisão de licença registrada sem publicação automática; CI integral verde |
| v0.3.0 Trusted Runtime | OIDC, tenant, Postgres, outbox/leases, audit externo e correlação OTEL | [ADF-007 #10](https://github.com/DevComputaria/devriskops-adf/issues/10), [ADF-008 #11](https://github.com/DevComputaria/devriskops-adf/issues/11), [ADF-009 #12](https://github.com/DevComputaria/devriskops-adf/issues/12), [ADF-019 #23](https://github.com/DevComputaria/devriskops-adf/issues/23) | Testes cross-tenant, recuperação e concorrência, readback após falha, verificação independente, contrato de telemetria e correlação auditável; sem ampliar capacidade live |
| v0.4.0 Detection & Knowledge Engineering | Coleta real, Sigma/EQL, grafo, MITRE e corpus | [ADF-010 #13](https://github.com/DevComputaria/devriskops-adf/issues/13), [ADF-011 #14](https://github.com/DevComputaria/devriskops-adf/issues/14), [ADF-012 #15](https://github.com/DevComputaria/devriskops-adf/issues/15) | Um pipeline read-only de staging comprovado, quatro regras piloto com controles positivos/negativos, grafo com origem temporal e tenant; iniciar shadow/corpus |
| v0.5.0 Agentic Orchestration | Planner persistente, scheduler bounded, workers isolados, MCP, playbooks e replay adversarial | [ADF-013 #16](https://github.com/DevComputaria/devriskops-adf/issues/16), [ADF-020 #24](https://github.com/DevComputaria/devriskops-adf/issues/24), [ADF-021 #25](https://github.com/DevComputaria/devriskops-adf/issues/25), [ADF-014 #17](https://github.com/DevComputaria/devriskops-adf/issues/17), [ADF-022 #26](https://github.com/DevComputaria/devriskops-adf/issues/26) | Três playbooks piloto retomáveis, objetivos versionados e plano persistido, concorrência/deadline/budget testados, MCP least privilege e replay adversarial offline; gate Fase 3 original ([EPIC #27](https://github.com/DevComputaria/devriskops-adf/issues/27)); autoridade de ação não muda |
| v0.6.0 Active Defense & Deception | Resposta granular e Engage em ambiente controlado | [ADF-015 #18](https://github.com/DevComputaria/devriskops-adf/issues/18), [ADF-016 #19](https://github.com/DevComputaria/devriskops-adf/issues/19) | Uma ação reversível efetiva e readback/rollback independentes; deception sintética, isolada, com parada e limpeza testadas; revisão de proprietário de sandbox |
| v0.7.0 Continuous Defense Engineering | Avaliação supervisionada, shadow, homologação cloud | [ADF-017 #20](https://github.com/DevComputaria/devriskops-adf/issues/20), [ADF-018 #21](https://github.com/DevComputaria/devriskops-adf/issues/21) | Métricas e thresholds aprovados por domínio, avaliação repetível, evidências de DR e operação; decisão separada sobre promoção. Não equivale a produção |

### Continuidade da Fase 3 original

O [roadmap anterior](https://github.com/DevComputaria/devriskops-adf/blob/b5decbede13fb841d7e2327fe2701a85dd6b5d04/docs/ROADMAP.md) chamava v0.3 de Agent Orchestration. Todos os cinco objetivos foram preservados no [plano da Fase 3](PHASE-3-AGENT-ORCHESTRATION.md), acompanhado pelo [EPIC #27](https://github.com/DevComputaria/devriskops-adf/issues/27). Trata-se de uma frente transversal que começa em v0.3.0, passa pelo conhecimento e termina na v0.5.0; não renumera nem considera entregues as capacidades. A v0.6.0 depende do encerramento do gate da Fase 3. Nenhum trabalho é iniciado por esta alteração documental.

## 4. Níveis de maturidade operacional

O nível é concedido por capacidade + ambiente, nunca por versão global. Avanço exige revisão de segurança e aceite explícito do dono do ambiente.

| Nível | Capacidade | Condições de promoção |
|---|---|---|
| L0 | Simulado, fixtures | Baseline; testes determinísticos e fail-closed |
| L1 | Ação real em lab descartável | Baseline apenas para kind/Kubernetes Scale opt-in; UID/RBAC restritos, OPA, revisão, readback e rollback; repetir teste no ambiente alvo |
| L2 | Shadow em ambiente autorizado: coleta/decisão read-only, sem alterações | v0.3 + piloto v0.4, identidade, tenant, provenance, minimização, aceite do dono e source freshness |
| L3 | Resposta supervisionada em sandbox/staging dedicado | L2, broker validado, preflight, aprovação individual, ação reversível, readback, kill switch, restore e rollback testados |
| L4 | Automação restrita de baixo risco em escopo autorizado | L3, nova avaliação de risco por capacidade, janela/limites, runbooks, SLO, métricas e mudança formal aprovada; não incluído por padrão |
| L5 | Produção | Fora do escopo das versões propostas; decisão formal independente com avaliação operacional, proteção de dados, compliance e segurança; nunca autonomia irrestrita |

Nenhum ambiente cloud está homologado nesta baseline. A aprovação do roadmap não aprova, por si, L2–L5.

## 5. Governança e gestão

- [Backlog de trabalho](BACKLOG.md): índice dos 22 tickets de implementação e epic de acompanhamento com dependências.
- [Plano de trabalho](WORK-PLAN.md): ordem de execução, trilhas, Definition of Ready/Done, testes, infraestrutura, indicadores e riscos.
- [Task inicial para Codex](tasks/ADF-001-CODEX.md): contrato HTTP com instruções e critérios de aceite.
- O GitHub Issues é a fonte de status; estes documentos registram a ordem e os critérios. Atualizar roadmap e evidências no PR que efetivamente entrega cada gate. Versões e datas precisam de revisão pelo mantenedor; não criar release só porque a documentação foi aceita.
- Licença segue indefinida até decisão do mantenedor ([ADF-005 #8](https://github.com/DevComputaria/devriskops-adf/issues/8)). Referências externas precisam de curadoria e atribuição conforme seus termos.
