using FluentAssertions;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Tests.Features.DayPlanner;

internal sealed class BlockingProvider : IPlannerCalendarAgendaProvider
{
    private readonly Dictionary<DateOnly, TaskCompletionSource<PlannerCalendarAgenda>> pending = [];
    private readonly object gate = new();

    public bool Started { get; private set; }

    public List<DateOnly> RequestedDates { get; } = [];

    public int RequestCount
    {
        get
        {
            lock (gate)
            {
                return RequestedDates.Count;
            }
        }
    }

    public Task<PlannerCalendarAgenda> LoadAsync(
        GoogleCalendarConfiguration configuration,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        lock (gate)
        {
            Started = true;
            RequestedDates.Add(date);
            var completion = new TaskCompletionSource<PlannerCalendarAgenda>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            pending[date] = completion;
            return completion.Task;
        }
    }

    public void Complete(DateOnly date)
    {
        lock (gate)
        {
            pending[date].SetResult(new PlannerCalendarAgenda(
                [], [], PlannerCalendarSyncState.Ready));
        }
    }
}
