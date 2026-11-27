using FluentAssertions;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;

namespace WolfTodo.Tui.Tests.Features.DayPlanner;

internal sealed class FakeStore : IDayScheduleMarkdownFileStore
{
    public string Contents { get; set; } = string.Empty;

    public bool FileExists(string path) => Contents.Length > 0;

    public string ReadAllText(string path) => Contents;

    public void WriteAllTextAtomically(string path, string contents) => Contents = contents;
}
