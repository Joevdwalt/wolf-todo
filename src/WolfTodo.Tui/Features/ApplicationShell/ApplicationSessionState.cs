using System.Collections.Immutable;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ApplicationShell;

public sealed record ApplicationSessionState(string? SelectedProjectPath, TodoSort Sort)
{
    public ImmutableHashSet<CollapsedTodoKey> CollapsedTodos { get; init; } = [];

    public static ApplicationSessionState Initial { get; } = new(null, TodoSort.Source);
}
