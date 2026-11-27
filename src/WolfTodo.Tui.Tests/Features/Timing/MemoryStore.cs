using WolfTodo.Tui.Features.Timing;
using FluentAssertions;
using WolfTodo.Tui.Features.ApplicationShell;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Tests.Features.Timing;

internal sealed class MemoryStore : IWeeklyTimeLogFileStore
{
    public Dictionary<string, string> Files { get; } = [];
    public bool FileExists(string path) => Files.ContainsKey(path);
    public string ReadAllText(string path) => Files[path];
    public void WriteAllTextAtomically(string path, string contents) => Files[path] = contents;
}
