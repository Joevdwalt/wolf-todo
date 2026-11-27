using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;

namespace WolfTodo.Core.Tests.Features.ProjectBrowser;

internal sealed class FakeProjectFileSystem(
    IReadOnlyDictionary<string, string> files) : IProjectFileSystem
{
    public bool FileExists(string path) => files.ContainsKey(path);

    public string GetFullPath(string path) => path;

    public string ReadAllText(string path) => files[path];
}
