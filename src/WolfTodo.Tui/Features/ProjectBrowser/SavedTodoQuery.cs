using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ProjectBrowser;

public sealed record SavedTodoQuery(string Source, ImmutableArray<SavedTodoQueryTerm> Terms)
{
    private static readonly DateOnly ValidationDate = new(2000, 1, 15);

    public bool Matches(
        TodoItem todo,
        string projectTitle,
        DateOnly today,
        bool hasScheduledAncestor = false) =>
        Terms.All(term => term.Matches(todo, projectTitle, today, hasScheduledAncestor));

    public static bool TryParse(string source, out SavedTodoQuery query, out string error)
    {
        var values = source.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (values.Length == 0)
        {
            query = null!;
            error = "query must contain at least one term";
            return false;
        }

        var terms = ImmutableArray.CreateBuilder<SavedTodoQueryTerm>();
        foreach (var value in values)
        {
            var separator = value.IndexOf(':');
            if (separator <= 0 || separator == value.Length - 1)
            {
                query = null!;
                error = $"term '{value}' must use field:value syntax";
                return false;
            }

            var field = value[..separator].ToLowerInvariant();
            var operand = value[(separator + 1)..];
            if (!SavedTodoQueryTerm.TryCreate(field, operand, ValidationDate, out var term, out error))
            {
                query = null!;
                return false;
            }

            terms.Add(term);
        }

        query = new SavedTodoQuery(source.Trim(), terms.ToImmutable());
        error = string.Empty;
        return true;
    }
}
