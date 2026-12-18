# ADF-001 — Task de implementação para Codex

**Issue:** [ADF-001 #4](https://github.com/DevComputaria/devriskops-adf/issues/4) · **Versão-alvo:** v0.2.1 · **Prioridade:** P0. Este documento é uma tarefa pronta para execução pelo coding agent após aceite do mantenedor; não indica que o Codex foi acionado ou código implementado.

## Contexto

Ler AGENTS.md, README.md, SECURITY.md, docs/ROADMAP.md, docs/USAGE.md, docs/TESTING.md, src/Adf.Api/Program.cs, src/Adf.Core/DefenseEngine.cs, src/Adf.Core/Models.cs e fixtures/demo.py / live_lab.py / ci_live_lab.py. Verificar a main atual antes de trabalhar. A API v0.2.0 usa status/stage/decision no corpo e retorna 200 para algumas negações de policy. A negação deve continuar registrada; a semântica HTTP precisa distinguir identidade, autorização, conflito e entrada inválida.

## Objetivo

Implementar um contrato de erros previsível, com decisão auditável e correlação, mantendo compatibilidade dos fluxos positivos. É uma mudança de apresentação/API, não autorização nova nem alteração de OPA, live capability ou modelo de identidade.

## Escopo técnico

1. Inventariar endpoints e status atuais, inclusive live-lab opt-in, exceções e GET de caso. Definir tabela de transições e envelope de erro; escolher compatibilidade com snapshot e reasonCode, caseId quando existente e correlationId gerado/validado pelo servidor. Não inventar caso para erro de autenticação. Nunca devolver tokens, exception stack, dados de evidência sensíveis ou configuração.
2. Propor status previsíveis:
   - 400: JSON/contrato de entrada inválido; 422 apenas para validação de domínio se documentada e diferenciada.
   - 401: credencial ausente/inválida; 403: papel sem permissão ou política negou.
   - 404: caso inexistente; não alterar estratégia de identificação de recursos fora deste PR.
   - 409: transição inválida, aprovação expirada/conflitante, binding incompatível ou efeito incerto (classificar conforme resultado existente; não transformar deny em sucesso).
   - 503 quando uma dependência de infraestrutura indisponível impedir a operação e houver motivo distinguível; não transformar OPA fail-closed em allow ou apagar decisão. Documentar o código aplicado se indisponibilidade já for uma negação indistinguível.
   - 2xx somente para resultados aceitos pelo contrato; consulta GET de case negado continua 200 se leitura autorizada.
3. Alterar handlers/middleware estritamente necessários em Program.cs, preservando state machine e append durável. Não reclassificar todo caso com stage denied em consultas ou etapas não correspondentes. Caso em dúvida, testá-lo e registrar rationale.
4. Atualizar README/API, USAGE e clientes/fixtures afetados, declarando a quebra de semântica de status. Documentar estrutura do payload e tabela status/código.
5. Escrever testes de integração que exerçam a API HTTP real, mantendo regressão dos testes existentes de core, OPA, catálogo e kind live-lab.

## Cenários mínimos

| Caso | Resultado esperado |
|---|---|
| Sem token / inválido | 401; sem vazamento |
| Analyst executa ou aprova | 403 |
| Reviewer propõe | 403 |
| Alvo não permitido / policy nega | 403 e decisão persistida quando aplicável |
| Binding inválido, aprovação expirada ou transição repetida incompatível | 409 ou 403 conforme distinção documentada política/conflito; nunca 2xx aceito |
| JSON inválido / campo inválido | 400 ou 422 documentado |
| Case inexistente | 404 |
| OPA indisponível ou malformed | Falha fechada; resultado de negação/serviço indisponível conforme contrato, nenhum efeito |
| GET autorizado de case anteriormente negado | 200, snapshot coerente |
| Fluxo positivo simulado e live-lab existente | Sem regressão, efeito real apenas sandbox opt-in |
| Logs e resposta | reasonCode/correlação quando aplicável, sem secret |

## Validação

Executar testes da API HTTP e regressões conforme TESTING.md. Os workflows ADF CI e Knowledge and Policy CI devem passar no branch/PR. Se .NET/Docker/OPA não estiverem disponíveis localmente, informar e usar CI; não afirmar teste local executado. Anexar resultados, verificar status e payload, conferir journal após negação e execução. Sem deploy cloud.

## Restrições

Não alterar a licença, introduzir OIDC/PG, editar approval binding, habilitar ferramenta/ação nova, alterar permissões do Kubernetes ou declarar produção. Esses pontos pertencem a tarefas separadas. Não usar dados reais nem chamar APIs de mutação externas.

## Entrega

Branch `feature/adf-001-http-contract`; PR pequeno com `Closes #4` só quando todos os critérios cumpridos. Incluir tabela anterior/nova, testes, compatibilidade, riscos e limitações. Solicitar revisão; não fazer merge direto na main. Ao concluir, iniciar ADF-002 somente após revisar a baseline atual.
