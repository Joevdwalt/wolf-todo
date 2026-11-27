using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ProjectBrowser;

internal sealed record VisibleTodo(TodoItem Todo, ImmutableArray<VisibleTodo> Children,
    bool DirectlyMatches, bool HasMatchingDescendant);
