# PLAN0107: Install Self-Contained Builds

## Goal

Run the installed TUI and CLI without a matching installed .NET runtime
(wt1-3d225536).

## Implementation

- Publish both installers as self-contained single files for the current
  platform; keep install locations, launchers, and overrides unchanged.
- Update the README installation notes.

## Decisions

- Do not use Native AOT yet. Reflection-based JSON and CLI command handling
  crash at runtime, and Google Calendar libraries report AOT warnings.
- Leave files from earlier framework-dependent installs in place; the single
  file does not load them.

## Verification

- Install over a copy of an existing installation in temporary directories.
- Run both launchers without .NET on `PATH` or `DOTNET_ROOT` set.
- Run `task lint:repo` and `task test`.
