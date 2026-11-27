using WolfTodo.Tui.Controls;
using WolfTodo.Tui.Features.Commands;
using WolfTodo.Tui.Features.TaskFocus;
using WolfTodo.Tui.Features.TaskLinks;
using WolfTodo.Tui.Features.TodoEditing;
using FluentAssertions;
using System.Collections.Immutable;
using Spectre.Console;
using Wolf.Controls.TextBox;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Infrastructure;
using WolfTodo.Tui.Infrastructure.Terminal;
using WolfTodo.Tui.Features.Tabs;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.DayPlanner.Rendering;
using WolfTodo.Tui.Features.ProjectBrowser.Rendering;
using WolfTodo.Tui.Rendering;

namespace WolfTodo.Tui.Tests.Infrastructure;

internal sealed class TerminalOutput(TextWriter writer) : IAnsiConsoleOutput
{
    public TextWriter Writer => writer;
    public bool IsTerminal => true;
    public int Width => 140;
    public int Height => 30;
    public void SetEncoding(System.Text.Encoding encoding) { }
}
