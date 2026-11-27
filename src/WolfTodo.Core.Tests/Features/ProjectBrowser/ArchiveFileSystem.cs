using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;

namespace WolfTodo.Core.Tests.Features.ProjectBrowser;

internal sealed class ArchiveFileSystem(string path, string contents) : IProjectFileSystem
{
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal)
    {
        [path] = contents
    };

    public bool FailSourceWrites { get; init; }

    public bool FileExists(string candidate) => Files.ContainsKey(candidate);

    public string GetFullPath(string candidate) => candidate;

    public string ReadAllText(string candidate) => Files.TryGetValue(candidate, out var value)
        ? value
        : throw new FileNotFoundException();

    public void WriteAllTextAtomically(string candidate, string value)
    {
        if (FailSourceWrites && candidate == path)
        {
            throw new IOException("disk full");
        }

        Files[candidate] = value;
    }
}
