# Implementation Plan: Code Quality Hardening

## Context
`Directory.Build.props` has `AnalysisLevel=latest-recommended` and `Nullable=enable`, but `TreatWarningsAsErrors=false` and no Central Package Management. SonarAnalyzer is the only analyzer. This track tightens the build to fail fast on warnings and adds a full analyzer stack.

## Phase 1: Central Package Management
- [x] Task: Create `Directory.Packages.props` at repo root; hoist every `<PackageReference Include="X" Version="Y" />` into a single `<PackageVersion>` entry. Remove `Version=` from csproj files.
- [x] Task: Add `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>` to `Directory.Build.props`.
- [x] Task: Verify restore still succeeds across all projects.
- [x] Task: Run /conductor:review, automatically apply fixes, and progress to the next phase.

## Phase 2: Warnings-as-Errors
- [x] Task: Flip `TreatWarningsAsErrors=true` in `Directory.Build.props`.
- [x] Task: Triage resulting errors in batches (by rule ID). Fix or justify with targeted `<NoWarn>` per project.
- [x] Task: Add `<EnforceExtendedAnalyzerRules>true</EnforceExtendedAnalyzerRules>`.
- [x] Task: Run /conductor:review, automatically apply fixes, and progress to the next phase.

## Phase 3: Analyzer Stack
- [x] Task: Reference `Meziantou.Analyzer`, `Roslynator.Analyzers`, `Microsoft.VisualStudio.Threading.Analyzers`, `AsyncFixer`, `IDisposableAnalyzers`.
- [x] Task: Reference `Microsoft.CodeAnalysis.BannedApiAnalyzers` + `banned-api.txt` banning `DateTime.Now`, `Thread.Sleep`, `Task.Wait`, `Task.Result`, `Assembly.LoadFrom`.
- [x] Task: Expand `.editorconfig` with `dotnet_diagnostic.*` severity rules; naming conventions per project style.
- [x] Task: Run /conductor:review, automatically apply fixes, and progress to the next phase.

## Phase 4: Deterministic Builds + SourceLink
- [x] Task: Add `Microsoft.SourceLink.GitHub`; enable `<PublishRepositoryUrl>true</PublishRepositoryUrl>`, `<EmbedUntrackedSources>true</EmbedUntrackedSources>`, `<DebugType>embedded</DebugType>`, `<Deterministic>true</Deterministic>`.
- [x] Task: Set `<ContinuousIntegrationBuild Condition="'$(GITHUB_ACTIONS)'=='true'">true</ContinuousIntegrationBuild>`.
- [x] Task: Run /conductor:review, automatically apply fixes, and progress to the next phase.

## Phase 5: Lock Files
- [x] Task: Set `<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>`; commit `packages.lock.json` for every project.
- [x] Task: CI uses `dotnet restore --locked-mode` to prevent drift.
- [x] Task: Set `<NuGetAudit>true</NuGetAudit>` + `<NuGetAuditMode>all</NuGetAuditMode>` (.NET 8+ vulnerability scan at restore).
- [x] Task: Run /conductor:review, automatically apply fixes, and progress to the next phase.

## Phase 6: Architecture Tests
- [x] Task: Add `TestSuite/ArchitectureTests` project using `NetArchTest.Rules`.
- [x] Task: Enforce: Executors do not depend on each other; Commands do not reference `HttpClient` directly (must go through a service abstraction); all `*Executor` classes implement `ICommandExecutor<T>`.
- [x] Task: Run /conductor:review, automatically apply fixes, and progress to the next phase.

## Phase 7: Mainline Merge
- [x] Task: Merge the hardening commit directly into `master`.

## Current lockfile reconciliation — 3 December 2026

- [~] Reopen the affected Phase 5 acceptance for [issue #16](https://github.com/edithatogo/pacx/issues/16) / [PR #15](https://github.com/edithatogo/pacx/pull/15). The pre-existing checked-in CLI/Core lock entries resolve Xml/Pkcs 10.0.6, while the central declaration before #15 was 10.0.10. The [candidate hosted run](https://github.com/edithatogo/pacx/actions/runs/47110314785) actually restored 10.0.13 on both SDKs, but did not prove committed lock equality.
- [ ] Generate lockfiles from genuine restore for the applicable project/framework graph. Review exact transitive changes and integrity hashes, retain explicit TestSuite lock exception as a separate existing policy, and exercise locked restore where required. No fabricated lock hashes, blanket exemptions or declaration-only acceptance.
- [ ] Retain full receiving checks, coverage and independent review. The two filtered tests per leg are bounded candidate evidence, not full-suite or coverage qualification.

### Lock regeneration in progress

- [~] Issue #16: regenerate the actual existing tracked project locks on the exact .NET 11 candidate SDK, preserving the explicitly unlocked test project. Require actual successful restores and byte-identical locked replay, exact source/tree/lock identities, and reviewed generated dependency bytes before committing. Public source lock receipts only; do not publish package/native artifacts or invent hashes. Full solution and receiving checks remain separate.

Candidate evidence: [run 47113212061](https://github.com/edithatogo/pacx/actions/runs/47113212061), source `6c928c8d8c806320e1d264aec489aae85188bd3c`, tree `1227f26b92389114dadfad33f045e764777d8431`. Exact SDK restored all 11 tracked lock owners and performed locked replay without changing generated bytes. Reviewed 1,769 framework entries and 167 distinct package versions, no conflicting same-version content hashes, and Xml/Pkcs 10.0.13 for both framework graphs. Reconciled generated locks to existing declarations, including historical stale dependency entries rather than synthesizing hashes. Retain actual generated lock bytes (626,245 bytes) with the verified Git blob identities and hosted SHA-256 receipts. Parent cancellation repair changes no dependency declarations. Require fresh locked replay with no lock changes on the reconciled head, full applicable CI and review before receiving. Keep the explicit TestSuite lock exception and existing audit settings. No native calls or pin promotion.

### Committed lock replay checkpoint

- [x] Bounded lock regeneration and replay: [#19](https://github.com/edithatogo/pacx/pull/19), `a91f134731e46e622272fb8c1c65b15190755a17`, [run 47114744933](https://github.com/edithatogo/pacx/actions/runs/47114744933). The earlier genuine generation produced 11 tracked locks; all 11 Git blob identities match the committed tree and fresh replay. Regenerated graph: 626,245 bytes, 1,769 framework entries, 167 distinct package versions, no conflicting same-version hashes and both Xml/Pkcs at 10.0.13. Audit had no NU19 warnings in the two observed lock jobs. Keep source declarations, all original failure receipts, existing unlocked-test exception and applicable full-suite/receiving checks. This does not close repository-wide lock policy or publish a package.
- [x] [#20](https://github.com/edithatogo/pacx/pull/20) repaired the missing API compatibility tool/baseline with the existing MSBuild task and passed both actual framework comparisons against independent base `a91f134731e46e622272fb8c1c65b15190755a17`. See the CI/CD modernization plan for positive and CP0002 negative receipts.
