# PLAN0108: Remember Collapsed Subtasks

## Goal

Keep branches collapsed across edits, planner changes, file reloads, and
restarts (wt1-3ff334fc, wt1-bcd1c101).

## Implementation

- Add `CollapsedTodoTracker` to match tasks between catalogs by title path and
  sibling occurrence, falling back to the same line for an in-place rename.
- Remap collapse state on every catalog reload instead of clearing it, including
  after failed writes.
- Save normal-view collapse to `state.json` as project path and title-path hash.
- Reset result collapse when the query, view, or configuration changes.

## Decisions

- Keep the state out of project Markdown, as ADR0007 requires.
- Reopen a task expanded after a move to another project or a rename made while
  the TUI is closed.

## Verification

- Test line shifts, renames, deletions, duplicate siblings, failed writes, and
  restoring after a restart.
- Run `task test`, `task lint`, and the TUI against a scratch project.
