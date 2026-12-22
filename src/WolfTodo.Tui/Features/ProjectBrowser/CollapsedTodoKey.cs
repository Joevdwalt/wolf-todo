namespace WolfTodo.Tui.Features.ProjectBrowser;

/// <summary>Identifies a collapsed todo by a hash of its title path, independent of its source line.</summary>
public sealed record CollapsedTodoKey(string ProjectPath, string Hash);
