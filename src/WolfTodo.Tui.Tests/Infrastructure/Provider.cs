using FluentAssertions;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Infrastructure.Calendar;

namespace WolfTodo.Tui.Tests.Infrastructure;

internal sealed class Provider : IPlannerCalendarAgendaProvider
{
    public System.Collections.Concurrent.ConcurrentBag<DateOnly> Dates { get; } = [];
    public bool Fail { get; set; }
    public bool Empty { get; set; }

    public Task<PlannerCalendarAgenda> LoadAsync(GoogleCalendarConfiguration configuration, DateOnly date,
        CancellationToken cancellationToken)
    {
        Dates.Add(date);
        if (Fail) throw new IOException("Offline");
        return Task.FromResult(new PlannerCalendarAgenda([], Empty ? [] :
            [new PlannerCalendarMeeting("Meeting", new TimeOnly(9, 0), new TimeOnly(10, 0))],
            PlannerCalendarSyncState.Ready));
    }
}
