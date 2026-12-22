using WolfTodo.Tui.Features.Commands;
using WolfTodo.Tui.Features.TaskFocus;
using WolfTodo.Tui.Features.TaskLinks;
using WolfTodo.Tui.Features.Timing;
using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

internal sealed class FakeApplicationStateStore(
    string? selectedProjectPath,
    TodoSort? sort = null,
    ApplicationSessionState? session = null) : IApplicationStateStore
{
    public ApplicationSessionState? SavedState { get; private set; }

    public string? SavedProjectPath => SavedState?.SelectedProjectPath;

    public ApplicationSessionState Load() => session ?? new(selectedProjectPath, sort ?? TodoSort.Source);

    public void Save(ApplicationSessionState state) => SavedState = state;
}
