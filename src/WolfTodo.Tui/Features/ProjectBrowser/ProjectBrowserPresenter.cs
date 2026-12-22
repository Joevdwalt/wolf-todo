using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ProjectBrowser;

public sealed class ProjectBrowserPresenter(Func<DateOnly>? todayProvider = null)
{
    private readonly Func<DateOnly> todayProvider = todayProvider ??
        (() => DateOnly.FromDateTime(DateTime.Today));

    public BrowserView CreateView(
        ProjectCatalog catalog,
        BrowserState state,
        ImmutableArray<SavedSidebarView> sidebarItems = default)
    {
        sidebarItems = sidebarItems.IsDefault ? [] : sidebarItems;
        var today = todayProvider();
        var filter = EffectiveFilter(state);
        var projectRows = BuildProjectRows(catalog, state, today, sidebarItems);
        var selectedProjectIndex = Math.Clamp(state.ProjectIndex, 0, Math.Max(0, projectRows.Length - 1));
        var selectedProject = projectRows[selectedProjectIndex];
        var (todoRows, expandableTodos, ancestors) = BuildTodoRows(catalog, selectedProject, state, today);
        var selectableTodos = todoRows.Where(row => row.Todo is not null).ToArray();
        var selectedTodoIndex = TodoSelectionResolver.ResolveIndex(selectableTodos, state, ancestors);
        var selectedTodo = selectableTodos.Length == 0 ? null : selectableTodos[selectedTodoIndex].Todo;
        var markedRows = todoRows
            .Select(row => row.Todo is null
                ? row
                : row with
                {
                    IsSelected = ReferenceEquals(row.Todo, selectedTodo),
                    IsMarked = row.Identity is not null && state.MarkedTodos.Contains(row.Identity)
                })
            .ToImmutableArray();

        var emptyMessage = catalog.Projects.Length == 0
            ? "No projects found"
            : filter.Length > 0
                ? $"No todos match /{filter}"
            : selectedProject.Kind == ProjectRowKind.SavedQuery
                ? state.ShowCompleted
                    ? $"No todos match {selectedProject.Title}"
                    : HasCompletedTodos(selectedProject, catalog, today)
                        ? $"No active todos match {selectedProject.Title} — use :completed to show completed todos"
                        : $"No active todos match {selectedProject.Title}"
            : state.ShowCompleted
                ? "No todos in this view"
                : HasCompletedTodos(selectedProject, catalog, today)
                    ? "No active todos — use :completed to show completed todos"
                    : "No active todos";

        return new BrowserView(
            state with
            {
                ProjectIndex = selectedProjectIndex,
                TodoIndex = selectedTodoIndex,
                PendingTodoSelection = null
            },
            projectRows,
            markedRows,
            selectedTodo,
            selectedProject.Title,
            selectedProject.Project?.Path ?? selectedProject.Error?.Path,
            selectedProject.Error?.Message,
            emptyMessage)
        {
            ExpandableTodos = expandableTodos
        };
    }

    private static ImmutableArray<ProjectRow> BuildProjectRows(
        ProjectCatalog catalog,
        BrowserState state,
        DateOnly today,
        ImmutableArray<SavedSidebarView> sidebarItems)
    {
        var rows = new List<ProjectRow>
        {
            new(
                "All",
                catalog.Projects.Sum(project => CountActive(project.Todos)),
                null,
                null,
                state.ProjectIndex == 0,
                ProjectRowKind.All)
        };

        rows.AddRange(sidebarItems.Select((item, index) => new ProjectRow(
            item.Title,
            CountActive(catalog, item, today),
            null,
            null,
            state.ProjectIndex == index + 1,
            ProjectRowKind.SavedQuery,
            item)));

        rows.AddRange(catalog.Projects.Select((project, index) => new ProjectRow(
            project.Title,
            CountActive(project.Todos),
            project,
            null,
            state.ProjectIndex == index + sidebarItems.Length + 1,
            ProjectRowKind.Project)));

        rows.AddRange(catalog.Errors.Select((error, index) => new ProjectRow(
            error.DisplayName,
            0,
            null,
            error,
            state.ProjectIndex == catalog.Projects.Length + sidebarItems.Length + index + 1,
            ProjectRowKind.Error)));

        return [.. rows];
    }

