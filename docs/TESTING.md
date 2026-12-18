# Testes — ADF 0.2.0
## 1. Laboratório local
Pré-requisitos: Docker Engine + Compose v2, .NET SDK 10 (somente se rodar fora do container), Python 3 e porta 8080 livre. Recomenda-se 4 vCPU, 8 GB RAM e 15 GB livres para imagens/compilação.
```bash
export ADF_ANALYST_TOKEN="$(python3 -c 'import secrets; print(secrets.token_hex(24))')"
export ADF_REVIEWER_TOKEN="$(python3 -c 'import secrets; print(secrets.token_hex(24))')"
docker compose -f compose.lab.yml up --build -d
curl -fsS http://127.0.0.1:8080/health/read
ADF_EXPECT_FIXTURE=true python3 fixtures/demo.py
docker compose -f compose.lab.yml logs --tail 100 collector
docker compose -f compose.lab.yml down
```
O demo exige que as três fontes estejam disponíveis, a criticidade TEA seja high e o assessor referencie ATDF-018. O resultado simulado deve ser verified. O journal tmpfs é descartado ao parar/remover o container.
## 2. Dev Container
Abra a raiz do repo em VS Code + Dev Containers e escolha Reopen in Container. Serviços: .NET 10/Python, fixture HTTP, OPA, Collector OTLP. Em dois terminais internos:
```bash
dotnet run --project src/Adf.Api
# segundo terminal
python3 fixtures/demo.py
dotnet run --project tests/Adf.Tests -c Release
dotnet run --project tests/Adf.Phase2.Tests -c Release
```
Tokens no devcontainer são públicos e exclusivos para a rede local de teste. Não reutilizar. Se o workspace não for gravável, ajuste o UID do usuário devcontainer via configuração do ambiente.
## 3. Matriz de aceite
| Teste | Resultado esperado | Ambiente |
|---|---|---|
| Ingestão repetida/conflitante | idempotência/rejeição | .NET |
| Correlação e lacuna de telemetria | regra ATDF-018 / sem proposta com lacuna | .NET |
| Enriquecimento + advisory | cobertura complete, categorias e ruleIds permitidos | smoke HTTP fixture |
| Ausência/má resposta do OPA | negação | .NET/Rego |
| Aprovação divergente, ator errado, TTL | negação; nenhuma mutação | .NET/Rego |
| Contenção live | PUT Scale com UID e resourceVersion | teste HTTP em memória |
| Verificação | GET independente, spec/status 0 | teste HTTP em memória |
| Reexecução e rollback | uma mutação; restaura réplicas originais | teste HTTP em memória |
| Resposta ambígua | estado uncertain; sem replay cego | teste HTTP em memória |
| Journal alterado | falha de integridade | .NET |
| Manifestos | render Kustomize EKS/GKE/live-lab | CI |
| Teste real descartável | pod termina e retorna após rollback | kind / cluster autorizado |
## 4. Comandos de validação
```bash
dotnet build src/Adf.Api -c Release
dotnet run --project tests/Adf.Tests -c Release
dotnet run --project tests/Adf.Phase2.Tests -c Release
opa test policies -v
docker compose -f compose.lab.yml config --quiet
kubectl kustomize deploy/k8s/overlays/eks
kubectl kustomize deploy/k8s/overlays/gke
kubectl kustomize deploy/k8s/overlays/live-lab
```
## 5. Teste real controlado
Use exclusivamente um cluster de laboratório sob sua autorização. Siga [infraestrutura](INFRASTRUCTURE.md) e o roteiro live; o script fixtures/live_lab.py pede aprovação explícita. Verifique também pelo kubectl (independente da API). Não use namespaces/apps existentes, HPA ou GitOps concorrente. Caso uncertain, inspecione o UID atual e os números de réplicas; o executor não repete a mutação.
## 6. Evidências
Guarde saída dos testes, commit SHA, logs do workflow, versão/digest da imagem, IDs de casos, vínculo de aprovação, decisão OPA, replicas anteriores/após/rollback e eventos de auditoria do cluster. Não arquive tokens. O teste em memória não comprova funcionamento EKS/GKE nem ação numa infraestrutura real; resultados de kind são distintos de homologação cloud.
