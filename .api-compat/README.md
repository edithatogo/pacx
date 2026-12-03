# API Compatibility Baseline

The API Compatibility workflow builds the independently supplied, exact pull-request base commit in an isolated worktree. It compares the Release interface assemblies for both supported target frameworks using the existing centrally pinned Microsoft.DotNet.ApiCompat.Task. Restore uses the committed NuGet locks and retains audit-as-error policy.

No DLL baseline is committed or uploaded. The candidate must include the exact receiving base; if the base changes, reconcile and requalify. A synthetic compatible pair and a removed-public-member negative control verify the task actually runs. Intentional breaking changes require a separately reviewed compatibility decision, not automatic rebaselining or suppression.
