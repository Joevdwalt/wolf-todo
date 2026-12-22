using System.Collections.Immutable;
using FluentAssertions;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Core.Infrastructure.Markdown;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Tests.Features.ProjectBrowser;

public sealed class CollapsedTodoTrackerTests
{
    private const string Path = "/work.md";

    [Theory]
    [InlineData("- [ ] A\n  - [ ] C", "- [ ] New\n- [ ] A\n  - [ ] C", 1, 2)]
    [InlineData("- [ ] A\n  - [ ] C", "- [x] A\n  - [ ] C", 1, 1)]
    [InlineData("- [ ] A\n  - [ ] C", "- [ ] Renamed\n  - [ ] C", 1, 1)]
    [InlineData("- [ ] A\n  - [ ] C\n    - [ ] D", "- [ ] Renamed\n  - [ ] C\n    - [ ] D", 2, 2)]
    [InlineData("- [ ] A\n- [ ] A\n  - [ ] C", "- [ ] New\n- [ ] A\n- [ ] A\n  - [ ] C", 2, 3)]
    [InlineData("- [ ] A\n- [ ] B\n  - [ ] C", "- [ ] B\n  - [ ] C", 1, null)]
    [InlineData("- [ ] A\n- [ ] B\n  - [ ] C", "- [ ] B\n  - [ ] C", 2, 1)]
    public void Remap_follows_the_same_task(string before, string after, int line, int? expected)
    {
        var state = BrowserState.Initial with
        {
            CollapsedTodos = [new TodoIdentity(Path, line)],
            ResultCollapsedTodos = [new TodoIdentity(Path, line)],
            ResultCollapseContext = "context"
        };

        var result = CollapsedTodoTracker.Remap(state, Catalog((Path, before)), Catalog((Path, after)));

        ImmutableHashSet<TodoIdentity> identities = expected is { } value ? [new TodoIdentity(Path, value)] : [];
        result.CollapsedTodos.Should().BeEquivalentTo(identities);
        result.ResultCollapsedTodos.Should().BeEquivalentTo(identities);
        result.ResultCollapseContext.Should().Be("context");
    }

    [Fact]
    public void Keys_restore_only_the_same_task_in_the_same_project()
    {
        const string todos = "- [ ] A\n  - [ ] B\n    - [ ] C\n- [ ] B\n  - [ ] C";
        var keys = CollapsedTodoTracker.ToKeys(
            [new TodoIdentity(Path, 2), new TodoIdentity(Path, 99)], Catalog((Path, todos), ("/home.md", todos)));

        keys.Should().ContainSingle().Which.ProjectPath.Should().Be(Path);
        CollapsedTodoTracker.Resolve(keys, Catalog((Path, "- [ ] New\n" + todos), ("/home.md", todos)))
            .Should().ContainSingle().Which.Should().Be(new TodoIdentity(Path, 3));
        CollapsedTodoTracker.Resolve(keys, Catalog(("/home.md", todos))).Should().BeEmpty();
    }

    private static ProjectCatalog Catalog(params (string Path, string Markdown)[] projects) =>
        new([.. projects.Select(project => new MarkdownTodoProjectReader().Parse(project.Path, project.Markdown).Project!)], []);
}
