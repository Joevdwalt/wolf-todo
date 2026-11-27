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

internal sealed class QueuedFileChangeMonitor(
    ApplicationFileChanges changes,
    Action? beforeChange = null,
    int pollAt = 1) : IApplicationFileChangeMonitor
{
    private int pollCount;

    public void WatchProjectFiles(IEnumerable<string> paths)
    {
    }

    public ApplicationFileChanges Poll()
    {
        pollCount++;
        if (pollCount != pollAt) return ApplicationFileChanges.None;
        beforeChange?.Invoke();
        return changes;
    }

    public void Dispose()
    {
    }
}
