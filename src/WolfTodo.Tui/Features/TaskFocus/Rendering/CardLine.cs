using WolfTodo.Tui.Features.ApplicationShell.Rendering;
using WolfTodo.Tui.Features.Commands;
using WolfTodo.Tui.Features.Commands.Rendering;
using WolfTodo.Tui.Features.TaskFocus;
using WolfTodo.Tui.Features.Timing.Rendering;
using WolfTodo.Tui.Features.Timing;
using WolfTodo.Tui.Features.TodoEditing;
using Spectre.Console;
using Spectre.Console.Rendering;
using Wolf.Controls.MultilineTextBox;
using Wolf.Controls.Rendering;
using Wolf.Controls.SelectList;
using WolfTodo.Core.Features.ProjectBrowser;
using WolfTodo.Tui.Controls;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Features.ProjectBrowser.Rendering;
using WolfTodo.Tui.Rendering;

namespace WolfTodo.Tui.Features.TaskFocus.Rendering;

internal sealed record CardLine(IRenderable Renderable, TodoIdentity? ItemIdentity = null);
