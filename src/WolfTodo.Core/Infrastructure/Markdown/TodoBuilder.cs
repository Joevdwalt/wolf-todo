using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Core.Infrastructure.Markdown;

internal sealed class TodoBuilder(TodoItem todo)
{
    public TodoItem Todo { get; set; } = todo;

    public int Indent { get; set; }

    public List<TodoBuilder> Subtasks { get; } = [];

    public TodoItem Build() => Todo with
    {
        Subtasks = [.. Subtasks.Select(subtask => subtask.Build())]
    };
}
