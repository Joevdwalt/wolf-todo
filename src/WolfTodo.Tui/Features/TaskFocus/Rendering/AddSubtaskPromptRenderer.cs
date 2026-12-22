using Spectre.Console.Rendering;
using Wolf.Controls.TextBox;
using Wolf.Controls.TextPrompt;
using WolfTodo.Tui.Controls;
using WolfTodo.Tui.Features.Configuration;

namespace WolfTodo.Tui.Features.TaskFocus.Rendering;

public static class AddSubtaskPromptRenderer
{
    public static int Height => TextBox.Height + 2;

    public static IRenderable Render(AddSubtaskPromptState prompt, TuiTheme theme, int width)
    {
        const string actions = "Enter ADD · Esc CANCEL";
        return TextPrompt.Render(
            new TextPromptView(
                prompt.Input,
                prompt.Error is null ? actions : $"{prompt.Error} · {actions}",
                $"Under: {prompt.Parent.Title}",
                IsError: prompt.Error is not null,
                DimFooter: true),
            TuiControlAdapter.ToControlTheme(theme),
            new ControlConstraints(width, Height));
    }
}
