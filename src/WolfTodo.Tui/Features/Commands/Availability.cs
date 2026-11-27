using WolfTodo.Tui.Features.TaskFocus;
using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.Commands;

internal sealed record Availability(
    BrowserAvailability Browser,
    PlannerAvailability Planner,
    string? TimerReason,
    string? PomodoroReason);
