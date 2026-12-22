using System.Text.Json;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Infrastructure.State;

internal sealed record PersistedApplicationState(
    string? SelectedProjectPath,
    TodoSort? Sort = null,
    JsonElement? CollapsedTodos = null);
