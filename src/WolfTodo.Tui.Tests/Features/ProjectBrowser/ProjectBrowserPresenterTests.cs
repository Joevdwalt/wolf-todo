using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Tests.Features.ProjectBrowser;

public sealed class ProjectBrowserPresenterTests
{
    private readonly ProjectBrowserPresenter presenter = new();

    [Fact]
    public void CreateView_collapses_nested_branches_and_keeps_selection_on_a_visible_ancestor()
    {
        var grandchild = Todo("Grandchild") with { SourceLine = 3 };
        var child = Todo("Child") with { SourceLine = 2, Subtasks = [grandchild] };
        var root = Todo("Root") with { SourceLine = 1, Subtasks = [child] };
        var catalog = new ProjectCatalog([Project("Alpha", root)], []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            CollapsedTodos = [new TodoIdentity("/Alpha.md", 1)],
            PendingTodoSelection = new TodoIdentity("/Alpha.md", 3)
        };

        var view = presenter.CreateView(catalog, state);

        view.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Root");
        view.SelectedTodo!.Title.Should().Be("Root");
        view.Todos.Single(row => row.Todo is not null).IsCollapsed.Should().BeTrue();
        view.ExpandableTodos.Should().Contain(new TodoIdentity("/Alpha.md", 2));
    }

    [Fact]
    public void CreateView_reveals_matching_descendants_without_changing_collapse_state()
    {
        var child = Todo("Matching child") with { SourceLine = 2 };
        var root = Todo("Root") with { SourceLine = 1, Subtasks = [child] };
        var catalog = new ProjectCatalog([Project("Alpha", root)], []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            FilterText = "matching",
            CollapsedTodos = [new TodoIdentity("/Alpha.md", 1)]
        };

        var filtered = presenter.CreateView(catalog, state);
        var unfiltered = presenter.CreateView(catalog, state with { FilterText = "" });

        filtered.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Root", "Matching child");
        unfiltered.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Root");
        filtered.State.CollapsedTodos.Should().Contain(new TodoIdentity("/Alpha.md", 1));
    }

    [Fact]
    public void Filtered_results_can_be_collapsed_without_changing_normal_view()
    {
        var child = Todo("Matching child") with { SourceLine = 2 };
        var root = Todo("Root") with { SourceLine = 1, Subtasks = [child] };
        var catalog = new ProjectCatalog([Project("Alpha", root)], []);
        var identity = new TodoIdentity("/Alpha.md", 1);
        var state = BrowserState.Initial with { ProjectIndex = 1, Focus = BrowserFocus.Todos,
            FilterText = "matching", CollapsedTodos = [identity] };
        var initial = presenter.CreateView(catalog, state);
        var reducer = new BrowserReducer();
        var config = new WolfTodo.Tui.Features.Configuration.ApplicationConfiguration([], ":q");
        var collapsed = reducer.Reduce(initial.State, new ConsoleKeyInfo('c', ConsoleKey.C, false, false, false), config, initial);
        var view = presenter.CreateView(catalog, collapsed.State);
        view.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title).Should().Equal("Root");
        view.Todos.Single(row => row.Todo is not null).IsCollapsed.Should().BeTrue();
        view.State.CollapsedTodos.Should().Contain(identity);
        var expanded = reducer.Reduce(view.State, new ConsoleKeyInfo('c', ConsoleKey.C, false, false, false), config, view);
        presenter.CreateView(catalog, expanded.State).Todos.Count(row => row.Todo is not null).Should().Be(2);
        presenter.CreateView(catalog, collapsed.State with { FilterText = "child" }).Todos
            .Count(row => row.Todo is not null).Should().Be(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Collapse_all_works_in_saved_view_with_or_without_search(bool search)
    {
        var today = new DateOnly(2026, 7, 19);
        var child = Todo("Matching child") with { SourceLine = 2 };
        var root = ScheduledTodo("Root", today, 9) with { SourceLine = 1, Subtasks = [child] };
        var catalog = new ProjectCatalog([Project("Alpha", root)], []);
        var renderer = new ProjectBrowserPresenter(() => today);
        var state = BrowserState.Initial with { ProjectIndex = 1, Focus = BrowserFocus.Todos,
            FilterText = search ? "matching" : "" };
        var views = System.Collections.Immutable.ImmutableArray.Create(TodayView());
        var initial = renderer.CreateView(catalog, state, views);
        initial.Todos.Count(row => row.Todo is not null).Should().Be(2);
        var reducer = new BrowserReducer();
        var config = new WolfTodo.Tui.Features.Configuration.ApplicationConfiguration([], ":q");
        var collapsed = reducer.Reduce(initial.State, new ConsoleKeyInfo('C', ConsoleKey.C, true, false, false), config, initial);
        var result = renderer.CreateView(catalog, collapsed.State, views);
        result.Todos.Count(row => row.Todo is not null).Should().Be(1);
        var expanded = reducer.Reduce(result.State, new ConsoleKeyInfo('C', ConsoleKey.C, true, false, false), config, result);
        renderer.CreateView(catalog, expanded.State, views).Todos.Count(row => row.Todo is not null).Should().Be(2);
    }

    [Fact]
    public void CreateView_projects_marked_identities_independently_from_the_cursor()
    {
        var catalog = new ProjectCatalog(
            [Project("Alpha", Todo("First"), Todo("Second") with { SourceLine = 2 })], []);
        var marked = new TodoIdentity("/Alpha.md", 2);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            MarkedTodos = [marked]
        };

        var result = presenter.CreateView(catalog, state);
        var rows = result.Todos.Where(row => row.Todo is not null).ToArray();

        rows[0].IsSelected.Should().BeTrue();
        rows[0].IsMarked.Should().BeFalse();
        rows[1].IsMarked.Should().BeTrue();
    }

