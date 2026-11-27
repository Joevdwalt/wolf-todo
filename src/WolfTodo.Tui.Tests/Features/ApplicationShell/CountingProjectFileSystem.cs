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

internal sealed class CountingProjectFileSystem(string path, string contents) : IProjectFileSystem
{
    public int ReadCount { get; private set; }

    public bool FileExists(string candidate) => candidate == path;

    public string GetFullPath(string candidate) => candidate;

    public string ReadAllText(string candidate)
    {
        ReadCount++;
        return contents;
    }
}
