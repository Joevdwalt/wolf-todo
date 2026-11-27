using Spectre.Console;
using Wolf.Controls;
using Wolf.Controls.MultilineTextBox;
using Wolf.Controls.SelectList;
using Wolf.Controls.TextBox;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Controls;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.TodoEditing;

namespace WolfTodo.ComponentHarness;

internal static class DialogFixture
{
    public static TodoTaskEditorState Create()
    {
        var todo = new TodoItem(
            12,
            false,
            "ACME-42",
            "Prepare customer workshop",
            TodoPriority.High,
            ["client", "workshop"],
            null,
            null,
            "Delivery",
            [new TodoNote(13, "Confirm the attendee list and room setup.")],
            [new TodoItem(14, false, null, "Draft the agenda", null, [], null, null, string.Empty, [], []),
             new TodoItem(15, true, null, "Send pre-read material", null, [], null, null, string.Empty, [], [])])
        {
            Schedule = new TodoSchedule(new DateOnly(2026, 7, 30), new TimeOnly(10, 30)),
            Duration = TimeSpan.FromMinutes(90)
        };

        return TodoTaskEditorState.Edit(todo, new TodoIdentity("/fixtures/client-work.md", todo.SourceLine)) with
        {
            SelectedIndex = (int)TodoFormField.Tags
        };
    }
}
