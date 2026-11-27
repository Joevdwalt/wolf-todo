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

internal sealed class FixedConfigurationLoader(
    TuiKeyBindings? bindings = null,
    TimerConfiguration? timer = null,
    string[]? projectFiles = null,
    SavedSidebarView[]? sidebarItems = null) : IApplicationConfigurationLoader
{
    public ApplicationConfiguration Load() => new(
        [.. projectFiles ?? ["/todos/project.md"]],
        bindings ?? TuiKeyBindings.CreateDefaults(":q"))
    {
        Timer = timer,
        SidebarItems = [.. sidebarItems ?? []]
    };
}
