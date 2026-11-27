using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;

namespace WolfTodo.Core.Tests.Infrastructure.Markdown;

internal sealed class ThrowingProjectFileSystem : IProjectFileSystem
{
    public bool FileExists(string path) => true;

    public string GetFullPath(string path) => "/canonical/work.md";

    public string ReadAllText(string path) => throw new IOException("access denied");
}
