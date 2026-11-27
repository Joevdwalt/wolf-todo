using System.Collections.Immutable;
using FluentAssertions;
using Google.Apis.Calendar.v3.Data;
using WolfTodo.Tui.Infrastructure;
using WolfTodo.Tui.Infrastructure.Calendar;

namespace WolfTodo.Tui.Tests.Infrastructure;

internal sealed class FactoryTestEventSource : IGoogleCalendarEventSource
{
    public Task<ImmutableArray<Event>> LoadEventsAsync(
        string calendarId,
        DateOnly date,
        CancellationToken cancellationToken) => Task.FromResult(ImmutableArray<Event>.Empty);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
