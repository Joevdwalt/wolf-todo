using WolfTodo.Tui.Features.TaskFocus;
using FluentAssertions;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

internal sealed class StubMonitor(ApplicationFileChanges changes) : IApplicationFileChangeMonitor
{
    public void WatchProjectFiles(IEnumerable<string> paths) { }
    public ApplicationFileChanges Poll() => changes;
    public void Dispose() { }
}
