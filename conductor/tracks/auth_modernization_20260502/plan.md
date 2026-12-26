# Implementation Plan: Auth Modernization

## Anti-Stub Preamble
Every task produces a working auth flow with tests. No ROPC remains as the only interactive option. Tokens survive process restarts. No task is complete without verification.

## Overview
Add device code flow for interactive auth, managed identity for cloud scenarios, persistent token cache, and unify the three separate token providers into one.

## Phase Structure
Each phase: Analyze → Implement → Verify → Auto-Review → Proceed.

## Phases

### Phase 1: Add Device Code Flow
- **Analyze:** Read `TokenProvider.cs` — current OAuth flow silently fails with `MsalUiRequiredException`. Read MSAL `AcquireTokenWithDeviceCode` API docs. Read `Program.cs` for console access.
- **Implement:** Add `DeviceCodeFlowTokenProvider` strategy. On `MsalUiRequiredException`, fall back to device code flow: print the device code URL to `IOutput`, poll for authentication. Wire into the `ITokenProvider` chain.
- **Verify:** User sees device code URL on fresh auth. Token acquired successfully. Tests with mocked MSAL.
- **Auto-Review:** `/conductor-review`.

### Phase 2: Add Managed Identity Support
- **Analyze:** Read `DefaultAzureCredential` from `Azure.Identity`. Understand IMDS endpoint flow.
- **Implement:** Add `ManagedIdentityTokenProvider` that tries `DefaultAzureCredential` before client credentials. Add `--auth-type managed-identity` to `auth create`.
- **Verify:** Token acquired via managed identity in Azure environments. Graceful fallback when not in Azure.
- **Auto-Review:** `/conductor-review`.

### Phase 3: Implement Persistent Token Cache
- **Analyze:** Read `TokenCache.cs` — `SaveAsync` is a no-op. Read MSAL's `Microsoft.Identity.Client.Extensions.Msal` for cross-platform encrypted cache.
- **Implement:** Wire MSAL's built-in `StorageCreationProperties` with DPAPI encryption (Windows), Keychain (macOS), libsecret (Linux). Implement `SaveAsync` using `ProtectedData.Protect()`. Remove the no-op.
- **Verify:** Tokens survive process restart. Cache is encrypted on disk. Tests confirm rehydration.
- **Auto-Review:** `/conductor-review`.

### Phase 4: Unify FormsTokenProvider with ITokenProvider
- **Analyze:** Read `FormsTokenProvider.cs` (raw HttpClient OAuth), `FormsTokenManager.cs` (MSAL-based), and `TokenProvider.cs` (main MSAL). Understand the duplication.
- **Implement:** Replace `FormsTokenProvider` with the main `ITokenProvider`. Add `https://forms.office.com/.default` as a supported resource. Remove the raw HttpClient flow. Remove ROPC path.
- **Verify:** Forms API works through the unified `ITokenProvider`. No raw token endpoint calls outside MSAL.
- **Auto-Review:** `/conductor-review`.

## Rollback
Any phase that breaks auth: revert, fix, re-verify. Auth failures block all downstream functionality.

## Current bearer-authentication continuation — 3 December 2026

- [~] Phase 1: [issue #16](https://github.com/edithatogo/pacx/issues/16), [PR #13](https://github.com/edithatogo/pacx/pull/13), commit `7ea88afeb947f4f389824fc936777928f9261f5c`: exact historical two-file source candidate reconciled onto current fork master. No new auth design or credential migration.
- [x] Candidate scope construction tests passed on both exact Windows SDK legs of [PR #15, run 47110314785](https://github.com/edithatogo/pacx/actions/runs/47110314785), two tests per leg at `8041d2bdfd569cccc89722a3b393c6dc90a8ad38`. This is not fallback or native token evidence.
- [ ] Address open review findings: empty account cache, cancellation propagation, fixed redacted diagnostics and broker compatibility with [issue #2](https://github.com/edithatogo/pacx/issues/2). Verify behavior with synthetic tests and review; do not broaden authentication or weaken token policy.
- [ ] Separately authorised read-only smoke on an approved non-production target; verify management resource, supported token scheme, bounded flow-list result and no mutation. Do not retain tokens, device codes, profiles or raw payloads in Git. Phases 2–4 retain their original scope and are not closed by this evidence.

### Review remediation in progress

- [~] Issue #16: reproduce pre-cancelled and forwarded cancellation at the existing provider boundary using strict synthetic repository doubles; no network calls. Require actual RED before source repair. Then verify cancellation in all fallback stages, empty-cache behavior and redacted diagnostics with bounded synthetic controls. Preserve WAM issue #2 and require separate native acceptance. Do not replace the existing provider or close the original phases.

RED receipt: [run 47112822961](https://github.com/edithatogo/pacx/actions/runs/47112822961), source `6cfc261e0b2d683b96201b46397a39fcdc20003b`. Both exact Windows SDK legs executed four tests: two historical scope tests passed; both new cancellation regressions failed with strict mocked repository calls. This proves the pre-cancelled request attempted connection retrieval and the supplied token was not forwarded. The source repair checks cancellation before and after retrieval and forwards the token. GREEN, additional fallback handling and full acceptance remain open. The isolated harness also now requires a distinct receiving base for manual dispatch and a zero-selection negative control; validate on actual hosted execution.

### Current cancellation checkpoint

- [x] Issue #16 / PR #18: [RED run 47112822961](https://github.com/edithatogo/pacx/actions/runs/47112822961), exact `6cfc261e0b2d683b96201b46397a39fcdc20003b`, reproduced two boundary failures on each SDK; [GREEN run 47113788887](https://github.com/edithatogo/pacx/actions/runs/47113788887), `57b99f967a679a6e3a4076a3ddc2c62e80f7d6e7`, four tests passed per SDK with zero failed/skipped. The provider forwards the cancellation token and checks it before and after retrieving the connection. [#20 run 47115567451](https://github.com/edithatogo/pacx/actions/runs/47115567451) repeated 4/4 per SDK with committed lock inputs. This closes the isolated connection-boundary regression only, not authentication Phase 1 or any native smoke. Review replies remain for independent confirmation.
- [ ] Explicitly handle the empty MSAL account cache without passing a null account, test interruption during silent/device/browser fallback and fixed diagnostics rather than raw exceptions. Preserve the existing WAM requirement (#2), and qualify the intended bearer resource selection. Do not invoke real authentication in hosted CI. Retain approved native read-only smoke as a separate gate.
