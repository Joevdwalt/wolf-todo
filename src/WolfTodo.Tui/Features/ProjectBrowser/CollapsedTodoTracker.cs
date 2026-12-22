using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ProjectBrowser;

/// <summary>Follows collapsed todos when their source lines change or the application restarts.</summary>
public static class CollapsedTodoTracker
{
    public static BrowserState Remap(BrowserState state, ProjectCatalog previous, ProjectCatalog current)
    {
        if (ReferenceEquals(previous, current) ||
            (state.CollapsedTodos.IsEmpty && state.ResultCollapsedTodos.IsEmpty))
        {
            return state;
        }

        var moved = new Dictionary<TodoIdentity, TodoIdentity>();
        foreach (var project in previous.Projects)
        {
            if (current.Projects.FirstOrDefault(candidate => candidate.Path == project.Path) is { } reloaded)
            {
                MatchSiblings(project.Path, project.Todos, reloaded.Todos, moved);
            }
        }

        return state with
        {
            CollapsedTodos = Follow(state.CollapsedTodos, moved),
            ResultCollapsedTodos = Follow(state.ResultCollapsedTodos, moved)
        };
    }

    public static ImmutableHashSet<CollapsedTodoKey> ToKeys(
        ImmutableHashSet<TodoIdentity> collapsed, ProjectCatalog catalog) =>
        collapsed.IsEmpty
            ? []
            : EnumerateKeys(catalog)
                .Where(entry => collapsed.Contains(entry.Identity))
                .Select(entry => entry.Key)
                .ToImmutableHashSet();

    public static ImmutableHashSet<TodoIdentity> Resolve(
        ImmutableHashSet<CollapsedTodoKey> keys, ProjectCatalog catalog) =>
        keys.IsEmpty
            ? []
            : EnumerateKeys(catalog)
                .Where(entry => keys.Contains(entry.Key))
                .Select(entry => entry.Identity)
                .ToImmutableHashSet();

    private static ImmutableHashSet<TodoIdentity> Follow(
        ImmutableHashSet<TodoIdentity> collapsed, Dictionary<TodoIdentity, TodoIdentity> moved) =>
        collapsed.Where(moved.ContainsKey).Select(identity => moved[identity]).ToImmutableHashSet();

    private static void MatchSiblings(
        string projectPath,
        IEnumerable<TodoItem> previous,
        IEnumerable<TodoItem> current,
        Dictionary<TodoIdentity, TodoIdentity> moved)
    {
        var unmatched = WithOccurrence(current).ToDictionary(
            entry => (entry.Todo.Title, entry.Occurrence), entry => entry.Todo);
        var renamed = new List<TodoItem>();
        foreach (var (todo, occurrence) in WithOccurrence(previous))
        {
            if (unmatched.Remove((todo.Title, occurrence), out var match)) Follow(todo, match);
            else renamed.Add(todo);
        }

        // Only a task that is new to this parent can be a renamed one, so a deleted
        // task never passes its state to a sibling that moved onto its line.
        var newByLine = unmatched.Values.ToDictionary(todo => todo.SourceLine);
        foreach (var todo in renamed)
        {
            if (newByLine.TryGetValue(todo.SourceLine, out var match)) Follow(todo, match);
        }

        void Follow(TodoItem from, TodoItem to)
        {
            moved[new TodoIdentity(projectPath, from.SourceLine)] = new TodoIdentity(projectPath, to.SourceLine);
            MatchSiblings(projectPath, from.Subtasks, to.Subtasks, moved);
        }
    }

    private static IEnumerable<(TodoIdentity Identity, CollapsedTodoKey Key)> EnumerateKeys(ProjectCatalog catalog) =>
        catalog.Projects.SelectMany(project => EnumerateKeys(project.Path, project.Todos, string.Empty));

    private static IEnumerable<(TodoIdentity Identity, CollapsedTodoKey Key)> EnumerateKeys(
        string projectPath, IEnumerable<TodoItem> siblings, string parentHash)
    {
        foreach (var (todo, occurrence) in WithOccurrence(siblings))
        {
            var input = $"{parentHash}\n{occurrence.ToString(CultureInfo.InvariantCulture)}\n{todo.Title}";
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
            yield return (new TodoIdentity(projectPath, todo.SourceLine), new CollapsedTodoKey(projectPath, hash));
            foreach (var child in EnumerateKeys(projectPath, todo.Subtasks, hash)) yield return child;
        }
    }

    private static IEnumerable<(TodoItem Todo, int Occurrence)> WithOccurrence(IEnumerable<TodoItem> siblings)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var todo in siblings)
        {
            var occurrence = counts.GetValueOrDefault(todo.Title);
            counts[todo.Title] = occurrence + 1;
            yield return (todo, occurrence);
        }
    }
}
