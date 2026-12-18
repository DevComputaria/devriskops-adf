# DevRiskOps ADF contributor instructions

Build only defensive capabilities in authorized environments. v0.1.0 is simulation-only.
Never add arbitrary model shell execution, credential harvesting, unauthorized scanning, live mutations, production secrets or unattended external actions.
Keep the reasoning provider unprivileged, inputs as data, authorization and actuator distinct, approval bound to proposal, target, scope, TTL and policy version, and all failures fail closed.
Preserve journal integrity and deterministic tests. Report unexecuted tests as unexecuted.
Do not replace the fixture provider, enable a live integration, change a public license or promote production autonomy without review.
Prefer .NET 10 BCL with explicit contracts and reproducible builds. Add tests for every policy transition. Keep documentation truthful about implemented vs planned capabilities.
