using System.Collections.Immutable;
using FluentAssertions;
using Google.Apis.Calendar.v3.Data;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Infrastructure;
using WolfTodo.Tui.Infrastructure.Calendar;

namespace WolfTodo.Tui.Tests.Infrastructure;

internal sealed class FakeEventSource(
    IReadOnlyDictionary<string, ImmutableArray<Event>> events,
    string? failingCalendar = null,
    bool cancel = false) : IGoogleCalendarEventSource
{
    public List<string> RequestedCalendars { get; } = [];

    public bool IsDisposed { get; private set; }

    public Task<ImmutableArray<Event>> LoadEventsAsync(
        string calendarId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        RequestedCalendars.Add(calendarId);
        if (calendarId == failingCalendar)
        {
            return cancel
                ? Task.FromException<ImmutableArray<Event>>(new OperationCanceledException())
                : Task.FromException<ImmutableArray<Event>>(new InvalidOperationException("Unavailable"));
        }

        return Task.FromResult(events.TryGetValue(calendarId, out var found) ? found : []);
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}
