using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Tests.Features.ProjectBrowser;

public sealed class SavedTodoQueryTests
{
    private static readonly DateOnly Today = new(2026, 7, 22);

    [Theory]
    [InlineData("scheduled:t-1", 2026, 7, 21, true)]
    [InlineData("scheduled:<t", 2026, 7, 21, true)]
    [InlineData("scheduled:<t", 2026, 7, 22, false)]
    [InlineData("scheduled:>=t", 2026, 7, 23, true)]
    public void Matches_supports_relative_scheduled_date_comparisons(
        string source,
        int year,
        int month,
        int day,
        bool expected)
    {
        SavedTodoQuery.TryParse(source, out var query, out _).Should().BeTrue();
        var todo = Todo("Task") with { Schedule = new TodoSchedule(new DateOnly(year, month, day)) };

        query.Matches(todo, "Work", Today).Should().Be(expected);
    }

    [Fact]
    public void Matches_combines_fields_with_and_semantics()
    {
        SavedTodoQuery.TryParse("scheduled:t-1 tag:work project:client priority:high", out var query, out _)
            .Should().BeTrue();
        var todo = Todo("Task") with
        {
            Schedule = new TodoSchedule(Today.AddDays(-1)),
            Tags = ["work"],
            Priority = TodoPriority.High
        };

        query.Matches(todo, "Client Alpha", Today).Should().BeTrue();
        query.Matches(todo, "Personal", Today).Should().BeFalse();
    }

    [Fact]
    public void Matches_accepts_weekday_scheduled_date_expressions()
    {
        SavedTodoQuery.TryParse("scheduled:mon", out var query, out _).Should().BeTrue();
        var tuesday = new DateOnly(2026, 7, 28);
        var todo = Todo("Task") with { Schedule = new TodoSchedule(new DateOnly(2026, 8, 3)) };

        query.Matches(todo, "Work", tuesday).Should().BeTrue();
    }

    [Theory]
    [InlineData("priority:low", true)]
    [InlineData("priority:medium", false)]
    public void Matches_treats_missing_priority_as_low(string source, bool expected)
    {
        SavedTodoQuery.TryParse(source, out var query, out _).Should().BeTrue();

        query.Matches(Todo("Task"), "Work", Today).Should().Be(expected);
    }

    [Theory]
    [InlineData("scheduled:none")]
    [InlineData("scheduled:NONE")]
    [InlineData("scheduled:=none")]
    public void Matches_finds_todos_without_an_own_or_inherited_schedule(string source)
    {
        SavedTodoQuery.TryParse(source, out var query, out _).Should().BeTrue();
        var undated = Todo("Task");

        query.Matches(undated, "Work", Today).Should().BeTrue();
        query.Matches(undated, "Work", Today, hasScheduledAncestor: true).Should().BeFalse();
        query.Matches(undated with { Schedule = new TodoSchedule(Today) }, "Work", Today).Should().BeFalse();
    }

    [Fact]
    public void Matches_combines_unscheduled_with_other_terms()
    {
        SavedTodoQuery.TryParse("scheduled:none tag:work", out var query, out _).Should().BeTrue();

        query.Matches(Todo("Task") with { Tags = ["work"] }, "Work", Today).Should().BeTrue();
        query.Matches(Todo("Task"), "Work", Today).Should().BeFalse();
    }

    [Theory]
    [InlineData("scheduled:<none")]
    [InlineData("scheduled:<=none")]
    [InlineData("scheduled:>none")]
    [InlineData("scheduled:>=none")]
    public void TryParse_rejects_range_operators_for_unscheduled(string source)
    {
        SavedTodoQuery.TryParse(source, out _, out var error).Should().BeFalse();
        error.Should().Contain("'none' cannot be used with");
    }

    [Theory]
    [InlineData("")]
    [InlineData("yesterday")]
    [InlineData("due:t-1")]
    [InlineData("scheduled:tomorrow")]
    [InlineData("priority:urgent")]
    public void TryParse_rejects_invalid_queries(string source)
    {
        SavedTodoQuery.TryParse(source, out _, out var error).Should().BeFalse();
        error.Should().NotBeNullOrWhiteSpace();
    }

    private static TodoItem Todo(string title) =>
        new(1, false, null, title, null, [], null, null, string.Empty, [], []);
}
