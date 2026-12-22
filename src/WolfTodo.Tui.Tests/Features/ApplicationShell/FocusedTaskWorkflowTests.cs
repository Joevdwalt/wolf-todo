using FluentAssertions;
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
}
