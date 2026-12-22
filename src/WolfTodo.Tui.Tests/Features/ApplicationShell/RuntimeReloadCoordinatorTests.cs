using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

public sealed class RuntimeReloadCoordinatorTests
{
    private const string Before = "# Work\n\n- [ ] Parent\n  - [ ] Child\n- [ ] Other\n";
    private const string Shifted = "# Work\n\n- [ ] New\n- [ ] Parent\n  - [ ] Child\n- [ ] Other\n";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reload_follows_collapsed_tasks_and_resets_result_choices_only_with_configuration(bool configurationChanged)
    {
        var fs = new MutableProjectFileSystem("/work.md", Before);
        var reader = new MarkdownTodoProjectReader();
        var loader = new ProjectCatalogLoader(new MarkdownTodoProjectRepository(fs, reader));
        var config = new ApplicationConfiguration(["/work.md"], ":q");
        var catalog = loader.Load(config.ProjectFiles);
        var parent = new TodoIdentity("/work.md", 3);
        var state = new ApplicationState(new TabHostState(new TabId("todos")),
            BrowserState.Initial with { CollapsedTodos = [parent] });
        state = state with
        {
            Browser = state.Browser with { ResultCollapsedTodos = [parent], ResultCollapseContext = "0:All:p" }
        };
        using var cache = new PlannerCalendarAgendaCache(new CalendarProvider());
        var coordinator = new RuntimeReloadCoordinator(new FixedConfigurationLoader(projectFiles: ["/work.md"]), loader,
            new QueuedFileChangeMonitor(ApplicationFileChanges.None), cache);
        fs.Contents = Shifted;

        var result = coordinator.Reload(state, config, catalog,
            new SidebarSelectionAnchor(ProjectRowKind.All, null), new ApplicationFileChanges(configurationChanged, true));

        result.State.Browser.ResultCollapsedTodos.Should().ContainSingle()
            .Which.Should().Be(new TodoIdentity("/work.md", 4));
        result.State.Browser.ResultCollapseContext.Should().Be(configurationChanged ? null : "0:All:p");
        result.State.Browser.CollapsedTodos.Should().ContainSingle()
            .Which.Should().Be(new TodoIdentity("/work.md", 4));
    }
}
