using WolfTodo.Tui.Features.Commands;
using WolfTodo.Tui.Features.TaskFocus;
using WolfTodo.Tui.Features.TaskLinks;
using WolfTodo.Tui.Features.Timing;
using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Tabs;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Tests.Features.ApplicationShell;

internal sealed class FakeTerminal(params ConsoleKeyInfo[] keys) : ITerminalUi
{
    private readonly Queue<ConsoleKeyInfo> keyQueue = new(keys);

    public List<TaskLinkPanelState> TaskLinkPanels { get; } = [];

    public void ShowTaskLinkPanel(TaskLinkPanelState panel, TuiTheme theme) => TaskLinkPanels.Add(panel);

    public List<BrowserView> BrowserViews { get; } = [];

    public List<PlannerView> PlannerViews { get; } = [];

    public List<FocusedTaskView> FocusedTaskViews { get; } = [];

    public List<TabStripView> TabViews { get; } = [];

    public List<TuiKeyBindings> KeyBindings { get; } = [];

    public List<TuiTheme> Themes { get; } = [];

    public string? StartupError { get; private set; }

    public bool SplashShown { get; private set; }

    public List<bool> CursorVisibility { get; } = [];

    public int ExternalSuspensions { get; private set; }

    public int ExternalResumptions { get; private set; }

    public int BellCount { get; private set; }

    public bool TimeoutNextTimedRead { get; set; }

    public int? TimeoutAtTimedRead { get; init; }

    public Action<TimeSpan>? OnTimedRead { get; init; }

    public int TimedReadCount { get; private set; }

    public ConsoleKeyInfo ReadKey() => keyQueue.Dequeue();

    public ConsoleKeyInfo? ReadKey(TimeSpan timeout)
    {
        TimedReadCount++;
        if (TimeoutNextTimedRead || TimedReadCount == TimeoutAtTimedRead)
        {
            TimeoutNextTimedRead = false;
            OnTimedRead?.Invoke(timeout);
            return null;
        }

        return keyQueue.Dequeue();
    }

    public void ShowBrowser(
        TabStripView tabs,
        BrowserView view,
        TuiKeyBindings keyBindings,
        TuiTheme theme)
    {
        TabViews.Add(tabs);
        BrowserViews.Add(view);
        KeyBindings.Add(keyBindings);
        Themes.Add(theme);
    }

    public void ShowPlanner(
        TabStripView tabs,
        PlannerView view,
        TuiKeyBindings keyBindings,
        TuiTheme theme)
    {
        TabViews.Add(tabs);
        PlannerViews.Add(view);
        KeyBindings.Add(keyBindings);
        Themes.Add(theme);
    }

    public void ShowFocusedTask(
        FocusedTaskView view,
        TuiKeyBindings keyBindings,
        TuiTheme theme)
    {
        FocusedTaskViews.Add(view);
        KeyBindings.Add(keyBindings);
        Themes.Add(theme);
    }

    public void RingBell() => BellCount++;

    public void ShowSplashAndWaitForDismissal(string logo, TuiTheme theme)
    {
        SplashShown = true;
        Themes.Add(theme);
        _ = keyQueue.Dequeue();
    }

    public void ShowStartupError(string message) => StartupError = message;

    public void SetCursorVisible(bool visible) => CursorVisibility.Add(visible);

    public void SuspendForExternalProcess() => ExternalSuspensions++;

    public void ResumeAfterExternalProcess() => ExternalResumptions++;
}
