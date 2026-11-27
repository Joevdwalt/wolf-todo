using FluentAssertions;
using Spectre.Console;
using Spectre.Console.Rendering;
using Wolf.Controls.Rendering;

namespace Wolf.Controls.Tests.Rendering;

internal sealed class PlainContent(string value) : IRenderable
{
    public Measurement Measure(RenderOptions options, int maxWidth) => new(1, maxWidth);
    public IEnumerable<Segment> Render(RenderOptions options, int maxWidth) =>
        value.Split('\n').SelectMany((line, index) => index == 0
            ? [new Segment(line)]
            : new[] { Segment.LineBreak, new Segment(line) });
}
