using WolfTodo.Tui.Features.Commands;
using WolfTodo.Tui.Features.TaskFocus;
using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Tests.Features.Commands;

public sealed class ApplicationActionCatalogTests
{
    [Fact]
    public void Create_exposes_opening_and_disables_generation_without_a_markdown_selection()
    {
        var bindings = TuiKeyBindings.CreateDefaults(":q");
        var browser = new ProjectBrowserPresenter().CreateView(new ProjectCatalog([], []), BrowserState.Initial);
        var items = new ApplicationActionCatalog().Create(true, browser, null, bindings);
        var generate = items.Single(item => item.Action == ApplicationActionId.GenerateTaskLink);
        generate.IsEnabled.Should().BeFalse();
        generate.DisabledReason.Should().NotBeNullOrEmpty();
        items.Single(item => item.Action == ApplicationActionId.OpenTaskLink).IsEnabled.Should().BeTrue();
    }

    [Fact]
    public void Create_keeps_both_link_actions_in_the_reduced_focus_palette()
    {
        var todo = new TodoItem(3, false, null, "Task", null, [], null, null, "", [], []);
        var project = new TodoProject("Work", "/todos/work.md", [todo]);
        var focus = FocusedTaskState.Create(new TodoIdentity(project.Path, 3), todo);
        var view = new FocusedTaskPresenter().CreateView(new ProjectCatalog([project], []), focus)!;
        var items = new ApplicationActionCatalog().Create(true, null, null,
            TuiKeyBindings.CreateDefaults(":q"), focusedTask: view);
        items.Single(item => item.Action == ApplicationActionId.GenerateTaskLink).IsEnabled.Should().BeTrue();
        items.Single(item => item.Action == ApplicationActionId.OpenTaskLink).IsEnabled.Should().BeTrue();
    }

    [Fact]
    public void Create_shows_the_configured_create_binding_for_adding_a_focus_subtask()
    {
        var todo = new TodoItem(3, false, null, "Task", null, [], null, null, "", [], []);
        var project = new TodoProject("Work", "/todos/work.md", [todo]);
        var view = new FocusedTaskPresenter().CreateView(new ProjectCatalog([project], []),
            FocusedTaskState.Create(new TodoIdentity(project.Path, 3), todo))!;
        var defaults = TuiKeyBindings.CreateDefaults(":q");
        var bindings = defaults with { CreateTodo = defaults.FocusTask };

        var item = new ApplicationActionCatalog().Create(true, null, null, bindings, focusedTask: view)
            .Single(candidate => candidate.Action == ApplicationActionId.FocusAddSubtask);

        item.IsEnabled.Should().BeTrue();
        item.Binding.Should().Be("f");
    }

    [Fact]
    public void Create_exposes_contextual_single_and_multiday_navigation_actions()
    {
        var date = new DateOnly(2026, 9, 4);
        var planner = new DayPlannerPresenter().CreateView(
            new ProjectCatalog([], []),
            PlannerState.CreateInitial(date) with { ViewMode = PlannerViewMode.MultiDay });

        var items = new ApplicationActionCatalog().Create(
            false,
            null,
            planner,
            TuiKeyBindings.CreateDefaults(":q"));

        items.Single(item => item.Action == ApplicationActionId.PlannerPreviousDay).IsEnabled.Should().BeFalse();
        items.Single(item => item.Action == ApplicationActionId.PlannerNextDay).IsEnabled.Should().BeFalse();
        items.Single(item => item.Action == ApplicationActionId.PlannerPreviousColumn).IsEnabled.Should().BeTrue();
        items.Single(item => item.Action == ApplicationActionId.PlannerNextColumn).IsEnabled.Should().BeTrue();
        items.Single(item => item.Action == ApplicationActionId.PlannerToggleView).IsEnabled.Should().BeTrue();
    }
}