    [Fact]
    public void CreateView_configured_today_aggregates_tasks_scheduled_today()
    {
        var today = new DateOnly(2026, 7, 19);
        var todayPresenter = new ProjectBrowserPresenter(() => today);
        var catalog = new ProjectCatalog(
            [
                Project(
                    "Alpha",
                    ScheduledTodo("Alpha today", today, 9),
                    Todo("Alpha unscheduled"),
                    ScheduledTodo("Alpha overdue", today.AddDays(-1), 9),
                    ScheduledTodo("Alpha tomorrow", today.AddDays(1), 9),
                    ScheduledTodo("Alpha completed", today, 10, completed: true)),
                Project("Beta", ScheduledTodo("Beta today", today, 14))
            ],
            []);

        var result = todayPresenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1 },
            [TodayView()]);

        result.Projects.Select(row => row.Title).Should().Equal("All", "@today", "Alpha", "Beta");
        result.Projects[1].Kind.Should().Be(ProjectRowKind.SavedQuery);
        result.Projects[1].ActiveCount.Should().Be(2);
        result.SelectedProjectTitle.Should().Be("@today");
        result.SelectedProjectPath.Should().BeNull();
        result.Todos.Where(row => row.Heading is not null).Select(row => row.Heading)
            .Should().Equal("Alpha", "Beta");
        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Alpha today", "Beta today");
    }

    [Fact]
    public void CreateView_configured_today_honors_completed_visibility_filtering_and_its_order()
    {
        var today = new DateOnly(2026, 7, 19);
        var todayPresenter = new ProjectBrowserPresenter(() => today);
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                ScheduledTodo("Zulu open", today, 9),
                ScheduledTodo("Alpha 10", today, 10),
                ScheduledTodo("Alpha 2", today, 12),
                ScheduledTodo("Alpha done", today, 11, completed: true),
                ScheduledTodo("Alpha tomorrow", today.AddDays(1), 8))],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            FilterText = "alpha",
            Sort = new TodoSort(TodoSortProperty.Name, TodoSortDirection.Ascending)
        };

        var nameOrder = new TodoSort(TodoSortProperty.Name, TodoSortDirection.Ascending);
        var hidden = todayPresenter.CreateView(catalog, state, [TodayView(nameOrder)]);
        var shown = todayPresenter.CreateView(catalog, state with { ShowCompleted = true }, [TodayView(nameOrder)]);

        hidden.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Alpha 2", "Alpha 10");
        shown.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Alpha 2", "Alpha 10", "Alpha done");
    }

    [Fact]
    public void CreateView_today_empty_state_points_to_completed_visibility()
    {
        var today = new DateOnly(2026, 7, 19);
        var catalog = new ProjectCatalog(
            [Project("Alpha", ScheduledTodo("Done today", today, 9, completed: true))],
            []);
        var state = BrowserState.Initial with { ProjectIndex = 1 };

        var result = new ProjectBrowserPresenter(() => today).CreateView(catalog, state, [TodayView()]);

        result.Todos.Where(row => row.Todo is not null).Should().BeEmpty();
        result.EmptyMessage.Should().Be(
            "No active todos match @today — use :completed to show completed todos");
    }

    [Fact]
    public void CreateView_today_retains_ancestors_of_scheduled_subtasks_only()
    {
        var today = new DateOnly(2026, 7, 19);
        var scheduledChild = ScheduledTodo("Scheduled child", today, 9) with { SourceLine = 2 };
        var unrelatedChild = Todo("Unrelated child") with { SourceLine = 3 };
        var parent = Todo("Parent") with
        {
            SourceLine = 1,
            Subtasks = [scheduledChild, unrelatedChild]
        };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var result = new ProjectBrowserPresenter(() => today).CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1 },
            [TodayView()]);
        var rows = result.Todos.Where(row => row.Todo is not null).ToArray();

        rows.Select(row => row.Todo!.Title).Should().Equal("Parent", "Scheduled child");
        rows[0].TreePath.Should().BeEmpty();
        rows[1].TreePath.Should().Equal(TodoTreeSegment.LastSibling);
        result.Projects[1].ActiveCount.Should().Be(1);
    }

    [Fact]
    public void CreateView_adds_saved_query_items_and_applies_their_query_and_order()
    {
        var today = new DateOnly(2026, 7, 22);
        SavedTodoQuery.TryParse("scheduled:t-1", out var query, out _).Should().BeTrue();
        var savedView = new SavedSidebarView(
            "@yesterday",
            query,
            new TodoSort(TodoSortProperty.Schedule, TodoSortDirection.Descending));
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                ScheduledTodo("Yesterday early", today.AddDays(-1), 8),
                ScheduledTodo("Today", today, 9),
                ScheduledTodo("Yesterday late", today.AddDays(-1), 16),
                ScheduledTodo("Yesterday done", today.AddDays(-1), 12, completed: true))],
            []);
        var state = BrowserState.Initial with { ProjectIndex = 1 };
        var queryPresenter = new ProjectBrowserPresenter(() => today);

        var hidden = queryPresenter.CreateView(catalog, state, [savedView]);
        var shown = queryPresenter.CreateView(catalog, state with { ShowCompleted = true }, [savedView]);

        hidden.Projects.Select(row => row.Title).Should().Equal("All", "@yesterday", "Alpha");
        hidden.Projects[1].Kind.Should().Be(ProjectRowKind.SavedQuery);
        hidden.Projects[1].ActiveCount.Should().Be(2);
        hidden.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Yesterday late", "Yesterday early");
        shown.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Yesterday late", "Yesterday early", "Yesterday done");
    }

    [Fact]
    public void CreateView_unscheduled_view_excludes_subtasks_of_scheduled_todos_from_rows_and_count()
    {
        var today = new DateOnly(2026, 7, 22);
        SavedTodoQuery.TryParse("scheduled:none", out var query, out _).Should().BeTrue();
        var view = new SavedSidebarView(
            "@unscheduled",
            query,
            new TodoSort(TodoSortProperty.Priority, TodoSortDirection.Descending));
        var scheduled = ScheduledTodo("Scheduled parent", today, 8) with
        {
            SourceLine = 1,
            Subtasks =
            [
                Todo("Inherited child") with
                {
                    SourceLine = 2,
                    Subtasks = [Todo("Inherited grandchild") with { SourceLine = 3 }]
                }
            ]
        };
        var low = Todo("Low parent") with
        {
            SourceLine = 4,
            Subtasks = [Todo("Undated child") with { SourceLine = 5 }]
        };
        var high = Todo("High") with { SourceLine = 6, Priority = TodoPriority.High };
        var done = Todo("Done", completed: true) with { SourceLine = 7 };
        var catalog = new ProjectCatalog([Project("Alpha", scheduled, low, high, done)], []);
        var state = BrowserState.Initial with { ProjectIndex = 1 };
        var queryPresenter = new ProjectBrowserPresenter(() => today);

        var hidden = queryPresenter.CreateView(catalog, state, [view]);
        var shown = queryPresenter.CreateView(catalog, state with { ShowCompleted = true }, [view]);

        hidden.Projects[1].ActiveCount.Should().Be(3);
        hidden.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("High", "Low parent", "Undated child");
        shown.Projects[1].ActiveCount.Should().Be(3);
        shown.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("High", "Low parent", "Undated child", "Done");
    }

    [Fact]
    public void CreateView_intersects_a_saved_query_with_the_live_slash_filter()
    {
        var today = new DateOnly(2026, 7, 22);
        SavedTodoQuery.TryParse("scheduled:t-1", out var query, out _).Should().BeTrue();
        var savedView = new SavedSidebarView("@yesterday", query, TodoSort.Source);
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                ScheduledTodo("Call supplier", today.AddDays(-1), 8),
                ScheduledTodo("Write report", today.AddDays(-1), 9))],
            []);

        var result = new ProjectBrowserPresenter(() => today).CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, FilterText = "report" },
            [savedView]);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Write report");
    }

    [Fact]
    public void CreateView_saved_query_match_reveals_eligible_recursive_subtasks_and_keeps_direct_count()
    {
        SavedTodoQuery.TryParse("tag:focus", out var query, out _).Should().BeTrue();
        var grandchild = Todo("Grandchild") with { SourceLine = 3 };
        var child = Todo("Child") with { SourceLine = 2, Subtasks = [grandchild] };
        var parent = Todo("Matching parent") with
        {
            SourceLine = 1,
            Tags = ["focus"],
            Subtasks = [child, Todo("Completed child", completed: true) with { SourceLine = 4 }]
        };
        var view = new SavedSidebarView("@focus", query, TodoSort.Source);
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var hidden = presenter.CreateView(catalog, BrowserState.Initial with { ProjectIndex = 1 }, [view]);
        var shown = presenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, ShowCompleted = true },
            [view]);

        hidden.Projects[1].ActiveCount.Should().Be(1);
        hidden.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Matching parent", "Child", "Grandchild");
        hidden.Todos.Where(row => row.Todo is not null).Select(row => row.Identity!.SourceLine)
            .Should().Equal(1, 2, 3);
        shown.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Matching parent", "Child", "Grandchild", "Completed child");
    }

    [Fact]
    public void CreateView_saved_query_match_under_unmatched_parent_keeps_only_its_path_and_search_narrows_expansion()
    {
        SavedTodoQuery.TryParse("tag:focus", out var query, out _).Should().BeTrue();
        var match = Todo("Matching child") with
        {
            SourceLine = 2,
            Tags = ["focus"],
            Subtasks = [Todo("Child detail") with { SourceLine = 3 }]
        };
        var parent = Todo("Context parent") with
        {
            SourceLine = 1,
            Subtasks = [match, Todo("Unrelated sibling") with { SourceLine = 4 }]
        };
        var view = new SavedSidebarView("@focus", query, TodoSort.Source);
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var expanded = presenter.CreateView(catalog, BrowserState.Initial with { ProjectIndex = 1 }, [view]);
        var filtered = presenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, FilterText = "matching child" },
            [view]);
        var noSearchMatch = presenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, FilterText = "absent" },
            [view]);

        expanded.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Context parent", "Matching child", "Child detail");
        filtered.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Context parent", "Matching child", "Child detail");
        noSearchMatch.Todos.Where(row => row.Todo is not null).Should().BeEmpty();
        expanded.Projects[1].ActiveCount.Should().Be(1);
    }

    [Fact]
    public void CreateView_search_finds_a_nonmatching_child_revealed_by_a_saved_query_parent()
    {
        SavedTodoQuery.TryParse("tag:focus", out var query, out _).Should().BeTrue();
        var parent = Todo("Focus parent") with
        {
            SourceLine = 1,
            Tags = ["focus"],
            Subtasks =
            [
                Todo("Needle child") with
                {
                    SourceLine = 2,
                    Subtasks = [Todo("Detail") with { SourceLine = 3 }]
                },
                Todo("Other child") with { SourceLine = 4 }
            ]
        };
        var view = new SavedSidebarView("@focus", query, TodoSort.Source);
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var result = presenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, FilterText = "needle" },
            [view]);
        var rows = result.Todos.Where(row => row.Todo is not null).ToArray();

        rows.Select(row => row.Todo!.Title).Should().Equal("Focus parent", "Needle child", "Detail");
        rows.Select(row => row.Identity!.SourceLine).Should().Equal(1, 2, 3);
        rows.Select(row => TodoTreeFormatter.Format(row.TreePath))
            .Should().Equal(string.Empty, "└─ ", "   └─ ");
        result.Projects[1].ActiveCount.Should().Be(1);
    }

    [Fact]
    public void CreateView_groups_all_projects_and_hides_completed_todos()
    {
        var catalog = new ProjectCatalog(
            [
                Project("Alpha", Todo("Open"), Todo("Done", completed: true)),
                Project("Beta", Todo("Another"))
            ],
            []);

        var result = presenter.CreateView(catalog, BrowserState.Initial);

        result.Projects.Select(row => row.Title).Should().Equal("All", "Alpha", "Beta");
        result.Projects[0].ActiveCount.Should().Be(2);
        result.Todos.Where(row => row.Heading is not null).Select(row => row.Heading)
            .Should().Equal("Alpha", "Beta");
        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Open", "Another");
        result.Todos.Where(row => row.Todo is not null).Select(row => row.ProjectTitle)
            .Should().Equal("Alpha", "Beta");
    }

    [Fact]
    public void CreateView_includes_completed_todos_after_open_todos_when_enabled()
    {
        var catalog = new ProjectCatalog(
            [Project("Alpha", Todo("Done", completed: true), Todo("Open"))],
            []);
        var state = BrowserState.Initial with { ShowCompleted = true };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Open", "Done");
    }

    [Fact]
    public void CreateView_exposes_selected_source_error_as_a_diagnostic()
    {
        var catalog = new ProjectCatalog([], [new ProjectSourceError("missing", "/missing", "not found")]);
        var state = BrowserState.Initial with { ProjectIndex = 1 };

        var result = presenter.CreateView(catalog, state);

        result.Diagnostic.Should().Be("not found");
        result.SelectedProjectPath.Should().Be("/missing");
    }

    [Theory]
    [InlineData("RENEWAL", "Contract renewal")]
    [InlineData("abc-123", "Reference match")]
    [InlineData("#NOW", "Tag match")]
    [InlineData("contracts", "Section match")]
    [InlineData("2026-07-15", "Schedule match")]
    [InlineData("09:30", "Schedule match")]
    public void CreateView_filters_todos_by_supported_metadata_case_insensitively(
        string filter,
        string expectedTitle)
    {
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                Todo("Title match") with { Title = "Contract renewal" },
                Todo("Reference match") with { ExternalReference = "ABC-123" },
                Todo("Tag match") with { Tags = ["now"] },
                Todo("Section match") with { SectionPath = "Client / Contracts" },
                Todo("Schedule match") with
                {
                    Schedule = new TodoSchedule(new DateOnly(2026, 7, 15), new TimeOnly(9, 30))
                },
                Todo("No match"))],
            []);
        var state = BrowserState.Initial with { FilterText = filter };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal(expectedTitle);
    }

    [Fact]
    public void CreateView_uses_the_filter_draft_live_while_filter_mode_is_active()
    {
        var matchingTodo = Todo("Renew contract") with
        {
            SourceLine = 1,
            Subtasks = [Todo("Review renewal terms") with { SourceLine = 2 }]
        };
        var catalog = new ProjectCatalog(
            [Project("Alpha", matchingTodo, Todo("Prepare invoice") with { SourceLine = 3 })],
            []);
        var state = BrowserState.Initial with
        {
            IsFilterMode = true,
            FilterText = "invoice",
            FilterDraft = "renew"
        };

        var result = presenter.CreateView(catalog, state);
        var committed = presenter.CreateView(catalog, state with
        {
            IsFilterMode = false,
            FilterText = "renew"
        });

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Renew contract", "Review renewal terms");
        committed.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Renew contract", "Review renewal terms");
    }

    [Fact]
    public void CreateView_filters_only_the_selected_project_and_keeps_project_counts_unfiltered()
    {
        var catalog = new ProjectCatalog(
            [
                Project("Alpha", Todo("Alpha match"), Todo("Alpha other")),
                Project("Beta", Todo("Beta match"), Todo("Beta other"))
            ],
            []);
        var state = BrowserState.Initial with { ProjectIndex = 2, FilterText = "match" };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Beta match");
        result.Projects[1].ActiveCount.Should().Be(2);
    }

    [Fact]
    public void CreateView_omits_nonmatching_project_and_section_headings_in_all()
    {
        var catalog = new ProjectCatalog(
            [
                Project("Alpha", Todo("Match") with { SectionPath = "Included" }),
                Project("Beta", Todo("Other") with { SectionPath = "Excluded" })
            ],
            []);
        var state = BrowserState.Initial with { FilterText = "match" };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Heading is not null).Select(row => row.Heading)
            .Should().Equal("Alpha", "Included");
    }

    [Fact]
    public void CreateView_shows_selectable_ancestor_context_for_a_matching_subtask()
    {
        var child = Todo("Matching child") with { SourceLine = 2 };
        var unrelatedChild = Todo("Unrelated child") with { SourceLine = 3 };
        var parent = Todo("Unrelated parent") with
        {
            SourceLine = 1,
            Subtasks = [child, unrelatedChild]
        };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);
        var state = BrowserState.Initial with { FilterText = "matching" };

        var result = presenter.CreateView(catalog, state);
        var todoRows = result.Todos.Where(row => row.Todo is not null).ToArray();

        todoRows.Select(row => row.Todo!.Title).Should().Equal("Unrelated parent", "Matching child");
        todoRows[0].TreePath.Should().BeEmpty();
        todoRows[1].TreePath.Should().Equal(TodoTreeSegment.LastSibling);
        result.SelectableTodoCount.Should().Be(2);
    }

    [Fact]
    public void CreateView_search_match_reveals_its_full_recursive_subtask_tree()
    {
        var grandchild = Todo("Review draft") with { SourceLine = 3 };
        var child = Todo("Draft outline") with { SourceLine = 2, Subtasks = [grandchild] };
        var unrelated = Todo("Unrelated sibling") with { SourceLine = 4 };
        var parent = Todo("Prepare proposal") with
        {
            SourceLine = 1,
            Subtasks = [child, unrelated]
        };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var result = presenter.CreateView(
            catalog,
            BrowserState.Initial with { FilterText = "proposal" });
        var rows = result.Todos.Where(row => row.Todo is not null).ToArray();

        rows.Select(row => row.Todo!.Title)
            .Should().Equal("Prepare proposal", "Draft outline", "Review draft", "Unrelated sibling");
        rows.Select(row => row.Identity!.SourceLine).Should().Equal(1, 2, 3, 4);
        rows.Select(row => TodoTreeFormatter.Format(row.TreePath))
            .Should().Equal(string.Empty, "├─ ", "│  └─ ", "└─ ");
    }

    [Fact]
    public void CreateView_match_in_a_descendant_reveals_only_that_descendants_subtree()
    {
        var matchingGrandchild = Todo("Matching grandchild") with
        {
            SourceLine = 3,
            Subtasks = [Todo("Grandchild follow-up") with { SourceLine = 4 }]
        };
        var matchingChild = Todo("Matching child") with
        {
            SourceLine = 2,
            Subtasks = [matchingGrandchild]
        };
        var parent = Todo("Context parent") with
        {
            SourceLine = 1,
            Subtasks = [matchingChild, Todo("Unrelated sibling") with { SourceLine = 5 }]
        };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var result = presenter.CreateView(
            catalog,
            BrowserState.Initial with { FilterText = "matching child" });

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Context parent", "Matching child", "Matching grandchild", "Grandchild follow-up");
    }

    [Fact]
    public void CreateView_expanded_search_descendants_obey_completed_visibility()
    {
        var parent = Todo("Matching parent") with
        {
            SourceLine = 1,
            Subtasks =
            [
                Todo("Open child") with { SourceLine = 2 },
                Todo("Completed child", completed: true) with { SourceLine = 3 }
            ]
        };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var hidden = presenter.CreateView(catalog, BrowserState.Initial with { FilterText = "matching" });
        var shown = presenter.CreateView(
            catalog,
            BrowserState.Initial with { FilterText = "matching", ShowCompleted = true });

        hidden.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Matching parent", "Open child");
        shown.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Matching parent", "Open child", "Completed child");
    }

    [Fact]
    public void CreateView_configured_today_and_yesterday_share_saved_view_descendant_context()
    {
        var today = new DateOnly(2026, 7, 22);
        SavedTodoQuery.TryParse("scheduled:t-1", out var query, out _).Should().BeTrue();
        var todayParent = ScheduledTodo("Matching today parent", today, 9) with
        {
            SourceLine = 1,
            Subtasks =
            [
                ScheduledTodo("Today child", today, 10) with { SourceLine = 2 },
                ScheduledTodo("Tomorrow child", today.AddDays(1), 11) with { SourceLine = 3 }
            ]
        };
        var yesterdayParent = ScheduledTodo("Matching yesterday parent", today.AddDays(-1), 12) with
        {
            SourceLine = 4,
            Subtasks =
            [
                ScheduledTodo("Yesterday child", today.AddDays(-1), 13) with { SourceLine = 5 },
                ScheduledTodo("Today child", today, 14) with { SourceLine = 6 }
            ]
        };
        var catalog = new ProjectCatalog([Project("Alpha", todayParent, yesterdayParent)], []);
        var queryView = new SavedSidebarView("@yesterday", query, TodoSort.Source);
        var queryPresenter = new ProjectBrowserPresenter(() => today);

        var todayResult = queryPresenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, FilterText = "matching" },
            [TodayView()]);
        var savedResult = queryPresenter.CreateView(
            catalog,
            BrowserState.Initial with { ProjectIndex = 1, FilterText = "matching" },
            [queryView]);

        todayResult.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Matching today parent", "Today child", "Tomorrow child");
        savedResult.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Matching yesterday parent", "Yesterday child", "Today child");
    }

    [Fact]
    public void CreateView_builds_tree_paths_from_visible_sibling_positions()
    {
        var grandchild = Todo("Grandchild") with { SourceLine = 3 };
        var firstChild = Todo("First child") with { SourceLine = 2, Subtasks = [grandchild] };
        var lastChild = Todo("Last child") with { SourceLine = 4 };
        var parent = Todo("Parent") with { SourceLine = 1, Subtasks = [firstChild, lastChild] };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var result = presenter.CreateView(catalog, BrowserState.Initial with { ProjectIndex = 1 });
        var rows = result.Todos.Where(row => row.Todo is not null).ToArray();

        rows.Select(row => row.Todo!.Title).Should().Equal(
            "Parent",
            "First child",
            "Grandchild",
            "Last child");
        rows[0].TreePath.Should().BeEmpty();
        rows[1].TreePath.Should().Equal(TodoTreeSegment.HasFollowingSibling);
        rows[2].TreePath.Should().Equal(
            TodoTreeSegment.HasFollowingSibling,
            TodoTreeSegment.LastSibling);
        rows[3].TreePath.Should().Equal(TodoTreeSegment.LastSibling);
    }

    [Fact]
    public void CreateView_promotes_open_descendants_when_a_completed_ancestor_is_hidden()
    {
        var child = Todo("Open child") with { SourceLine = 2 };
        var parent = Todo("Completed parent", completed: true) with { SourceLine = 1, Subtasks = [child] };
        var catalog = new ProjectCatalog([Project("Alpha", parent)], []);

        var result = presenter.CreateView(catalog, BrowserState.Initial with { ProjectIndex = 1 });
        var row = result.Todos.Single(item => item.Todo is not null);

        row.Todo.Should().BeSameAs(child);
        row.TreePath.Should().BeEmpty();
    }

    [Fact]
    public void CreateView_applies_completed_visibility_before_filtering()
    {
        var catalog = new ProjectCatalog([Project("Alpha", Todo("Matching done", completed: true))], []);
        var state = BrowserState.Initial with { FilterText = "matching" };

        var hidden = presenter.CreateView(catalog, state);
        var shown = presenter.CreateView(catalog, state with { ShowCompleted = true });

        hidden.Todos.Where(row => row.Todo is not null).Should().BeEmpty();
        hidden.EmptyMessage.Should().Be("No todos match /matching");
        shown.Todos.Where(row => row.Todo is not null).Should().ContainSingle();
    }

    [Theory]
    [InlineData(TodoSortDirection.Ascending, "Task 2", "Task 10")]
    [InlineData(TodoSortDirection.Descending, "Task 10", "Task 2")]
    public void CreateView_sorts_names_naturally(
        TodoSortDirection direction,
        string first,
        string second)
    {
        var catalog = new ProjectCatalog(
            [Project("Alpha", Todo("Task 10") with { SourceLine = 1 }, Todo("Task 2") with { SourceLine = 2 })],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            Sort = new TodoSort(TodoSortProperty.Name, direction)
        };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal(first, second);
    }

    [Theory]
    [InlineData(TodoSortDirection.Ascending, "Early", "Late")]
    [InlineData(TodoSortDirection.Descending, "Late", "Early")]
    public void CreateView_sorts_scheduled_datetimes_and_keeps_unscheduled_todos_last(
        TodoSortDirection direction,
        string first,
        string second)
    {
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                Todo("Missing") with { SourceLine = 1 },
                Todo("Late") with
                {
                    SourceLine = 2,
                    Schedule = new TodoSchedule(new DateOnly(2026, 8, 1), new TimeOnly(9, 0))
                },
                Todo("Early") with
                {
                    SourceLine = 3,
                    Schedule = new TodoSchedule(new DateOnly(2026, 7, 1), new TimeOnly(9, 0))
                })],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            Sort = new TodoSort(TodoSortProperty.Schedule, direction)
        };

        var result = presenter.CreateView(catalog, state);
        var titles = result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title);

        titles.Should().Equal(first, second, "Missing");
    }

    [Theory]
    [InlineData(TodoSortDirection.Ascending, "Beta set", "Gamma set")]
    [InlineData(TodoSortDirection.Descending, "Gamma set", "Beta set")]
    public void CreateView_sorts_by_normalized_tag_sets_and_keeps_untagged_todos_last(
        TodoSortDirection direction,
        string first,
        string second)
    {
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                Todo("Beta set") with { SourceLine = 1, Tags = ["beta", "alpha", "ALPHA"] },
                Todo("Gamma set") with { SourceLine = 2, Tags = ["gamma", "alpha"] },
                Todo("None") with { SourceLine = 3 })],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            Sort = new TodoSort(TodoSortProperty.Tags, direction)
        };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal(first, second, "None");
    }

    [Theory]
    [InlineData(
        TodoSortDirection.Ascending,
        "Lowest,None,Low,Medium,High,Highest")]
    [InlineData(
        TodoSortDirection.Descending,
        "Highest,High,Medium,None,Low,Lowest")]
    public void CreateView_sorts_priorities_treating_unprioritized_todos_as_low(
        TodoSortDirection direction,
        string expectedOrder)
    {
        var catalog = new ProjectCatalog(
            [Project(
                "Alpha",
                Todo("None") with { SourceLine = 1 },
                Todo("High") with { SourceLine = 2, Priority = TodoPriority.High },
                Todo("Lowest") with { SourceLine = 3, Priority = TodoPriority.Lowest },
                Todo("Highest") with { SourceLine = 4, Priority = TodoPriority.Highest },
                Todo("Medium") with { SourceLine = 5, Priority = TodoPriority.Medium },
                Todo("Low") with { SourceLine = 6, Priority = TodoPriority.Low })],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            Sort = new TodoSort(TodoSortProperty.Priority, direction)
        };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal(expectedOrder.Split(','));
    }

    [Theory]
    [InlineData(TodoSortDirection.Ascending, "Two", "Ten")]
    [InlineData(TodoSortDirection.Descending, "Ten", "Two")]
    public void CreateView_sorts_all_project_groups_by_markdown_filename(
        TodoSortDirection direction,
        string first,
        string second)
    {
        var catalog = new ProjectCatalog(
            [
                new TodoProject("Ten", "/projects/work10.md", [Todo("Ten task")]),
                new TodoProject("Two", "/projects/work2.md", [Todo("Two task")])
            ],
            []);
        var state = BrowserState.Initial with
        {
            Sort = new TodoSort(TodoSortProperty.File, direction)
        };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Heading is not null).Select(row => row.Heading)
            .Should().Equal(first, second);
    }

    [Fact]
    public void CreateView_keeps_subtasks_attached_to_their_sorted_parent_block()
    {
        var child = Todo("A child") with { SourceLine = 2 };
        var parent = Todo("Z parent") with { SourceLine = 1, Subtasks = [child] };
        var sibling = Todo("M sibling") with { SourceLine = 3 };
        var catalog = new ProjectCatalog([Project("Alpha", parent, sibling)], []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            Sort = new TodoSort(TodoSortProperty.Name, TodoSortDirection.Ascending)
        };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("M sibling", "Z parent", "A child");
    }

    [Fact]
    public void CreateView_keeps_open_todos_before_completed_todos_when_sorting()
    {
        var catalog = new ProjectCatalog(
            [Project("Alpha", Todo("A completed", completed: true), Todo("Z open"))],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            ShowCompleted = true,
            Sort = new TodoSort(TodoSortProperty.Name, TodoSortDirection.Ascending)
        };

        var result = presenter.CreateView(catalog, state);

        result.Todos.Where(row => row.Todo is not null).Select(row => row.Todo!.Title)
            .Should().Equal("Z open", "A completed");
    }

    [Fact]
    public void CreateView_restores_a_pending_todo_selection_after_sorting()
    {
        var catalog = new ProjectCatalog(
            [Project("Alpha", Todo("Zulu") with { SourceLine = 1 }, Todo("Alpha") with { SourceLine = 2 })],
            []);
        var state = BrowserState.Initial with
        {
            ProjectIndex = 1,
            TodoIndex = 0,
            Sort = new TodoSort(TodoSortProperty.Name, TodoSortDirection.Ascending),
            PendingTodoSelection = new TodoIdentity("/Alpha.md", 1)
        };

        var result = presenter.CreateView(catalog, state);

        result.SelectedTodo!.Title.Should().Be("Zulu");
        result.State.TodoIndex.Should().Be(1);
        result.State.PendingTodoSelection.Should().BeNull();
    }

    private static SavedSidebarView TodayView(TodoSort? order = null)
    {
        SavedTodoQuery.TryParse("scheduled:t", out var query, out _).Should().BeTrue();
        return new SavedSidebarView("@today", query, order ?? TodoSort.Source);
    }

    private static TodoProject Project(string title, params TodoItem[] todos) => new(title, $"/{title}.md", [.. todos]);

    private static TodoItem ScheduledTodo(
        string title,
        DateOnly date,
        int hour,
        bool completed = false) =>
        Todo(title, completed) with
        {
            Schedule = new TodoSchedule(date, new TimeOnly(hour, 0))
        };

    private static TodoItem Todo(string title, bool completed = false) => new(
        1,
        completed,
        null,
        title,
        null,
        [],
        null,
        null,
        string.Empty,
        [],
        []);
}
