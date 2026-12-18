# Estratégia de coleta e qualidade de evidências
## Fontes prioritárias para o ambiente DevRiskOps
A primeira fase é leitura e normalização; os contratos são canônicos e exigem adaptador/consulta homologados. Não há novo coletor live neste PR. Evitar juntar dados irrestritos no contexto do agente.
| Plataforma | Informações de interesse | Normalização e cuidado |
|---|---|---|
| Wazuh | Alertas, IDs de regra, agente, severidade, estado da coleta | alertas indexados ou fonte aprovada; sumarizar e referenciar evidência protegida |
| AWS WAF/ALB | action, terminatingRuleId, webaclId, timestamp | distinguir COUNT/observação de ação efetiva; reduzir dados de origem |
| Google Cloud Armor | jsonPayload.enforcedSecurityPolicy, jsonPayload.previewSecurityPolicy, statusDetails, httpRequest | preview não significa bloqueio; habilitar e validar amostragem do logging |
| AWS CloudTrail | userIdentity, eventName, eventSource, eventTime, resources quando presente | classificar management/data event; pseudonimizar identidade, não copiar parâmetros |
| GCP Audit Logs | protoPayload.methodName, authenticationInfo, resourceName, status | validar disponibilidade de Data Access, escopo do projeto e retenção |
| Kubernetes audit EKS/GKE | auditID, user, verb, objectRef, responseStatus | nível Metadata por padrão nos recursos sensíveis; não copiar bodies de Secrets |
| .NET/IIS + OTEL/Elastic | route template, traceId, spanId, serviço, status, erro, autorização | excluir headers, tokens, query string e payload; manter correlação opaca |
| TEA/Dependency-Track/SBOM | inventário, criticidade, exposição, digest, dependência e advisory | cruzar versão efetivamente implantada; ausência de dado não é ausência de risco |
| SQL Server/fluxos Pix | auditoria por operação, estado, idempotência, reconciliação e correlação | não coletar queries com dados, saldos, CPF, chaves Pix ou payload financeiro |
| IdP/JWK/CBOM | sessão, uso de conta, rotação, fingerprint e validação | nunca copiar credencial, JWT bruto ou chave privada |
| LLM/Agent gateway | tool ID, decisão OPA, orçamento, categoria de saída, trace | sem prompt bruto, resposta, RAG, conteúdo de ferramenta ou segredos |
| Engage deception | ID de decoy, engagement, janela, sensor e estado de isolamento | somente referências de artefatos sintéticos próprios e ambiente segregado |
## Proposta de pipeline de coleta
1. Ingestão por fonte autorizada e identidade de leitura; separar logs originais em repositório de evidência com retenção e ACL.
2. Normalizar no schema de segurança; converter timestamps UTC e validar relógio. Resolver o ativo em TEA e corroborar identidade/correlação.
3. Produzir evidência mínima e pseudonimizada com ID imutável, digest SHA-256 do artefato original protegido (procedimento canônico assinado a definir), source class, case/asset, timestamp, verificação de origem e status.
4. Agregar uma evidência por requisito, sem reutilizar o digest de um mesmo artefato para fingir independência. Fontes WAF e backend podem compartilhar mesma trilha; validar independência real do processo de coleta, não apenas dois rótulos.
5. Encaminhar apenas metadata do caso ao policy review, sem comandos. Registre coleta indisponível, amostragem, atraso ou conflito como lacuna.
6. Guardar decisão, versão de política e catálogo, evidências identificadas, revisor e justificativa. O catálogo não substitui cadeia de custódia nem garante proveniência por si só.
## Integração específica AWS–GCP
Cloud Armor/ALB → Cloud Logging → Log Router sink/Pub/Sub → consumidor autorizado com filtros mínimos → normalização em Elastic ou ADF futuro. Wazuh (AWS) → alertas agregados → normalização. Correlacionar regra em preview e decisão efetiva da borda com logs da API; não bloquear IP só por match de preview nem pela correspondência em CTI. Tráfego atrás de proxy/NAT exige origem e atribuição devidamente verificadas; não afetar parceiros, infra compartilhada ou SPI. O pipeline de resposta ativa permanece separado da coleta e precisa de novo PR de integração/revisão.
## Garantias ainda necessárias
- Identidade individual dos revisores, inventário imutável e escopo por organização.
- Adaptadores autenticados e evidências assinadas, controle de replay, trilha e proveniência.
- Avaliação de dado sensível, retenção e minimização homologadas, não presumir conformidade regulatória.
- Regras de detecção efetivas e medidas de precisão, falsos positivos e latência.
- Políticas runtime adicionais para aprovação vinculada, TTL, rollback e verificação por executor.
