# Catálogo de playbooks ADF — Knowledge Pack 1.0.0

> Catálogo revisável, não um orquestrador live. As técnicas são hipóteses de investigação, não cobertura de detecção comprovada.

| ID | Família | Cenário | Prioridade | ATT&CK | Engage |
|---|---|---|---|---|---|
| ADF-PB-001 | identity | Tentativas excessivas de autenticação | high | T1110 | — |
| ADF-PB-002 | identity | Uso anômalo de conta válida | high | T1078 | — |
| ADF-PB-003 | identity | Mudança de privilégio não conciliada | critical | T1098 | — |
| ADF-PB-004 | identity | Criação inesperada de identidades | high | T1136 | — |
| ADF-PB-005 | identity | Anomalia OAuth ou JWT | high | — | — |
| ADF-PB-006 | api-edge | Explosão de consumo de API | high | — | — |
| ADF-PB-007 | api-edge | Suspeita de acesso indevido a objetos | high | — | — |
| ADF-PB-008 | api-edge | Suspeita de exploração de API IIS/.NET | critical | T1190 | — |
| ADF-PB-009 | api-edge | Alerta WAF prévio versus decisão real | medium | — | — |
| ADF-PB-010 | api-edge | Automação de fluxo de negócio sensível | high | — | — |
| ADF-PB-011 | api-edge | Degradação de disponibilidade por tráfego | high | T1498 | — |
| ADF-PB-012 | endpoint | Suspeita de ransomware | critical | T1486 | — |
| ADF-PB-013 | endpoint | Execução de processo inesperado | high | — | — |
| ADF-PB-014 | data | Transferência externa de dados inesperada | critical | T1567 | — |
| ADF-PB-015 | observability | Lacuna ou perda de telemetria | high | — | — |
| ADF-PB-016 | kubernetes | Deployment não previsto | high | T1610 | — |
| ADF-PB-017 | kubernetes | Suspeita de quebra de isolamento de container | critical | T1611 | — |
| ADF-PB-018 | cloud | Enumeração de serviços cloud fora do padrão | medium | T1526 | — |
| ADF-PB-019 | cloud | Exposição pública não autorizada de recurso | critical | — | — |
| ADF-PB-020 | supply-chain | Artefato divergente do build aprovado | critical | T1195 | — |
| ADF-PB-021 | supply-chain | Vulnerabilidade em componente alcançável | high | — | — |
| ADF-PB-022 | supply-chain | Exposição suspeita de segredo | critical | — | — |
| ADF-PB-023 | crypto | Certificado TLS/mTLS anômalo ou próximo do vencimento | high | — | — |
| ADF-PB-024 | agentic | Prompt injection em agente | high | — | — |
| ADF-PB-025 | agentic | Excesso de autonomia ou tool call indevida | critical | — | — |
| ADF-PB-026 | agentic | Exposição de informação sensível por LLM | critical | — | — |
| ADF-PB-027 | agentic | Mudança inesperada de modelo ou ferramenta | high | — | — |
| ADF-PB-028 | engage | Uso de honeytoken ou credencial sintética | high | — | prepare-gating, prepare-persona, expose-lure, understand-review |
| ADF-PB-029 | engage | Interação em API decoy | high | — | prepare-objective, prepare-gating, expose-api, understand-review |
| ADF-PB-030 | engage | Desvio de isolamento do ambiente de deception | critical | — | prepare-gating, expose-system, affect-isolation, understand-review |
| ADF-PB-031 | engage | Revisão pós-engagement | medium | — | prepare-objective, understand-review |
| ADF-PB-032 | financial | Duplicidade de operação Pix ou transação | critical | — | — |
| ADF-PB-033 | financial | Alteração não conciliada em regra de bloqueio de riscos | critical | — | — |
| ADF-PB-034 | financial | Inconsistência de estado de liquidação | critical | — | — |

## Uso
Cada entrada possui evidência obrigatória, origem, janela, investigação, falsos positivos, ação candidata, verificação, rollback, stop conditions e fontes.

Fonte canônica: [catalog.json](catalog.json). Veja [documentação](../docs/KNOWLEDGE-PACKS.md).
