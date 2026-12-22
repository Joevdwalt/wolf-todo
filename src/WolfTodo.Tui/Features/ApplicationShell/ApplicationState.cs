using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Commands;
using WolfTodo.Tui.Features.TaskFocus;
using WolfTodo.Tui.Features.TaskLinks;
using WolfTodo.Tui.Features.Timing;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Features.ApplicationShell;

public sealed record ApplicationState(TabHostState Tabs, BrowserState Browser)
{
    public ApplicationCommandState Command { get; init; } = ApplicationCommandState.Initial;

    public CommandPaletteState Palette { get; init; } = CommandPaletteState.Closed;

    public PlannerState Planner { get; init; } = PlannerState.CreateInitial(
        DateOnly.FromDateTime(DateTime.Today));

    public ActiveTimer? Timer { get; init; }

    public TaskLinkPanelState? TaskLinkPanel { get; init; }

    public PomodoroPromptState? PomodoroPrompt { get; init; }

    public PomodoroCompletion? PomodoroCompletion { get; init; }

    public RuntimeReloadStatus? ReloadStatus { get; init; }

    public FocusedTaskState? FocusedTask { get; init; }

    public ApplicationState FollowCatalog(ProjectCatalog previous, ProjectCatalog current) =>
        this with { Browser = CollapsedTodoTracker.Remap(Browser, previous, current) };

    public static ApplicationState CreateInitial(TabHostState tabs) => new(tabs, BrowserState.Initial);
}