    private static (ImmutableArray<TodoRow> Rows, ImmutableHashSet<TodoIdentity> Expandable,
        Dictionary<TodoIdentity, TodoIdentity> Ancestors) BuildTodoRows(
        ProjectCatalog catalog,
        ProjectRow selectedProject,
        BrowserState state,
        DateOnly today)
    {
        if (selectedProject.Error is not null)
        {
            return ([], [], new Dictionary<TodoIdentity, TodoIdentity>());
        }

        var sort = selectedProject.SavedView?.Order ?? state.Sort;
        var projects = selectedProject.Project is null
            ? OrderProjects(catalog.Projects, sort)
            : [selectedProject.Project];
        var rows = ImmutableArray.CreateBuilder<TodoRow>();
        var expandable = ImmutableHashSet.CreateBuilder<TodoIdentity>();
        var ancestors = new Dictionary<TodoIdentity, TodoIdentity>();
        var filter = EffectiveFilter(state);

        foreach (var project in projects)
        {
            var sourceTodos = Flatten(project.Todos, TodoSort.Source).ToArray();
            var sectionPaths = sourceTodos
                .Select(item => item.Todo.SectionPath)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var visibleForest = BuildVisibleForest(
                project.Todos,
                sort,
                state.ShowCompleted,
                filter,
                today,
                selectedProject.SavedView,
                project.Title);
            var context = ResultContext(state, selectedProject);
            var collapsed = context is null ? state.CollapsedTodos :
                context == state.ResultCollapseContext ? state.ResultCollapsedTodos : [];
            var visibleTodos = FlattenVisible(visibleForest, project.Path, collapsed)
                .ToArray();
            foreach (var item in visibleTodos)
            {
                var identity = new TodoIdentity(project.Path, item.Todo.SourceLine);
                if (item.HasChildren) expandable.Add(identity);
                if (item.ParentSourceLine is { } parentLine)
                    ancestors[identity] = new TodoIdentity(project.Path, parentLine);
            }
            var displayedTodos = visibleTodos.Where(item => !item.IsHidden).ToArray();

            if ((filter.Length > 0 || selectedProject.Kind == ProjectRowKind.SavedQuery) &&
                displayedTodos.Length == 0)
            {
                continue;
            }

            if (selectedProject.Project is null)
            {
                rows.Add(new TodoRow(project.Title, null, [], false));
            }

            foreach (var sectionPath in sectionPaths)
            {
                var section = displayedTodos
                    .Where(item => item.Todo.SectionPath == sectionPath)
                    .ToArray();
                if (section.Length == 0)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(sectionPath))
                {
                    rows.Add(new TodoRow(sectionPath, null, [], false));
                }

                foreach (var item in section)
                {
                    rows.Add(new TodoRow(
                        null,
                        item.Todo,
                        item.TreePath,
                        false,
                        new TodoIdentity(project.Path, item.Todo.SourceLine))
                    {
                        ProjectTitle = project.Title,
                        HasVisibleChildren = item.HasChildren,
                        IsCollapsed = item.IsCollapsed
                    });
                }
            }
        }

