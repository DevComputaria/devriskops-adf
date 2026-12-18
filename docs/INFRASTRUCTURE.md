# Infraestrutura e estratégia de deploy — fase 2
## Topologia
Ingestão normalizada → ADF API (.NET 10, workers determinísticos, contexto/advisor) → policy local + OPA → aprovação reviewer → actuator dedicado (opcional) → Kubernetes Scale → verificação/rollback. Journal persistente single-writer; traces/métricas OTLP opcionais.
| Componente | Lab mínimo / função |
|---|---|
| ADF | 1 réplica, 100m CPU / 128 MiB request, 500m / 512 MiB limit |
| OPA | sidecar 50m / 64 MiB request, 250m / 256 MiB limit |
| Journal | PVC RWO 10 GiB; backup/snapshot criptografado e restore |
| Alvo live | Deployment descartável, 1 pod BusyBox |
| Kubernetes | cluster EKS/GKE/kind autorizado, DNS, CSI, CNI com NetworkPolicy |
| Registry | ECR ou Artifact Registry; image digest verificado, SBOM e scan |
| Segredos | Secret Kubernetes no lab; External Secrets/Secrets Manager/Secret Manager futuro |
| Observabilidade | collector separado (local já fornecido); métricas/traces/alertas; auditoria K8s |
Requests e limites são estimativas iniciais de laboratório, não sizing de produção. Não habilitar HPA no ADF ou no alvo live. Não usar ingress público. Recreate + PVC com um único writer. Egress de base: DNS apenas; OPA no mesmo pod. No live, adicionar regra específica para destino/porta do API server segundo CNI; em kind padrão NetworkPolicy pode não ser aplicada, não significa enforcement testado.
## Deploy baseline, sem mutação
Escolha overlay eks ou gke. Configure imagem com registry real por Kustomize no overlay (kustomize edit set image adf-api=REGISTRY/IMAGE@sha256:DIGEST) ou render e revisar substituição. Não aplicar placeholder. Crie namespace e secret (tokens distintos já exportados, evite histórico e terminal compartilhado):
```bash
kubectl config current-context  # confirme o cluster de laboratório
kubectl apply -f deploy/k8s/base/namespace.yaml
kubectl -n adf-lab create secret generic adf-api-tokens --from-literal=ADF_ANALYST_TOKEN="$ADF_ANALYST_TOKEN" --from-literal=ADF_REVIEWER_TOKEN="$ADF_REVIEWER_TOKEN"
kubectl kustomize deploy/k8s/overlays/eks > /tmp/adf-rendered.yaml # ou gke
# Revisar imagem, StorageClass, políticas, RBAC e cluster antes do apply.
kubectl apply --dry-run=server -f /tmp/adf-rendered.yaml
kubectl apply -f /tmp/adf-rendered.yaml
kubectl -n adf-lab rollout status deploy/adf
kubectl -n adf-lab port-forward svc/adf 8080:8080
```
O secret deve ser criado por procedimento seguro; argumentos podem ficar visíveis a processos locais. Não versionar arquivo renderizado com segredo. O baseline não tem credencial da API Kubernetes.
## Ação real em EKS/GKE/kind isolado
Inicie num namespace novo com storage class padrão funcional, ou faça um overlay derivado de live-lab fixando a StorageClass da nuvem antes do primeiro PVC. Não altere StorageClass de PVC existente. Adicione egress somente ao API server e DNS após validar tradução ServiceIP/endpoint no CNI, porta 443/6443 conforme cluster. Não autorize egress irrestrito. Exemplo de política deve ser criado pelo administrador conforme IP real; sem ela a execução falha fechada em CNI que aplica NetworkPolicy.
```bash
kubectl apply -f deploy/k8s/base/namespace.yaml
kubectl apply -f deploy/k8s/overlays/live-lab/target.yaml
kubectl -n adf-lab rollout status deploy/adf-quarantine-target
UID_TARGET=$(kubectl -n adf-lab get deploy adf-quarantine-target -o jsonpath='{.metadata.uid}')
kubectl -n adf-lab create secret generic adf-live-target --from-literal=uid="$UID_TARGET"
# Configure imagem real, tokens e egress restrito como acima.
kubectl kustomize deploy/k8s/overlays/live-lab > /tmp/adf-live.yaml
kubectl apply --dry-run=server -f /tmp/adf-live.yaml
kubectl apply -f /tmp/adf-live.yaml
kubectl auth can-i update deployments/adf-quarantine-target --subresource=scale -n adf-lab --as=system:serviceaccount:adf-lab:adf
kubectl auth can-i update deployments/adf --subresource=scale -n adf-lab --as=system:serviceaccount:adf-lab:adf
kubectl -n adf-lab rollout status deploy/adf
kubectl -n adf-lab port-forward svc/adf 8080:8080
```
Em outro terminal (tokens exportados), confirme manualmente:
```bash
ADF_CONFIRM_LIVE_LAB=adf-lab/adf-quarantine-target python3 fixtures/live_lab.py
kubectl -n adf-lab get deploy adf-quarantine-target
# observe 0 replicas e verifique retorno após TTL (120s).
kubectl -n adf-lab get deploy adf-quarantine-target -w
```
RBAC deve permitir apenas get/update de deployments/scale do nome especificado. UID impede reutilização após recriação. OPA também valida escopo. A API não tem permissão para Secrets, pods, outros deployments ou namespaces. Evite reaplicar target.yaml durante contenção, pois reconciliaria replicas; suspenda GitOps/HPA do alvo descartável. Se retorno falhar, siga runbook USAGE; não apague PVC/caso.
## Gates de promoção
1. Build, unitários, Rego, smoke, render manifests, scan imagem.
2. Kind efêmero: validar ação e rollback, falhas e auditoria.
3. Sandbox cloud privado: CSI, Secret, NetworkPolicy/API, TLS, logs, restore; aprovação plataforma e segurança.
4. Staging shadow-mode (sem atuador), calibração de alertas e falsos positivos.
5. Ação real piloto somente de alvo aprovado e descartável.
6. Antes de produção: persistência transacional, identidade individual, fila/outbox, leases, reconciliador e operação 24x7, autenticação entre serviços, política versionada, proteção de evidências e backup/restore. Sem auto-promoção.
