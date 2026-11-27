using System.Collections.Immutable;
using FluentAssertions;
using Google.Apis.Calendar.v3.Data;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Infrastructure;
using WolfTodo.Tui.Infrastructure.Calendar;

namespace WolfTodo.Tui.Tests.Infrastructure;

internal sealed class FakeEventSourceFactory(IGoogleCalendarEventSource source)
    : IGoogleCalendarEventSourceFactory
{
    public int CreateCount { get; private set; }

    public Task<IGoogleCalendarEventSource> CreateAsync(
        string oauthClientFile,
        CancellationToken cancellationToken)
    {
        CreateCount++;
        return Task.FromResult(source);
    }
}
