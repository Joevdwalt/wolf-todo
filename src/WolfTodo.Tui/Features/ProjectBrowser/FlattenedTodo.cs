using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ProjectBrowser;

internal sealed record FlattenedTodo(TodoItem Todo, ImmutableArray<TodoTreeSegment> TreePath,
    bool HasChildren, bool IsCollapsed, bool IsHidden, int? ParentSourceLine);
