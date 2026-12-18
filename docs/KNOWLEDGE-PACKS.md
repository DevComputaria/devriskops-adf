# DevRiskOps ADF Knowledge Pack 1.0.0 — Playbook & Policy as Code
## Objetivo
O catálogo anterior tinha um único manifesto de simulação e regras vinculadas ao runtime de laboratório. O novo pacote acrescenta 34 cenários em 12 famílias, com fontes rastreáveis, evidência obrigatória, hipóteses de investigação, falsos positivos, proposta candidata, verificação, reversão e condições de parada. É uma camada de conteúdo e decisão **de prontidão para revisão**, não um motor de detecção ou um executor live. Mantém a política de resposta e atuador Kubernetes existentes intactos. O catálogo tem versão própria, sem alterar a versão da API.
## Fontes e sua função
| Fonte | Função no ADF |
|---|---|
| MITRE ATT&CK Enterprise | Hipóteses de comportamento adversário; IDs de técnicas validados nas páginas oficiais |
| MITRE Engage | Operações de deception/adversary engagement planejadas, isoladas e autorizadas |
| MITRE D3FEND | Vocabulário de contramedidas; D3-CR é referência para revogação, não uma permissão |
| MITRE ATLAS | Riscos de IA/agentes; referências de cenário sem inventar IDs de técnicas |
| NIST SP 800-61r3 e CISA | Resposta, risco, cadeia de evidência, recuperação e revisão |
| OASIS CACAO e STIX | Referência para modelagem de playbooks e CTI; modelo ADF próprio, não uma implementação CACAO/STIX completa |
| OWASP API e LLM Top 10 | Autorização, consumo, fluxos sensíveis, prompt injection, excessive agency e minimização |
| OCSF e Sigma | Normalização e detecção como código (integração futura) |
| Wazuh, AWS, GCP, Kubernetes | Evidência e contratos para integração de plataforma |
Referências e metadados de curadoria em [sources.json](../knowledge/sources.json). Os textos são sínteses próprias, não cópias extensas. Não afirmar cobertura de ATT&CK com base em uma associação de catálogo. Respeitar os termos de MITRE e outras fontes antes de redistribuir conteúdo original.
## Organização
- [playbooks/catalog.json](../playbooks/catalog.json): 34 playbooks estruturados; [índice](../playbooks/INDEX.md).
- [knowledge/collection-contracts.json](../knowledge/collection-contracts.json): 21 contratos semânticos de fontes e minimização.
- [knowledge/attack-references.json](../knowledge/attack-references.json): 12 IDs revisados como hipóteses.
- [knowledge/engage-mappings.json](../knowledge/engage-mappings.json): oito atividades com interpretação ADF.
- [knowledge/attack-navigator.json](../knowledge/attack-navigator.json): camada Navigator v4.5, associação de playbooks, sem score de cobertura.
- policies/catalog: OPA de prontidão para revisão (não substitui adf.response).
- schemas: contrato versionado de catálogo e entrada da revisão.
- scripts/catalog.py: catálogo, validação, avaliação offline e importação local de ATT&CK.
- tests/catalog, fixtures/catalog: regressão e entradas sintéticas.
## Uso
Requisitos .NET não são necessários para o CLI de conteúdo. Python 3.12, jsonschema e OPA 1.6.0.
```bash
python3 -m pip install -r scripts/requirements-catalog.txt
python3 scripts/catalog.py validate
python3 scripts/catalog.py list --family engage
python3 scripts/catalog.py show ADF-PB-028
python3 scripts/catalog.py review fixtures/catalog/honeytoken-review.json
python3 scripts/catalog.py review fixtures/catalog/honeytoken-stale.json
python3 -m unittest discover -s tests/catalog -v
opa test policies/catalog tests/catalog/review_test.rego playbooks/catalog.json knowledge/collection-contracts.json -v
```
A entrada sintética usa relógio fixo, digests de demonstração e contexto marcado como verificado para teste; não autentica evidências reais. Para usar no SOC, implementar fonte de tempo, identidade, verificação de digest/origem, inventário de escopo e coleta autenticada por adaptador. NUNCA confiar em flags recebidas do LLM ou cliente não autenticado.
Decisão:
- review_ready=true: pacote satisfaz os requisitos estruturais de evidência e pode ser encaminhado à revisão humana; não é aprovação.
- execution_authorized=false: constante em todos os resultados. O CLI nunca chama WAF, Wazuh, K8s nem sistemas financeiros.
- manual_escalation=true: produção, ativo protegido/crítico, workflow sensível/crítico ou Engage.
- códigos: unknown playbook, case inválido, intent imprópria, trigger divergente, escopo não confirmado, contexto de ativo não validado, evidência não válida, evidência ausente, ID/chave repetida, digest duplicado, independência insuficiente, gating Engage não confirmado.
- Rego avalia frescor (janela por playbook), status verified, igualdade case/asset, source exata por requisito, digest SHA-256 sintaticamente válido e fontes com domínios independentes. Digests são identificadores de integridade; não provam autenticidade isoladamente. OPA avalia somente os metadados fornecidos; coleta e autenticidade são responsabilidades externas.
- Exit code 0: lista/validação/importação concluída ou revisão pronta; 2: revisão negada; 1: entrada inválida/erro de OPA. Falha fechada. Não executar ações a partir de qualquer código de retorno.
## Engage — identidade sintética e deception
ADF-PB-028 (honeytoken), 029 (API decoy), 030 (violação de isolamento), 031 (after-action review). Mapeiam Prepare / Plan (Gating Criteria, Persona Creation, Operational Objective), Operate / Expose (API Monitoring, System Activity Monitoring, Lures), Operate / Affect (Isolation), Understand / Analyze (After-Action Review). São associações interpretativas da matriz, não uma cópia dela. A entrada Engage exige contexto do engagement vinculado ao case e ativo, objetivo, critérios de gating, isolamento, material exclusivamente sintético, plano de parada, ausência de contatos externos, e ambiente lab. Um caso fora da fronteira deve ser registrado e escalonado conforme o procedimento humano; a policy não libera operação. Não criar identidades reais falsas, não publicar tokens reais, não interagir com terceiros e não mover/aliciar atividade para ambientes sem autorização.
## MITRE ATT&CK importação versionada
A curadoria inicial revisou IDs públicos, sem baixar o corpus STIX nem alegar versão fixada. Para atualizar com fonte oficial:
1. Selecionar release explícita em https://github.com/mitre-attack/attack-stix-data/releases, verificar licença/atribuição e baixar o arquivo Enterprise STIX 2.1 da release. Conservar fonte original separadamente, incluindo licença e copyright conforme https://attack.mitre.org/resources/terms-of-use/.
2. Confirmar tag, origem, assinatura quando disponível e SHA-256 esperado a partir de processo de confiança aprovado. O SHA sozinho detecta diferença de conteúdo, não autentica a origem.
3. Gerar candidato local, sem promoção automática:
```bash
python3 scripts/catalog.py import-attack /path/to/enterprise-attack-19.0.json --version 19.0 --sha256 "$EXPECTED_SHA256" > /tmp/attack-candidate.json
```
O importador filtra apenas técnicas referenciadas, detecta falta, revogação, depreciação, conflito e digest inválido. Não importa descrições integrais, malware ou procedimentos de execução. A versão é declarada pelo operador; conferir correspondência com release e hash. O candidato precisa de revisão e PR, preservando atribuição/termos MITRE antes de redistribuição. Não há download automático nem agendamento de feeds neste PR.
Exportar Navigator (12 técnicas, mapeamentos sem score):
```bash
python3 scripts/catalog.py navigator > /tmp/adf-navigator.json
```
Abrir no ATT&CK Navigator; confirmar versão/domínio do dataset carregado. A camada não tem versão ATT&CK upstream fixada, porque a curadoria inicial foi por referências de páginas. Não foi importada no navegador neste PR.
## Ciclo de atualização
1. Revisão periódica das referências e releases (MITRE, CISA, OWASP e plataformas).
2. Triage de novos cenários por alcance, efetividade, fonte e relevância TEA.
3. Propor patch no catálogo; definir evidências e cenários positivos/negativos.
4. Validar esquema, ligações, OPA e regressão. Revisão de segurança e dono do ativo.
5. Homologar mapeamento de campo do adaptador em staging; medir falsos positivos e cobertura real.
6. Promover capacidade de resposta apenas em PR independente após prova de escopo, autorização, rollback e teste em sandbox. A aprovação da camada de conhecimento não habilita executores.
