using FluentAssertions;
using Spectre.Console;
using Wolf.Controls.TextBox;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.TaskFocus;
using WolfTodo.Tui.Features.TaskFocus.Rendering;

namespace WolfTodo.Tui.Tests.Features.TaskFocus.Rendering;

public sealed class AddSubtaskPromptRendererTests
{
    [Fact]
    public void Render_keeps_the_parent_title_input_and_error_within_the_expected_height()
    {
        using var writer = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            Out = new AnsiConsoleOutput(writer)
        });
        console.Profile.Width = 60;
        var parent = new TodoItem(3, false, null, "Workshop", null, [], null, null, string.Empty, [], []);
        var prompt = new AddSubtaskPromptState(
            TextBoxState.Create("ADD SUBTASK", true, "Slides", true),
            new TodoIdentity("/work.md", 3), parent, "Changed on disk");

        console.Write(AddSubtaskPromptRenderer.Render(prompt, TuiThemes.Wolf, 60));

        var output = writer.ToString();
        output.TrimEnd().Split('\n').Should().HaveCount(AddSubtaskPromptRenderer.Height);
        output.Should().Contain("Under: Workshop").And.Contain("Slides")
            .And.Contain("Changed on disk").And.Contain("Enter ADD").And.Contain("Esc CANCEL");
    }
}
