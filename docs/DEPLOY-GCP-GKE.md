# GCP GKE — plano de ação
## Componentes
Projeto sandbox com billing/budget, VPC/subnets, GKE privado Standard (ou Autopilot mediante homologação), Artifact Registry, Persistent Disk CSI, StorageClass pd-balanced, Workload Identity Federation para GKE, Cloud Logging/Monitoring e auditoria, Secret Manager (integração futura). Rede com Dataplane V2 ou NetworkPolicy; sem ingress público.
## Sequência
1. Habilitar APIs de GKE/Artifact Registry/Compute/Logging/Monitoring/Secret Manager conforme necessidade, provisionar cluster privado via IaC institucional; obter credenciais com gcloud container clusters get-credentials CLUSTER --region REGION --project PROJECT.
2. Confirmar driver pd.csi.storage.gke.io, PVC, criptografia padrão/CMEK conforme regra, snapshot restore. Overlay gke contém pd-balanced, WaitForFirstConsumer, Retain.
3. Criar repo Docker Artifact Registry; `gcloud auth configure-docker REGION-docker.pkg.dev`; build/tag/push imagem, fixar digest e verificar SBOM/scan.
4. Segredos, namespace, render server dry-run e apply do overlay gke conforme INFRASTRUCTURE.md. Validar readiness, journal e restart.
5. Overlay live-lab em namespace novo no cluster sandbox; ajustar egress API server e DNS conforme Dataplane, validar RBAC e UID, teste real e rollback. Sem permissões cloud amplas para o executor.
6. Private network para Wazuh/Elastic/TEA, token de leitura, OTLP interno, logs e alarmes. Workload Identity para futuros acessos específicos (não é necessária para Scale via SA Kubernetes).
7. Gate de revisão, plano de backup/recovery, shadow-mode e piloto controlado.
## FinOps
Orçar cluster, node pools ou Autopilot workloads, discos/snapshot, Artifact Registry, logs, NAT/egress e conectividade AWS-GCP. Definir budgets/retention e tags.
Referências: https://docs.cloud.google.com/kubernetes-engine/docs/how-to/persistent-volumes/gce-pd-csi-driver e https://docs.cloud.google.com/kubernetes-engine/docs/concepts/workload-identity
