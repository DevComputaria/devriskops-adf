# GCP Cloud Run — laboratório e plano de evolução
## Decisão
Não é equivalente ao GKE para o actuator Kubernetes. A versão atual pode servir como laboratório HTTP descartável, somente modo disabled. O filesystem gravável por instância é efêmero; até max-instances=1 e concurrency=1 não garantem continuidade ou single-writer persistente durante rollout/restart. Não usar GCS FUSE como substituto de journal transacional.
## Sandbox
Projeto, Artifact Registry, Cloud Run, Secret Manager com service account mínimo, IAM invoker restrito, Cloud Logging, Monitoramento, budget. Pré-criar dois secrets distintos; conceder secretAccessor somente nesses secrets. Build/tag/push igual GKE. O container fixa 8080; defina port 8080.
```bash
gcloud run deploy adf-lab --region REGION --image IMAGE_AT_DIGEST \
  --service-account ADF_LAB_SA --no-allow-unauthenticated --ingress internal \
  --port 8080 --cpu 1 --memory 512Mi --max-instances 1 --concurrency 1 \
  --set-env-vars ADF_LAB_MODE=true,ADF_ACTION_MODE=disabled,ADF_JOURNAL=/tmp/adf/cases.jsonl \
  --set-secrets ADF_ANALYST_TOKEN=adf-analyst:1,ADF_REVIEWER_TOKEN=adf-reviewer:1
```
Executar requisições de uma origem interna permitida com credencial IAM invoker (Authorization: Bearer identity token) e X-ADF-Token. Não abrir acesso público para facilitar teste. Este comando não fornece OPA; baseline local apenas, até configurar sidecar/serviço privado OPA e verificar disponibilidade. Não pressupor sucesso do demo localhost nesse endpoint remoto.
## Fase seguinte, produção futura
- Cloud SQL PostgreSQL HA + transações, versionamento, locks/concurrency e audit append-only. Migrar Journal por interface; implementar outbox + idempotency key.
- Pub/Sub para eventos e fila de tarefas; Cloud Run service para API privada e workers/jobs para reconciliação; considerar Cloud Tasks para deadlines confiáveis. TTL nunca depender de timer dentro de instância que pode escalar a zero.
- Identidade individual OIDC, IAM, Secret Manager, VPC e egress mínimo. Integração com Wazuh/Elastic/TEA aprovada.
- OPA serviço/sidecar isolado; reconciliador persistente e policy enforcement. Eventual actuator cloud específico com ação reversível, escopo, autorização e teste separado; não implementado nesta versão.
- SLO, backup PITR, replay, restore, teste concorrência, caos e segurança.
FinOps: compute/memória por execução, min instances se houver, Cloud SQL fixo, Pub/Sub, logs, VPC e egress. Não há orçamento calculado sem volume/região.
Referências: https://docs.cloud.google.com/run/docs/container-contract e https://docs.cloud.google.com/run/docs/configuring/services/secrets
