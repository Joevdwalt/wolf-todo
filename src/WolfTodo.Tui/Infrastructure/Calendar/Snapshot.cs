using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Infrastructure.Calendar;

internal sealed record Snapshot(int Version, string Key, IReadOnlyDictionary<DateOnly, PlannerCalendarAgenda> Agendas);
