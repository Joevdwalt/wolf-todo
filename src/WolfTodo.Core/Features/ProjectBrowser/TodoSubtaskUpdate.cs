using System.Collections.Immutable;

namespace WolfTodo.Core.Features.ProjectBrowser;

public sealed record TodoSubtaskUpdate(int? SourceLine, string Title, bool IsCompleted);
