# PLAN0109: Quick-Add Focus Subtasks

## Goal

Add subtasks from focus mode by title only, without the full editor
(wt1-d2ce0e09).

## Implementation

- Add `ProjectTodoMutationService.AddSubtask` for one conflict-safe insertion
  after the parent's content, before trailing blank lines, using existing
  sibling indentation.
- Open a `TextPrompt` with `create_todo` or the focus command palette. Capture
  the parent on opening so reloads cannot redirect the write.
- Keep the parent highlighted after saving, and the typed title after a failure.

## Verification

- Test insertion, reducer input, workflow success and conflicts, rendering, and
  the palette.
- Run `task test`, `task lint`, and the TUI against a scratch project.
