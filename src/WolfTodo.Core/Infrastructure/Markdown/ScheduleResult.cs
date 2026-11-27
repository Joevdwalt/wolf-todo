using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;
using WolfTodo.Core.Features.ProjectBrowser;

namespace WolfTodo.Core.Infrastructure.Markdown;

internal sealed record ScheduleResult(
    TodoSchedule? Schedule,
    string? TimeToken,
    string? DateToken,
    string? Error);
