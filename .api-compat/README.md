# API compatibility baseline

The pull request workflow builds the interfaces assembly from the exact base
commit and compares it with the candidate in Release configuration for both
supported targets, `net10.0` and `net11.0`. The base checkout is disposable;
there is no committed baseline DLL in this repository.

The workflow installs the pinned official Microsoft.DotNet.ApiCompat.Tool and
passes the base assembly as `--left` and the candidate as `--right`. Removed
public APIs and changed parameter names fail the check. Build and audit failures
also remain failures; no suppression file is generated automatically.

An intentional breaking API change needs explicit review and a documented
compatibility/versioning decision before changing the baseline contract.
