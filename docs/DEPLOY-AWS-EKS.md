# AWS EKS — plano de ação
## Componentes
Conta sandbox, VPC privada multi-AZ, EKS e managed node group Linux (início: 2 nós de 2 vCPU/8 GiB; estimativa), ECR com scan, EBS CSI add-on, StorageClass gp3 criptografada, IAM least privilege com EKS Pod Identity/IRSA para CSI, CloudWatch/auditoria EKS, Secrets Manager (integração futura), CNI com NetworkPolicy habilitada. Não criar ALB público. EKS Auto Mode exige revisar provisioner EBS distinto; overlay atual destina-se a CSI padrão.
## Sequência
1. Provisionar VPC/cluster via IaC organizacional; API privada, acesso administrativo controlado; confirmar contexto aws eks update-kubeconfig --name CLUSTER --region REGION.
2. Instalar EBS CSI via add-on e permissões do driver; comprovar PVC e snapshot/restore. Não dar IAM do CSI ao ADF.
3. Publicar imagem: `aws ecr get-login-password --region REGION | docker login --username AWS --password-stdin ACCOUNT.dkr.ecr.REGION.amazonaws.com`; build/tag/push em repo ECR pré-criado. Fixar digest no overlay; scan e SBOM antes de release.
4. Segredos, namespace, render e apply conforme INFRASTRUCTURE.md, overlay eks. Validar probes/OPA, persistência após restart, port-forward autorizado e demo.
5. Homologar egress restrito e RBAC com overlay live-lab no sandbox separado; validar Scale GET/PUT, TTL, auditoria EKS.
6. Integração Wazuh/Elastic/TEA via rede privada/PrivateLink/VPN conforme topologia; credenciais somente leitura. Coletor OTLP privado; alerta para estado uncertain, rollback atrasado, journal fault e OPA deny.
7. Backup/retention, DR e processo de incidente; produção bloqueada até gates de infraestrutura.
## FinOps
Orçar control plane EKS, nós/compute, gp3/IOPS/snapshot, NAT/VPC endpoints, ECR, CloudWatch e egress. Não estimar valor sem região, volume e retenção. Desligar laboratório quando ocioso após rollback e preservar evidências/snapshots.
Referência: https://docs.aws.amazon.com/eks/latest/userguide/ebs-csi.html
