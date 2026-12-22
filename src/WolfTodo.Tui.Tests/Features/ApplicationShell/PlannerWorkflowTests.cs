using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

public sealed class PlannerWorkflowTests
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
        var date = new DateOnly(2026, 9, 9);
        using var cache = new PlannerCalendarAgendaCache(new CalendarProvider(), todayProvider: () => date);
        var workflow = new PlannerWorkflow(new DayPlannerPresenter(), new DayPlannerReducer(), cache,
            null, null, null!, loader);
        var transition = new PlannerTransition(PlannerState.CreateInitial(date), PlannerOperation.Schedule,
            new TodoIdentity("/work.md", 5), ScheduleTarget: PlannerScheduleTarget.AllDay);
        fs.Contents = Shifted;

        var result = workflow.ApplyTransition(
            state, transition, catalog, config, new ProjectTodoMutationService(fs, reader));

        result.State.Browser.CollapsedTodos.Should().ContainSingle()
            .Which.Should().Be(new TodoIdentity("/work.md", 4));
    }
}
