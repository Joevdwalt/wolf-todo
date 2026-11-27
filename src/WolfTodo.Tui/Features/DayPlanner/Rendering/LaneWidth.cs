using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Features.DayPlanner.Rendering;

internal sealed class LaneWidth(string identity)
{
    public string Identity { get; } = identity;
    public int NormalWidth { get; set; }
    public int SelectedWidth { get; set; }
    public bool ReserveSelectionColumn { get; set; }
    public int Width => Math.Max(SelectedWidth,
        NormalWidth + (ReserveSelectionColumn ? 1 : 0));
}
