using WolfTodo.Tui.Features.TaskFocus;
using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.Commands;

internal sealed record PlannerAvailability(
    string? Reason, string? CreateReason, string? SelectedReason, string? AssignReason,
    string? ExportReason, string? DayReason);
