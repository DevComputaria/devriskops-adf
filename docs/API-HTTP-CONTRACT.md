# ADF-001 — Contrato HTTP e decisões auditáveis

Issue [#4](https://github.com/DevComputaria/devriskops-adf/issues/4), v0.2.1 (incremento não lançado). O contrato de transporte muda, mas o kernel, policies, aprovação, TTL, journal, identidade e capacidade live permanecem como antes.

## Respostas

- Operações bem-sucedidas retornam o CaseSnapshot original com 200 (inclusive replay idempotente); não inferir nova mutation de um 200 de replay. GET /cases/{id} de case negado continua 200 quando autorizado. POST /events idempotente de evento existente também retorna o snapshot, mesmo se a etapa atual for denied.
- Rejeições devolvem JSON redigido. Exemplo de formato (todos os IDs ilustrativos):

```json
{
  "error": "Policy denied the operation",
  "reasonCode": "POLICY_DENIED",
  "caseId": "00112233445566778899aabbccddeeff",
  "correlationId": "ffeeddccbbaa99887766554433221100",
  "stage": "denied"
}
```

`reasonCode` é o valor para automação; `error` é mensagem humana estável sem exceção bruta. `caseId` é ID de caso confirmado ou null; `stage` está presente como valor apenas para resultado de uma transição já retornada pelo engine, senão null. Nenhum snapshot completo em erro: consultar GET autenticado para decisão, versão, timestamp e evidência. O ID de requisição é gerado pelo servidor (32 caracteres hexadecimais), incluído em `X-ADF-Correlation-Id` e no erro; não confiar em cabeçalho fornecido pelo cliente. Diferente do correlationId do evento, não passa a integrar a hash chain existente.

## Classificação por operação

| HTTP | reasonCode | Semântica |
|---|---|---|
| 200 | — | Snapshot/consulta/resultado aceito; ler stage e decision; replay não é nova ação |
| 400 | INVALID_REQUEST | JSON inválido, campo desconhecido, valor inválido, modo não reconhecido ou TTL fora de 5–300 |
| 401 | AUTHENTICATION_REQUIRED | Token ausente/inválido |
| 403 | ROLE_FORBIDDEN | Papel incompatível, antes de consultar caso/engine |
| 403 | POLICY_DENIED | Approve/execute/execute-live retornou decisão de negação persistida; incluindo alvo proibido, aprovação expirada ou veto/erro do OPA |
| 404 | NOT_FOUND | Caso ou rota não existe |
| 405 | METHOD_NOT_ALLOWED | Método não mapeado (quando alcança o roteamento autenticado) |
| 409 | STATE_CONFLICT | Binding/ID incompatível, estágio encerrado, aprovação necessária, evento duplicado divergente, live desabilitado ou reconciliação bloqueada |
| 409 | TARGET_STATE_CONFLICT | Preflight live encontrou alvo já parado, UID/estado inválido |
| 409 | ACTION_UNCERTAIN | Live execute/rollback retornou prepared, rollback-prepared ou uncertain; não repetir mutação |
| 409 | VERIFICATION_PENDING | Readback live pendente ou drift; somente leitura independente pode ser repetida de forma limitada |
| 409 | VERIFICATION_FAILED | Verificação não confirmou resultado |
| 413 | PAYLOAD_TOO_LARGE | Limite de corpo quando o erro chega ao middleware |
| 415 | UNSUPPORTED_MEDIA_TYPE | Content-Type incompatível com binding JSON |
| 500 | INTERNAL_ERROR | Falha inesperada, sem detalhes internos |
| 503 | LIVE_PREFLIGHT_UNAVAILABLE | Preflight live falhou antes de mutação, decisão persisted |
| 503 | VERIFICATION_UNAVAILABLE | Readback independente falhou, resultado persistido |
| 503 | SERVICE_UNAVAILABLE | Readiness, IO/HTTP/timeout distinguível que impede operação |

Não usar 422 neste incremento: validação de contrato/domínio inválido usa 400; incompatibilidade com o estado já existente usa 409. A policy de OPA agrupa veto, indisponibilidade ou erro como uma negação indistinguível; **403 é intencional** para o agregado, sem liberar ação. A readiness pode retornar 503 quando OPA inacessível. Resultados live preflight são classificados pelas razões fixas já emitidas pelo engine; não inferir status de conteúdo de fornecedor ou de texto arbitrário.

Erros de pré-transição (autenticação, autorização de papel, parsing, ID desconhecido, binding ou estado inválido) não acrescentam uma transição de policy; não inventar decisão no journal. A decisão retornada pelo engine já foi gravada antes do mapeamento. IO/journal fault não equivale a rollback; consultar case/reconciliar manualmente após falha. Falhas antes de chegar ao middleware (TLS, rejeição de protocolo/conexão pelo servidor ou proxy), cliente desconectado e resposta já iniciada podem não conter o envelope; não prometer correlação nessas situações.

## Migração de consumidores

1. Aceitar snapshots originais nos 2xx; não tratar 403 de policy como exceção sem contexto, consumir reasonCode e recuperar o case por GET autorizado.
2. Não reexecutar automaticamente POST de mutação por 409/503, timeout, conexão perdida ou 500. Usar leitura e processo de reconciliação (principalmente ACTION_UNCERTAIN).
3. No loop de verify-live, repetir apenas readback quando reasonCode é VERIFICATION_PENDING, dentro do prazo; parar em qualquer outra falha e inspecionar o caso. O código `fixtures.demo.verify_live` para os scripts existentes implementa isso.
4. Nunca registrar tokens, payload financeiro ou evidências brutas. O cabeçalho de correlação permite identificar a requisição; associado ao case confirmado, o journal preserva decisão/histórico, sem exigir retorno da evidência inteira em erro.

## Verificação

- [Testes e comandos](TESTING.md), suíte HTTP real com stub local de OPA, journal descartável e fixture de expiração; testes de mapeamento, core e Rego; smoke e kind.
- Referência de API framework: [RouteHandlerOptions.ThrowOnBadRequest (.NET 10)](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.routing.routehandleroptions.throwonbadrequest?view=aspnetcore-10.0) permite tratar binding inválido com o mesmo contrato.
- Nenhuma alteração à licença, à configuração de RBAC, aos executores ou ao formato do journal. ADF-002/003 continuam responsáveis pelo binding ampliado e ancoragem.
