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

internal sealed class ReloadingTimerConfigurationLoader : IApplicationConfigurationLoader
{
    private int loadCount;

    public ApplicationConfiguration Load() => new(
        ["/todos/project.md"],
        TuiKeyBindings.CreateDefaults(":q"))
    {
        Timer = loadCount++ == 0 ? new TimerConfiguration("/logs-before") : null
    };
}
