using Wolf.Controls.TextBox;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.TaskFocus;

/// <summary>Captures the parent on opening so a reload while typing cannot redirect the write.</summary>
public sealed record AddSubtaskPromptState(
    TextBoxState Input,
    TodoIdentity ParentIdentity,
    TodoItem Parent,
    string? Error = null);
