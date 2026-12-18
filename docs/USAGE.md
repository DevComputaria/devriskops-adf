# Modo de uso
ADF_LAB_MODE=true é requerido; ADF_ACTION_MODE=disabled é o padrão e não permite mutação. A opção kubernetes-lab usa um executor real, restrito a um alvo descartável fixo, com aprovação humana e OPA obrigatório.
## API
Todos os endpoints exceto /health requerem X-ADF-Token. Analyst ingere, enriquece, investiga, pede opinião, propõe e verifica. Reviewer aprova, executa e reverte. GET /cases serve aos dois. Em produção futura, substituir tokens compartilhados por identidade individual (OIDC/RBAC e auditoria).
| Etapa | POST /cases/{id}/... | Entrada |
|---|---|---|
| Ingestão | POST /events | eventId, occurredAt, domain, kind, assetId, correlationId, count |
| Contexto | enrich | {} |
| Investigação | investigate | {} |
| Advisor | advise | {} |
| Proposta | propose | ttlSeconds, mode (simulate ou kubernetes-lab) |
| Aprovação | approve | proposalId, binding |
| Simular | execute | proposalId |
| Conter realmente | execute-live | proposalId |
| Verificar | verify ou verify-live | {} |
| Reverter | rollback ou rollback-live | {} |
Leia stage e decision, não apenas status HTTP. Propostas estão vinculadas à identidade do caso/escopo/política/TTL; vencem em 10 minutos. TTL da ação real 30–300 s.
## Fontes e modelo
ADF_CONTEXT_MODE: disabled (default), fixture, read-only. No último, ADF_ALLOW_REAL_CONNECTORS=true e origem HTTPS + segredo com escopo por fonte. Configure ADF_WAZUH_URL/SECRET (Bearer JWT curto gerenciado externamente), ADF_ELASTIC_URL/SECRET (ApiKey codificada e leitura somente do alias fixo ADF_ELASTIC_INDEX, default adf-normalized), ADF_TEA_URL/SECRET (Bearer, contrato próprio GET /v1/assets/{assetId}). Veja integrations/README.md. Elasticsearch deve mapear assetId.keyword, correlationId.keyword e occurredAt. Não há integração com o fluxo de autenticação/renovação Wazuh nem garantia de correspondência dos nomes de ativos: validar na homologação.
ADF_ADVISOR_MODE: disabled, fixture, external. External exige ADF_ALLOW_MODEL_EGRESS=true, ADF_ADVISOR_URL (origem HTTPS), ADF_ADVISOR_SECRET e ADF_ADVISOR_MODEL. Contrato /v1/chat/completions JSON; compatibilidade deve ser homologada. Somente ruleIds, cobertura e estado de telemetria saem; resposta estruturada limitada a investigate/review/insufficient_evidence. Não controla execução.
OTEL_EXPORTER_OTLP_ENDPOINT habilita traces e métricas, por padrão sem collector externo. Use OTLP interno e TLS/autenticação ao exportar fora do laboratório. Nunca envie tokens em atributos.
## Operação real
A execução live requer modo explícito, UID do Deployment, ServiceAccount limitado, OPA, caso elegível e reviewer. Leia [infraestrutura](INFRASTRUCTURE.md). O journal registra intenção antes de PUT, status e replicas anteriores. A verificação usa GET Scale independente; não certifica saúde da aplicação.
## Falhas
OPA indisponível: deny. Fontes indisponíveis: status explicitamente unknown/partial. Falha após possível PUT: uncertain, bloqueia novas ações, não repete. Rollback periódico é best effort e depende da API e do journal; não constitui garantia de disponibilidade. Restore manual exige autorização, conferência de UID e replicas anteriores e registro do incidente; após uncertain, mantenha o executor desabilitado até reconciliação e não apague evidências.
