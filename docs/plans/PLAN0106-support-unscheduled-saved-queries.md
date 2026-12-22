# PLAN0106: Support Unscheduled Saved Queries

## Goal

Let saved sidebar views find tasks without a schedule using `scheduled:none`
(wt1-47b458b4).

## Implementation

- Accept `none` case-insensitively as a saved-query scheduled value; reject it
  with range operators. Keep `DateExpression` unchanged because editors share it.
- Treat subtasks as inheriting their ancestors' schedule, so undated subtasks of
  a scheduled task do not match.
- Pass ancestor schedule state through row building, and share one recursive
  direct-match helper between sidebar counts and completed-task detection.
- Update SPEC0014 and README.

## Verification

- Test parsing, matching, inheritance, configuration loading, and saved-view
  rows, counts, order, and completion visibility.
- Run `task test`, `task lint`, and exercise the view in the TUI.