        return (rows.ToImmutable(), expandable.ToImmutable(), ancestors);
    }

    private static string EffectiveFilter(BrowserState state) =>
        (state.IsFilterMode ? state.FilterDraft : state.FilterText).Trim();

    private static bool MatchesFilter(TodoItem todo, string filter)
    {
        if (filter.Length == 0)
        {
            return true;
        }

        return Contains(todo.Title, filter)
            || Contains(todo.ExternalReference, filter)
            || Contains(todo.SectionPath, filter)
            || (todo.Schedule is not null &&
                (Contains(todo.Schedule.Date.ToString("yyyy-MM-dd"), filter) ||
                 Contains(todo.Schedule.Time?.ToString("HH:mm"), filter) ||
                 Contains(todo.Schedule.Time is null
                     ? todo.Schedule.Date.ToString("yyyy-MM-dd")
                     : $"{todo.Schedule.Date:yyyy-MM-dd} {todo.Schedule.Time:HH:mm}", filter)))
            || todo.Tags.Any(tag => Contains(tag, filter) || Contains($"#{tag}", filter));
    }

    private static bool Contains(string? value, string filter) =>
        value?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true;

    private static ImmutableArray<VisibleTodo> BuildVisibleForest(
        IEnumerable<TodoItem> todos,
        TodoSort sort,
        bool showCompleted,
        string filter,
        DateOnly today,
        SavedSidebarView? savedView,
        string projectTitle,
        bool searchMatchInAncestor = false,
        bool savedViewMatchInAncestor = false,
        bool hasScheduledAncestor = false)
    {
        var visible = ImmutableArray.CreateBuilder<VisibleTodo>();

        foreach (var todo in OrderTodos(todos, sort))
        {
            var isVisibleByCompletion = showCompleted || !todo.IsCompleted;
            var matchesSavedView = savedView is null ||
                savedView.Query.Matches(todo, projectTitle, today, hasScheduledAncestor);
            var isEligibleInView = matchesSavedView || savedViewMatchInAncestor;
            var matchesFilter = filter.Length == 0 || MatchesFilter(todo, filter);
            var expandsSearchMatch = searchMatchInAncestor ||
                (isVisibleByCompletion && isEligibleInView && matchesFilter);
            var expandsSavedViewMatch = savedViewMatchInAncestor ||
                (savedView is not null && isVisibleByCompletion && matchesSavedView);
            var children = BuildVisibleForest(
                todo.Subtasks,
                sort,
                showCompleted,
                filter,
                today,
                savedView,
                projectTitle,
                expandsSearchMatch,
                expandsSavedViewMatch,
                hasScheduledAncestor || todo.Schedule is not null);
            if (!isVisibleByCompletion)
            {
                visible.AddRange(children);
                continue;
            }

            if ((isEligibleInView && (matchesFilter || searchMatchInAncestor)) || children.Length > 0)
            {
                var directlyMatches =
                    (filter.Length > 0 && isEligibleInView && matchesFilter) ||
                    (savedView is not null && matchesSavedView);
                visible.Add(new VisibleTodo(todo, children, directlyMatches,
                    children.Any(child => child.DirectlyMatches || child.HasMatchingDescendant)));
            }
        }

        return visible.ToImmutable();
    }

    internal static string? ResultContext(BrowserState state, ProjectRow project)
    {
        var filter = EffectiveFilter(state);
        return filter.Length == 0 && project.Kind != ProjectRowKind.SavedQuery
            ? null : $"{state.ProjectIndex}:{project.Title}:{filter}";
    }

    private static IEnumerable<FlattenedTodo> FlattenVisible(
        ImmutableArray<VisibleTodo> todos,
        string projectPath,
        ImmutableHashSet<TodoIdentity> collapsed,
        bool hidden = false,
        int? parentSourceLine = null,
        ImmutableArray<TodoTreeSegment> parentPath = default)
    {
        for (var index = 0; index < todos.Length; index++)
        {
            var item = todos[index];
            var identity = new TodoIdentity(projectPath, item.Todo.SourceLine);
            var isCollapsed = collapsed.Contains(identity);
            yield return new FlattenedTodo(item.Todo, parentPath.IsDefault ? [] : parentPath,
                item.Children.Length > 0, isCollapsed, hidden, parentSourceLine);

            var childParentPath = parentPath.IsDefault ? [] : parentPath;
            for (var childIndex = 0; childIndex < item.Children.Length; childIndex++)
            {
                var childPath = childParentPath.Add(
                    childIndex == item.Children.Length - 1
                        ? TodoTreeSegment.LastSibling
                        : TodoTreeSegment.HasFollowingSibling);
                foreach (var child in FlattenVisible([item.Children[childIndex]], projectPath,
                             collapsed, hidden || isCollapsed, item.Todo.SourceLine, childPath))
                {
                    yield return child;
                }
            }
        }
    }

    private static IEnumerable<(TodoItem Todo, int Depth)> Flatten(
        IEnumerable<TodoItem> todos,
        TodoSort sort,
        int depth = 0)
    {
        foreach (var todo in OrderTodos(todos, sort))
        {
            yield return (todo, depth);

            foreach (var subtask in Flatten(todo.Subtasks, sort, depth + 1))
            {
                yield return subtask;
            }
        }
    }

    private static IEnumerable<TodoProject> OrderProjects(
        IEnumerable<TodoProject> projects,
        TodoSort sort)
    {
        if (sort.Property != TodoSortProperty.File)
        {
            return projects;
        }

        var direction = sort.Direction == TodoSortDirection.Ascending ? 1 : -1;
        return projects.OrderBy(
            project => project,
            Comparer<TodoProject>.Create((left, right) =>
            {
                var filename = NaturalStringComparer.Instance.Compare(
                    Path.GetFileName(left.Path),
                    Path.GetFileName(right.Path));
                var result = filename != 0
                    ? filename
                    : StringComparer.OrdinalIgnoreCase.Compare(left.Path, right.Path);
                return result * direction;
            }));
    }

    private static IEnumerable<TodoItem> OrderTodos(IEnumerable<TodoItem> todos, TodoSort sort)
    {
        return todos.OrderBy(
            todo => todo,
            Comparer<TodoItem>.Create((left, right) => CompareTodos(left, right, sort)));
    }

    private static int CompareTodos(TodoItem left, TodoItem right, TodoSort sort)
    {
        var completion = left.IsCompleted.CompareTo(right.IsCompleted);
        if (completion != 0)
        {
            return completion;
        }

        var direction = sort.Direction == TodoSortDirection.Ascending ? 1 : -1;
        return sort.Property switch
        {
            TodoSortProperty.Name => NaturalStringComparer.Instance.Compare(left.Title, right.Title) * direction,
            TodoSortProperty.Schedule => CompareOptionalSchedules(left.Schedule, right.Schedule, direction),
            TodoSortProperty.Tags => CompareOptionalText(TagSortValue(left), TagSortValue(right), direction),
            TodoSortProperty.Priority => CompareOptionalPriorities(left.Priority, right.Priority, direction),
            _ => 0
        };
    }

    private static int CompareOptionalPriorities(
        TodoPriority? left,
        TodoPriority? right,
        int direction) =>
        (left ?? TodoPriority.Low).CompareTo(right ?? TodoPriority.Low) * direction;

    private static int CompareOptionalSchedules(TodoSchedule? left, TodoSchedule? right, int direction)
    {
        if (left is null || right is null)
        {
            return left is null == right is null ? 0 : left is null ? 1 : -1;
        }

        var date = left.Date.CompareTo(right.Date);
        var time = left.Time is null || right.Time is null
            ? left.Time is null == right.Time is null ? 0 : left.Time is null ? -1 : 1
            : left.Time.Value.CompareTo(right.Time.Value);
        return (date != 0 ? date : time) * direction;
    }

    private static int CompareOptionalText(string? left, string? right, int direction)
    {
        if (left is null || right is null)
        {
            return left is null == right is null ? 0 : left is null ? 1 : -1;
        }

        return NaturalStringComparer.Instance.Compare(left, right) * direction;
    }

    private static string? TagSortValue(TodoItem todo)
    {
        if (todo.Tags.Length == 0)
        {
            return null;
        }

        return string.Join(
            '\u001F',
            todo.Tags
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(tag => tag, NaturalStringComparer.Instance));
    }

    private static int CountActive(IEnumerable<TodoItem> todos) =>
        Flatten(todos, TodoSort.Source).Count(item => !item.Todo.IsCompleted);

    private static int CountActive(ProjectCatalog catalog, SavedSidebarView view, DateOnly today) =>
        catalog.Projects.Sum(project =>
            DirectMatches(project.Todos, view.Query, project.Title, today).Count(todo => !todo.IsCompleted));

    private static IEnumerable<TodoItem> DirectMatches(
        IEnumerable<TodoItem> todos,
        SavedTodoQuery query,
        string projectTitle,
        DateOnly today,
        bool hasScheduledAncestor = false)
    {
        foreach (var todo in todos)
        {
            if (query.Matches(todo, projectTitle, today, hasScheduledAncestor))
            {
                yield return todo;
            }

            foreach (var match in DirectMatches(
                         todo.Subtasks, query, projectTitle, today,
                         hasScheduledAncestor || todo.Schedule is not null))
            {
                yield return match;
            }
        }
    }

    private static bool HasCompletedTodos(
        ProjectRow selectedProject,
        ProjectCatalog catalog,
        DateOnly today)
    {
        var projects = selectedProject.Project is null
            ? catalog.Projects
            : [selectedProject.Project];

        return projects.Any(project => selectedProject.SavedView is { } view
            ? DirectMatches(project.Todos, view.Query, project.Title, today).Any(todo => todo.IsCompleted)
            : Flatten(project.Todos, TodoSort.Source).Any(item => item.Todo.IsCompleted));
    }
}
