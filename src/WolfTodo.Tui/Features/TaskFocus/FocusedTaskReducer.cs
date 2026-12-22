using Wolf.Controls.TextBox;
using WolfTodo.Tui.Controls;
using WolfTodo.Tui.Features.TodoEditing;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;

namespace WolfTodo.Tui.Features.TaskFocus;

public sealed class FocusedTaskReducer(Func<DateOnly>? todayProvider = null)
{
    private readonly TodoEditorReducer editorReducer = new(todayProvider);

    public FocusedTaskTransition ReduceAction(
        FocusedTaskState state,
        FocusedTaskAction action,
        FocusedTaskView view) => action switch
    {
        FocusedTaskAction.Edit => Edit(state, view),
        FocusedTaskAction.AddSubtask => OpenSubtaskPrompt(state, view),
        FocusedTaskAction.EditExternal => Operate(state, view, FocusedTaskOperation.EditExternal),
        FocusedTaskAction.ToggleCompleted => Operate(state, view, FocusedTaskOperation.ToggleCompleted),
        FocusedTaskAction.JumpTop => Select(state, view, 0),
        FocusedTaskAction.JumpBottom => Select(state, view, view.Items.Length - 1),
        FocusedTaskAction.Exit => new(state, FocusedTaskOperation.Exit),
        _ => new(state)
    };

    public FocusedTaskTransition Reduce(
        FocusedTaskState state,
        ConsoleKeyInfo key,
        TuiKeyBindings bindings,
        FocusedTaskView view)
    {
        state = state with { Error = null, StatusMessage = null };
        if (state.SubtaskPrompt is not null)
        {
            return ReduceSubtaskPrompt(state, state.SubtaskPrompt, key);
        }

        if (state.Editor is not null)
        {
            var transition = editorReducer.Reduce(state.Editor, key, bindings, view.Projects);
            return new FocusedTaskTransition(
                state with
                {
                    Editor = transition.Operation == TodoEditorOperation.None ? transition.State : state.Editor
                },
                transition.Operation switch
                {
                    TodoEditorOperation.Update => FocusedTaskOperation.Update,
                    _ => FocusedTaskOperation.None
                },
                transition.Target,
                transition.Update,
                state.Editor.ExpectedTodo);
        }

        return ReduceBrowse(state, key, bindings, view);
    }

    private FocusedTaskTransition ReduceBrowse(
        FocusedTaskState state, ConsoleKeyInfo key, TuiKeyBindings bindings, FocusedTaskView view)
    {
        if (bindings.MatchesEditTodo(key) || bindings.MatchesEditTodoContent(key))
        {
            return Edit(state, view);
        }

        if (bindings.MatchesCreateTodo(key))
        {
            return OpenSubtaskPrompt(state, view);
        }

        if (bindings.MatchesEditTodoExternal(key))
        {
            return Operate(state, view, FocusedTaskOperation.EditExternal);
        }

        if (bindings.MatchesToggleTodo(key))
        {
            return Operate(state, view, FocusedTaskOperation.ToggleCompleted);
        }

        if (bindings.MatchesJumpTop(key)) return Select(state, view, 0);
        if (bindings.MatchesJumpBottom(key)) return Select(state, view, view.Items.Length - 1);
        if (bindings.MatchesMoveUp(key) || bindings.MatchesMoveDown(key))
        {
            var current = Array.FindIndex(view.Items.ToArray(), item => item.IsSelected);
            var offset = bindings.MatchesMoveUp(key) ? -1 : 1;
            return Select(state, view, Math.Clamp(current + offset, 0, view.Items.Length - 1));
        }

        return bindings.MatchesBack(key)
            ? new FocusedTaskTransition(state, FocusedTaskOperation.Exit)
            : new FocusedTaskTransition(state);
    }

    private FocusedTaskTransition Edit(FocusedTaskState state, FocusedTaskView view) => new(
        state with { Editor = editorReducer.EditEditor(view.SelectedItem.Todo, view.SelectedItem.Identity) });

    private static FocusedTaskTransition OpenSubtaskPrompt(FocusedTaskState state, FocusedTaskView view) => new(
        state with
        {
            SubtaskPrompt = new AddSubtaskPromptState(
                TextBoxState.Create("ADD SUBTASK", true, string.Empty, true),
                view.SelectedItem.Identity,
                view.SelectedItem.Todo)
        });

    private static FocusedTaskTransition ReduceSubtaskPrompt(
        FocusedTaskState state, AddSubtaskPromptState prompt, ConsoleKeyInfo key)
    {
        var transition = TuiControlAdapter.ReduceTextBox(prompt.Input, key);
        if (transition.Outcome == TextBoxOutcome.Cancelled)
        {
            return new FocusedTaskTransition(state with { SubtaskPrompt = null });
        }

        var title = (transition.State ?? prompt.Input).Text.Trim();
        var updated = prompt with { Input = transition.State ?? prompt.Input, Error = null };
        if (transition.Outcome != TextBoxOutcome.Accepted)
        {
            return new FocusedTaskTransition(state with { SubtaskPrompt = updated });
        }

        return title.Length == 0
            ? new FocusedTaskTransition(state with
            {
                SubtaskPrompt = updated with { Error = "Subtask title must not be empty." }
            })
            : new FocusedTaskTransition(
                state with { SubtaskPrompt = updated },
                FocusedTaskOperation.AddSubtask,
                prompt.ParentIdentity,
                ExpectedTodo: prompt.Parent,
                SubtaskTitle: title);
    }

    private static FocusedTaskTransition Operate(
        FocusedTaskState state,
        FocusedTaskView view,
        FocusedTaskOperation operation) => new(
        state,
        operation,
        view.SelectedItem.Identity,
        ExpectedTodo: view.SelectedItem.Todo);

    private static FocusedTaskTransition Select(
        FocusedTaskState state,
        FocusedTaskView view,
        int index) => new(state with { SelectedIdentity = view.Items[index].Identity });
}
