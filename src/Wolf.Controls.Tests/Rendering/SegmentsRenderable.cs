using FluentAssertions;
using Spectre.Console;
using Spectre.Console.Rendering;
using Wolf.Controls.Rendering;

namespace Wolf.Controls.Tests.Rendering;

internal sealed class SegmentsRenderable(params Segment[] segments) : IRenderable
{
    public Measurement Measure(RenderOptions options, int maxWidth) => new(1, maxWidth);

    public IEnumerable<Segment> Render(RenderOptions options, int maxWidth) => segments;
}
