using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;

namespace WolfTodo.Core.Tests.Infrastructure.Markdown;

internal sealed class FakeProjectFileSystem(
    string canonicalPath,
    IReadOnlyDictionary<string, string> files) : IProjectFileSystem
{
    public bool FileExists(string path) => files.ContainsKey(path);

    public string GetFullPath(string path) => canonicalPath;

    public string ReadAllText(string path) => files[path];
}
