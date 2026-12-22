using System.Collections.Immutable;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.ProjectBrowser;

public sealed record SavedTodoQueryTerm(
    SavedTodoQueryField Field,
    string Value,
    SavedTodoDateOperator DateOperator = SavedTodoDateOperator.Equal)
{
    private const string Unscheduled = "none";

    public bool Matches(
        TodoItem todo,
        string projectTitle,
        DateOnly today,
        bool hasScheduledAncestor = false) => Field switch
    {
        SavedTodoQueryField.Scheduled => MatchesScheduled(todo, today, hasScheduledAncestor),
        SavedTodoQueryField.Tag => todo.Tags.Any(tag => string.Equals(
            tag.TrimStart('#'), Value.TrimStart('#'), StringComparison.OrdinalIgnoreCase)),
        SavedTodoQueryField.Project => projectTitle.Contains(Value, StringComparison.OrdinalIgnoreCase),
        SavedTodoQueryField.Priority => MatchesPriority(todo.Priority),
        _ => MatchesText(todo)
    };

    internal static bool TryCreate(
        string field,
        string operand,
        DateOnly validationDate,
        out SavedTodoQueryTerm term,
        out string error)
    {
        if (!Enum.TryParse<SavedTodoQueryField>(field, true, out var parsedField))
        {
            term = null!;
            error = $"field '{field}' is not supported; use scheduled, tag, project, text, or priority";
            return false;
        }

        var dateOperator = SavedTodoDateOperator.Equal;
        if (parsedField == SavedTodoQueryField.Scheduled)
        {
            (dateOperator, operand) = ParseDateOperator(operand);
            if (IsUnscheduled(operand))
            {
                if (dateOperator != SavedTodoDateOperator.Equal)
                {
                    term = null!;
                    error = "scheduled value 'none' cannot be used with <, <=, >, or >=";
                    return false;
                }
            }
            else if (!DateExpression.TryParse(operand, validationDate, out _))
            {
                term = null!;
                error = $"scheduled value '{operand}' must be none, an ISO date, or a relative expression such as t, t-1, w+1, or mon";
                return false;
            }
        }
        else if (parsedField == SavedTodoQueryField.Priority &&
                 !Enum.TryParse<TodoPriority>(operand, true, out _))
        {
            term = null!;
            error = $"priority value '{operand}' must be lowest, low, medium, high, or highest";
            return false;
        }

        term = new SavedTodoQueryTerm(parsedField, operand, dateOperator);
        error = string.Empty;
        return true;
    }

    private bool MatchesScheduled(TodoItem todo, DateOnly today, bool hasScheduledAncestor)
    {
        if (IsUnscheduled(Value))
        {
            return todo.Schedule is null && !hasScheduledAncestor;
        }

        if (todo.Schedule is null || !DateExpression.TryParse(Value, today, out var target))
        {
            return false;
        }

        return DateOperator switch
        {
            SavedTodoDateOperator.Before => todo.Schedule.Date < target,
            SavedTodoDateOperator.BeforeOrEqual => todo.Schedule.Date <= target,
            SavedTodoDateOperator.After => todo.Schedule.Date > target,
            SavedTodoDateOperator.AfterOrEqual => todo.Schedule.Date >= target,
            _ => todo.Schedule.Date == target
        };
    }

    private static bool IsUnscheduled(string value) =>
        string.Equals(value, Unscheduled, StringComparison.OrdinalIgnoreCase);

    private bool MatchesPriority(TodoPriority? priority) =>
        Enum.TryParse<TodoPriority>(Value, true, out var expected) &&
        (priority ?? TodoPriority.Low) == expected;

    private bool MatchesText(TodoItem todo) =>
        Contains(todo.Title, Value) || Contains(todo.ExternalReference, Value) ||
        Contains(todo.SectionPath, Value) || todo.Tags.Any(tag => Contains(tag, Value));

    private static bool Contains(string? source, string value) =>
        source?.Contains(value, StringComparison.OrdinalIgnoreCase) == true;

    private static (SavedTodoDateOperator Operator, string Operand) ParseDateOperator(string operand)
    {
        if (operand.StartsWith("<=", StringComparison.Ordinal))
        {
            return (SavedTodoDateOperator.BeforeOrEqual, operand[2..]);
        }

        if (operand.StartsWith(">=", StringComparison.Ordinal))
        {
            return (SavedTodoDateOperator.AfterOrEqual, operand[2..]);
        }

        if (operand.StartsWith('<'))
        {
            return (SavedTodoDateOperator.Before, operand[1..]);
        }

        if (operand.StartsWith('>'))
        {
            return (SavedTodoDateOperator.After, operand[1..]);
        }

        return operand.StartsWith('=')
            ? (SavedTodoDateOperator.Equal, operand[1..])
            : (SavedTodoDateOperator.Equal, operand);
    }
}
