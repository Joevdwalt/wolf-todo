# PLAN0105: Lint Unit-Test Scope

## Goal

Add a Roslyn/MSBuildWorkspace lint tool that flags direct full-TUI tests for review and rejects filesystem access in unit-test projects.

## Steps

- Add a .NET 11 tool that discovers `.Tests.csproj` projects and resolves API and xUnit symbols.
- Emit sorted WTTEST001 warnings and WTTEST002 errors; fail on errors or incomplete project analysis.
- Wire `task lint:tests` into `task lint` and document the rules and exit behavior.
- Verify rule cases and exercise warning-only, mixed, and project-load failure behavior, then report repository totals.

## Decisions

- Preserve existing tests; this rollout reports findings for follow-up cleanup.
- Identify filesystem APIs by resolved symbols so aliases and static imports are covered.
