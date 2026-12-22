using FluentAssertions;
using Wolf.Controls.TextBox;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;
using WolfTodo.Tui.Features.TaskFocus;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

public sealed class FocusedTaskWorkflowTests
{
    private const string Before = "# Work\n\n- [ ] Parent\n  - [ ] Child\n- [ ] Other\n";
    private const string Shifted = "# Work\n\n- [ ] New\n- [ ] Parent\n  - [ ] Child\n- [ ] Other\n";

    [Fact]
    public void ApplyTransition_follows_collapsed_tasks_when_lines_shift()
    {
        var fs = new MutableProjectFileSystem("/work.md", Before);
        var reader = new MarkdownTodoProjectReader();
        var loader = new ProjectCatalogLoader(new MarkdownTodoProjectRepository(fs, reader));
        var config = new ApplicationConfiguration(["/work.md"], ":q");
        var catalog = loader.Load(config.ProjectFiles);
        var parent = new TodoIdentity("/work.md", 3);
        var state = new ApplicationState(new TabHostState(new TabId("todos")),
            BrowserState.Initial with { CollapsedTodos = [parent] });
        var todo = catalog.Projects[0].Todos[0];
        var transition = new FocusedTaskTransition(FocusedTaskState.Create(parent, todo),
            FocusedTaskOperation.ToggleCompleted, parent, ExpectedTodo: todo);
        fs.Contents = Shifted;

        var result = new FocusedTaskWorkflow(loader, null!, null).ApplyTransition(
            state, transition, catalog, config, new ProjectTodoMutationService(fs, reader));

        result.State.Browser.CollapsedTodos.Should().ContainSingle()
            .Which.Should().Be(new TodoIdentity("/work.md", 4));
    }

    [Theory]
    [InlineData(3, "# Work\n\n- [ ] Parent\n  - [ ] Child\n  - [ ] New\n- [ ] Other\n")]
    [InlineData(4, "# Work\n\n- [ ] Parent\n  - [ ] Child\n    - [ ] New\n- [ ] Other\n")]
    public void ApplyTransition_adds_a_subtask_and_keeps_the_root_and_selection(int parentLine, string expected)
    {
        var fs = new MutableProjectFileSystem("/work.md", Before);

        var focus = AddSubtask(fs, parentLine);

        fs.Contents.Should().Be(expected);
        focus.RootIdentity.SourceLine.Should().Be(3);
        focus.SelectedIdentity.SourceLine.Should().Be(parentLine);
        focus.SubtaskPrompt.Should().BeNull();
        focus.StatusMessage.Should().Be("Subtask added.");
    }

    [Fact]
    public void ApplyTransition_keeps_the_typed_title_when_the_parent_moved_on_disk()
    {
        var fs = new MutableProjectFileSystem("/work.md", Before);

        var focus = AddSubtask(fs, 3, () => fs.Contents = Shifted);

        fs.Contents.Should().Be(Shifted);
        focus.SubtaskPrompt!.Input.Text.Should().Be("New");
        focus.SubtaskPrompt.Error.Should().Contain("changed on disk");
    }

    [Fact]
    public void ApplyTransition_keeps_the_typed_title_when_writing_fails()
    {
        var focus = AddSubtask(new FailingWriteProjectFileSystem("/work.md", Before), 3);

        focus.SubtaskPrompt!.Input.Text.Should().Be("New");
        focus.SubtaskPrompt.Error.Should().Contain("disk full");
    }

    private static FocusedTaskState AddSubtask(IProjectFileSystem fs, int parentLine, Action? beforeSave = null)
    {
        var reader = new MarkdownTodoProjectReader();
        var loader = new ProjectCatalogLoader(new MarkdownTodoProjectRepository(fs, reader));
        var config = new ApplicationConfiguration(["/work.md"], ":q");
        var catalog = loader.Load(config.ProjectFiles);
        var parent = TodoTree.FindBySourceLine(catalog, "/work.md", parentLine)!;
        var identity = new TodoIdentity("/work.md", parentLine);
        var focus = FocusedTaskState.Create(new TodoIdentity("/work.md", 3), catalog.Projects[0].Todos[0]) with
        {
            SelectedIdentity = identity,
            SubtaskPrompt = new AddSubtaskPromptState(
                TextBoxState.Create("ADD SUBTASK", true, "New", true), identity, parent)
        };
        beforeSave?.Invoke();

        return new FocusedTaskWorkflow(loader, null!, null).ApplyTransition(
            new ApplicationState(new TabHostState(new TabId("todos")), BrowserState.Initial),
            new FocusedTaskTransition(
                focus, FocusedTaskOperation.AddSubtask, identity, ExpectedTodo: parent, SubtaskTitle: "New"),
            catalog, config, new ProjectTodoMutationService(fs, reader)).State.FocusedTask!;
    }
}
