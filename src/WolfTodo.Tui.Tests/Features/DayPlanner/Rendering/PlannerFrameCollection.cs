using System.Collections.Immutable;
using FluentAssertions;
using Spectre.Console;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.DayPlanner;
using WolfTodo.Tui.Features.DayPlanner.Rendering;
using WolfTodo.Tui.Features.Tabs;
using WolfTodo.Tui.Rendering;

namespace WolfTodo.Tui.Tests.Features.DayPlanner.Rendering;

[CollectionDefinition("Planner frames", DisableParallelization = true)]
public sealed class PlannerFrameCollection;
