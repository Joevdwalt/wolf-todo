using WolfTodo.Tui.Features.TaskFocus;
using FluentAssertions;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

internal sealed class StubTerminal(ConsoleKeyInfo? key = null) : ITerminalUi
{
    public int ReadCount { get; private set; }
    public (int Width, int Height)? Dimensions { get; set; }
    public Action? OnRead { get; set; }
    public ConsoleKeyInfo? Key { get; set; } = key;
    public (int Width, int Height)? GetDimensions() => Dimensions;
    public ConsoleKeyInfo? ReadKey(TimeSpan timeout) { ReadCount++; OnRead?.Invoke(); return Key; }
    public ConsoleKeyInfo ReadKey() => Key!.Value;
    public void ShowSplashAndWaitForDismissal(string logo, TuiTheme theme) { }
    public void ShowBrowser(TabStripView tabs, BrowserView view, TuiKeyBindings keyBindings, TuiTheme theme) { }
    public void ShowPlanner(TabStripView tabs, PlannerView view, TuiKeyBindings keyBindings, TuiTheme theme) { }
    public void ShowFocusedTask(FocusedTaskView view, TuiKeyBindings keyBindings, TuiTheme theme) { }
    public void ShowStartupError(string message) { }
    public void SetCursorVisible(bool visible) { }
    public void SuspendForExternalProcess() { }
    public void ResumeAfterExternalProcess() { }
    public void RingBell() { }
}
