using System.Collections.Concurrent;
using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

internal sealed class CalendarProvider : IPlannerCalendarAgendaProvider
{
    public ConcurrentBag<DateOnly> Dates { get; } = [];

    public Task<PlannerCalendarAgenda> LoadAsync(GoogleCalendarConfiguration configuration, DateOnly date,
        CancellationToken cancellationToken)
    {
        Dates.Add(date);
        return Task.FromResult(new PlannerCalendarAgenda(
            [new PlannerCalendarAllDayItem($"All day {date:yyyy-MM-dd}", PlannerCalendarItemKind.Event)],
            [new PlannerCalendarMeeting($"Meeting {date:yyyy-MM-dd}", new TimeOnly(9, 0), new TimeOnly(10, 0))],
            PlannerCalendarSyncState.Ready));
    }
}
