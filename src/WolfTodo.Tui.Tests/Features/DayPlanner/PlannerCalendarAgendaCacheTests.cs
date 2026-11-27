using FluentAssertions;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Tests.Features.DayPlanner;

public sealed class PlannerCalendarAgendaCacheTests
{
    private static readonly GoogleCalendarConfiguration Configuration =
        new(true, Path.GetFullPath("google-client.json"));

    [Fact]
    public async Task GetAgenda_returns_syncing_without_waiting_for_the_provider()
    {
        var provider = new BlockingProvider();
        var cache = new PlannerCalendarAgendaCache(provider);
        var date = new DateOnly(2026, 7, 20);

        var agenda = cache.GetAgenda(Configuration, date);

        agenda.SyncState.Should().Be(PlannerCalendarSyncState.Syncing);
        await Eventually(() => provider.Started);
        cache.IsRefreshing.Should().BeTrue();

        provider.Complete(date);
        await Eventually(() => cache.GetAgenda(Configuration, date).SyncState == PlannerCalendarSyncState.Ready);
    }

    [Fact]
    public async Task Refresh_deduplicates_a_day_but_allows_another_day_to_load()
    {
        var provider = new BlockingProvider();
        var cache = new PlannerCalendarAgendaCache(provider);
        var first = new DateOnly(2026, 7, 20);
        var second = first.AddDays(1);

        cache.Refresh(Configuration, first);
        cache.Refresh(Configuration, first);
        cache.Refresh(Configuration, second);

        await Eventually(() => provider.RequestCount == 2);
        provider.RequestedDates.Should().Contain([first, second]);

        provider.Complete(first);
        provider.Complete(second);
        await Eventually(() => !cache.IsRefreshing);
    }

    [Fact]
    public async Task Reset_discards_cached_agendas_and_loads_them_again()
    {
        var provider = new BlockingProvider();
        var cache = new PlannerCalendarAgendaCache(provider);
        var date = new DateOnly(2026, 7, 20);
        cache.Refresh(Configuration, date);
        await Eventually(() => provider.RequestCount == 1);
        provider.Complete(date);
        await Eventually(() => cache.GetAgenda(Configuration, date).SyncState == PlannerCalendarSyncState.Ready);

        cache.Reset();
        var result = cache.GetAgenda(Configuration, date);

        result.SyncState.Should().Be(PlannerCalendarSyncState.Syncing);
        await Eventually(() => provider.RequestCount == 2);
    }

    private static async Task Eventually(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(10);
        }

        condition().Should().BeTrue("the background calendar operation should complete");
    }
}
