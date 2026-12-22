using FluentAssertions;
using Spectre.Console;
using WolfTodo.Tui.Features.Configuration;
using WolfTodo.Tui.Features.ProjectBrowser;
using WolfTodo.Tui.Infrastructure;
using WolfTodo.Tui.Infrastructure.Configuration;

namespace WolfTodo.Tui.Tests.Infrastructure;

public sealed class TomlApplicationConfigurationLoaderTests
{
    [Fact]
    public void Load_returns_directories_and_quit_command()
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":quit"
            """);

        var result = loader.Load();

        result.ProjectFiles.Should().Equal(path);
        result.QuitCommand.Should().Be(":quit");
        result.KeyBindings.ToggleCompletedCommand.Should().Be(":completed");
        result.KeyBindings.HelpCommand.Should().Be(":help");
        result.KeyBindings.MatchesCommandPalette(Key('?')).Should().BeTrue();
        result.KeyBindings.MatchesEditTodoContent(Key('E')).Should().BeTrue();
        result.KeyBindings.MatchesEditTodoExternal(Key(ConsoleKey.E, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesToggleDetails(Key('v')).Should().BeTrue();
        result.KeyBindings.MatchesRollProjectToday(Key('R')).Should().BeTrue();
        result.KeyBindings.MatchesMoveDown(Key('j')).Should().BeTrue();
        result.KeyBindings.MatchesMoveUp(Key(ConsoleKey.UpArrow)).Should().BeTrue();
        result.KeyBindings.MatchesJumpTop(Key('g')).Should().BeTrue();
        result.KeyBindings.MatchesJumpBottom(Key('G')).Should().BeTrue();
        result.KeyBindings.MatchesSortMode(Key('t')).Should().BeTrue();
        result.KeyBindings.MatchesTabNext(Key('L')).Should().BeTrue();
        result.KeyBindings.MatchesTabPrevious(Key('H')).Should().BeTrue();
        result.KeyBindings.MatchesPlannerRefreshCalendar(Key('r')).Should().BeTrue();
        result.KeyBindings.MatchesPlannerExportSchedule(Key('x')).Should().BeTrue();
        result.KeyBindings.MatchesFocusTask(Key('f')).Should().BeTrue();
        result.KeyBindings.MatchesToggleSubtasks(Key('c')).Should().BeTrue();
        result.KeyBindings.MatchesToggleAllSubtasks(Key('C')).Should().BeTrue();
        result.Theme.Should().Be(TuiThemes.Wolf);
        result.GoogleCalendar.Should().Be(GoogleCalendarConfiguration.Disabled);
        result.Planner.Should().Be(PlannerConfiguration.Default);
    }

    [Fact]
    public void Load_reads_the_planner_default_duration()
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [planner]
            default_duration_minutes = 45
            """);

        loader.Load().Planner.DefaultDurationMinutes.Should().Be(45);
    }

    [Fact]
    public void Load_reads_pomodoro_duration_and_bell_configuration()
    {
        var path = Path.GetFullPath("todo.md");
        var notes = Path.GetFullPath("time-logs");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [timer]
            notes_directory = "{{notes}}"
            pomodoro_minutes = 40
            bell = false
            """);

        loader.Load().Timer.Should().Be(new TimerConfiguration(notes, 40, false));
    }

    [Theory]
    [InlineData("pomodoro_minutes = 0", "*pomodoro_minutes*1 through 180*")]
    [InlineData("pomodoro_minutes = 181", "*pomodoro_minutes*1 through 180*")]
    [InlineData("bell = \"yes\"", "*timer.bell*true or false*")]
    public void Load_rejects_invalid_pomodoro_configuration(string setting, string expectedMessage)
    {
        var path = Path.GetFullPath("todo.md");
        var notes = Path.GetFullPath("time-logs");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [timer]
            notes_directory = "{{notes}}"
            {{setting}}
            """);

        loader.Invoking(candidate => candidate.Load())
            .Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Fact]
    public void Load_reads_day_schedule_export_configuration()
    {
        var path = Path.GetFullPath("todo.md");
        var notes = Path.GetFullPath("notes");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [planner.export]
            notes_directory = "{{notes}}"
            project_links = ["[[todos]]", "[[personal]]"]
            """);

        var export = loader.Load().Planner.Export;

        export.Should().NotBeNull();
        export!.NotesDirectory.Should().Be(notes);
        export.ProjectLinks.Should().Equal("[[todos]]", "[[personal]]");
    }

    [Fact]
    public void Load_rejects_relative_day_schedule_export_directory()
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [planner.export]
            notes_directory = "notes"
            """);

        loader.Invoking(candidate => candidate.Load()).Should().Throw<InvalidDataException>()
            .WithMessage("*planner.export.notes_directory must be an absolute path*");
    }

    [Fact]
    public void Load_reads_saved_sidebar_queries_and_order()
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [[sidebar.items]]
            title = "@today"
            query = "scheduled:t"
            order = "scheduled asc"

            [[sidebar.items]]
            title = "@yesterday"
            query = "scheduled:t-1"
            order = "scheduled desc"

            [[sidebar.items]]
            title = "@unscheduled"
            query = "scheduled:none"
            order = "priority desc"
            """);

        var items = loader.Load().SidebarItems;
        items.Select(item => item.Title).Should().Equal("@today", "@yesterday", "@unscheduled");
        items[0].Query.Source.Should().Be("scheduled:t");
        var item = items[1];

        item.Title.Should().Be("@yesterday");
        item.Query.Source.Should().Be("scheduled:t-1");
        item.Order.Should().Be(new TodoSort(TodoSortProperty.Schedule, TodoSortDirection.Descending));
        items[2].Query.Source.Should().Be("scheduled:none");
        items[2].Order.Should().Be(new TodoSort(TodoSortProperty.Priority, TodoSortDirection.Descending));
    }

    [Theory]
    [InlineData("title = \"All\"\nquery = \"scheduled:t-1\"\norder = \"scheduled asc\"", "*duplicated or reserved*")]
    [InlineData("title = \"@bad\"\nquery = \"due:t-1\"\norder = \"scheduled asc\"", "*query*field*not supported*")]
    [InlineData("title = \"@bad\"\nquery = \"scheduled:<none\"\norder = \"scheduled asc\"", "*'none' cannot be used with*")]
    [InlineData("title = \"@bad\"\nquery = \"scheduled:t-1\"\norder = \"random\"", "*order must be*")]
    public void Load_rejects_invalid_saved_sidebar_items(string item, string expectedMessage)
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [[sidebar.items]]
            {{item}}
            """);

        loader.Invoking(candidate => candidate.Load())
            .Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Fact]
    public void Load_reads_optional_google_calendar_configuration()
    {
        var path = Path.GetFullPath("todo.md");
        var clientFile = Path.GetFullPath("google-client.json");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [google_calendar]
            enabled = true
            oauth_client_file = "{{clientFile}}"
            additional_calendar_ids = ["team@example.com", "abc123@group.calendar.google.com"]
            """);

        var result = loader.Load();

        result.GoogleCalendar.Should().BeEquivalentTo(new GoogleCalendarConfiguration(true, clientFile)
        {
            AdditionalCalendarIds = ["team@example.com", "abc123@group.calendar.google.com"]
        });
    }

    [Theory]
    [InlineData("enabled = true", "*oauth_client_file*absolute*")]
    [InlineData("enabled = \"yes\"", "*enabled*true or false*")]
    [InlineData("enabled = true\noauth_client_file = \"relative.json\"", "*oauth_client_file*absolute*")]
    [InlineData("unexpected = true", "*google_calendar.unexpected*not supported*")]
    public void Load_rejects_invalid_google_calendar_configuration(string setting, string expectedMessage)
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [google_calendar]
            {{setting}}
            """);

        var action = loader.Invoking(candidate => candidate.Load());

        action.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Theory]
    [InlineData("additional_calendar_ids = \"team@example.com\"", "*additional_calendar_ids*array*")]
    [InlineData("additional_calendar_ids = [\"\"]", "*additional_calendar_ids*non-empty strings*")]
    [InlineData("additional_calendar_ids = [\"primary\"]", "*additional_calendar_ids*must not include primary*")]
    [InlineData("additional_calendar_ids = [\"team@example.com\", \"TEAM@example.com\"]", "*additional_calendar_ids*duplicates*")]
    public void Load_rejects_invalid_additional_google_calendar_ids(string setting, string expectedMessage)
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [google_calendar]
            {{setting}}
            """);

        loader.Invoking(candidate => candidate.Load())
            .Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Fact]
    public void Load_resolves_a_theme_preset_and_individual_color_overrides()
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [tui.theme]
            preset = "CLASSIC"
            accent = "#123456"
            accent_bright = "#654321"
            tag = "aquamarine3"
            text = "default"
            secondary_text = "#223344"
            background = "#010203"
            surface = "#040506"
            surface_2 = "#070809"
            border_active = "#0A0B0C"
            info = "#0D0E0F"
            now = "#101112"
            timer = "#131415"
            """);

        var result = loader.Load();

        result.Theme.Accent.Should().Be(new Color(0x12, 0x34, 0x56));
        result.Theme.AccentBright.Should().Be(new Color(0x65, 0x43, 0x21));
        result.Theme.Tag.Should().Be(Color.Aquamarine3);
        result.Theme.Text.Should().Be(Color.Default);
        result.Theme.SecondaryText.Should().Be(new Color(0x22, 0x33, 0x44));
        result.Theme.Background.Should().Be(new Color(1, 2, 3));
        result.Theme.Surface.Should().Be(new Color(4, 5, 6));
        result.Theme.Surface2.Should().Be(new Color(7, 8, 9));
        result.Theme.BorderActive.Should().Be(new Color(10, 11, 12));
        result.Theme.Info.Should().Be(new Color(13, 14, 15));
        result.Theme.Now.Should().Be(new Color(16, 17, 18));
        result.Theme.Timer.Should().Be(new Color(19, 20, 21));
        result.Theme.Error.Should().Be(Color.Red);
    }

    [Theory]
    [InlineData("preset = \"unknown\"", "*tui.theme.preset*wolf*classic*mono*")]
    [InlineData("accent = \"#12345\"", "*tui.theme.accent*named color*#RRGGBB*")]
    [InlineData("accent = \"not-a-color\"", "*tui.theme.accent*named color*#RRGGBB*")]
    [InlineData("accent = 42", "*tui.theme.accent*named color*#RRGGBB*")]
    [InlineData("unknown = \"red\"", "*tui.theme.unknown*not a supported*")]
    public void Load_rejects_invalid_theme_configuration(string setting, string expectedMessage)
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"

            [tui.theme]
            {{setting}}
            """);

        var action = loader.Invoking(candidate => candidate.Load());

        action.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Fact]
    public void Load_replaces_only_explicitly_configured_bindings()
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":quit"
            toggle_completed = ":done"
            help = ":commands"
            move_down = ["n", "Ctrl+J"]
            jump_top = ["Home"]
            jump_bottom = ["End"]
            sort_mode = ["Ctrl+S"]
            tab_next = ["Alt+RightArrow"]
            command_palette = ["Ctrl+P"]
            edit_todo_content = ["Ctrl+E"]
            edit_todo_external = ["Ctrl+X"]
            toggle_details = ["Ctrl+V"]
            roll_project_today = ["Ctrl+R"]
            toggle_todo_selection = ["F6"]
            bulk_edit_todos = ["F7"]
            clear_todo_selection = ["F8"]
            start_pomodoro = ["F9"]
            start_untracked_pomodoro = ["Shift+F9"]
            focus_task = ["F10"]
            """);

        var result = loader.Load();

        result.KeyBindings.ToggleCompletedCommand.Should().Be(":done");
        result.KeyBindings.HelpCommand.Should().Be(":commands");
        result.KeyBindings.MatchesCommandPalette(Key(ConsoleKey.P, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesEditTodoContent(Key(ConsoleKey.E, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesEditTodoExternal(Key(ConsoleKey.X, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesToggleDetails(Key(ConsoleKey.V, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesRollProjectToday(Key(ConsoleKey.R, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesRollProjectToday(Key('R')).Should().BeFalse();
        result.KeyBindings.MatchesToggleTodoSelection(Key(ConsoleKey.F6)).Should().BeTrue();
        result.KeyBindings.MatchesBulkEditTodos(Key(ConsoleKey.F7)).Should().BeTrue();
        result.KeyBindings.MatchesClearTodoSelection(Key(ConsoleKey.F8)).Should().BeTrue();
        result.KeyBindings.MatchesStartPomodoro(Key(ConsoleKey.F9)).Should().BeTrue();
        result.KeyBindings.MatchesStartUntrackedPomodoro(Key(ConsoleKey.F9, shift: true)).Should().BeTrue();
        result.KeyBindings.MatchesFocusTask(Key(ConsoleKey.F10)).Should().BeTrue();
        result.KeyBindings.MatchesFocusTask(Key('f')).Should().BeFalse();
        result.KeyBindings.MatchesMoveDown(Key('n')).Should().BeTrue();
        result.KeyBindings.MatchesMoveDown(Key('j')).Should().BeFalse();
        result.KeyBindings.MatchesMoveDown(Key(ConsoleKey.J, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesMoveUp(Key('k')).Should().BeTrue();
        result.KeyBindings.MatchesJumpTop(Key(ConsoleKey.Home)).Should().BeTrue();
        result.KeyBindings.MatchesJumpBottom(Key(ConsoleKey.End)).Should().BeTrue();
        result.KeyBindings.MatchesSortMode(Key(ConsoleKey.S, control: true)).Should().BeTrue();
        result.KeyBindings.MatchesSortMode(Key('t')).Should().BeFalse();
        result.KeyBindings.MatchesTabNext(Key(ConsoleKey.RightArrow, alt: true)).Should().BeTrue();
        result.KeyBindings.MatchesTabNext(Key(ConsoleKey.Tab, control: true)).Should().BeFalse();
    }

    [Theory]
    [InlineData("move_up = []", "*move_up*non-empty*")]
    [InlineData("move_up = [\"Meta+K\"]", "*move_up*Invalid modifier*")]
    [InlineData("move_up = [\"k\", \"k\"]", "*move_up*duplicate*")]
    [InlineData("move_up = [\"j\"]", "*both*move_up*move_down*")]
    [InlineData("tab_next = [\"Tab\"]", "*both*focus_next*tab_next*")]
    [InlineData("sort_mode = [\"j\"]", "*both*move_down*sort_mode*")]
    [InlineData("jump_top = [\"j\"]", "*both*move_down*jump_top*")]
    [InlineData("planner_today = [\"g\"]", "*both*planner_today*jump_top*")]
    [InlineData("planner_toggle_view = [\"j\"]", "*both*move_down*planner_toggle_view*")]
    [InlineData("planner_increase_range = [\"j\"]", "*both*move_down*planner_increase_range*")]
    [InlineData("planner_decrease_range = [\"j\"]", "*both*move_down*planner_decrease_range*")]
    [InlineData("edit_todo_external = [\"e\"]", "*both*edit_todo*edit_todo_external*")]
    [InlineData("toggle_completed = \":q\"", "*quit*toggle_completed*different*")]
    [InlineData("help = \":roll-today\"", "*built-in commands*")]
    [InlineData("roll_project_today = [\"G\"]", "*both*roll_project_today*jump_bottom*")]
    [InlineData("bulk_edit_todos = [\"m\"]", "*both*toggle_todo_selection*bulk_edit_todos*")]
    [InlineData("focus_task = [\"e\"]", "*both*edit_todo*focus_task*")]
    [InlineData("toggle_subtasks = [\"j\"]", "*both*move_down*toggle_subtasks*")]
    [InlineData("toggle_all_subtasks = [\"c\"]", "*both*toggle_subtasks*toggle_all_subtasks*")]
    public void Load_rejects_invalid_or_conflicting_bindings(string binding, string expectedMessage)
    {
        var path = Path.GetFullPath("todo.md");
        var loader = Loader($$"""
            [projects]
            files = ["{{path}}"]

            [keybindings]
            quit = ":q"
            {{binding}}
            """);

        var action = loader.Invoking(candidate => candidate.Load());

        action.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Fact]
    public void Load_throws_when_a_project_file_is_relative()
    {
        var loader = Loader("""
            [projects]
            files = ["relative.md"]

            [keybindings]
            quit = ":q"
            """);

        var action = loader.Invoking(candidate => candidate.Load());

        action.Should().Throw<InvalidDataException>().WithMessage("*absolute*.md file path*");
    }

    [Fact]
    public void Load_throws_when_the_configuration_file_is_missing()
    {
        var loader = new TomlApplicationConfigurationLoader("config.toml", candidatePath => false, File.ReadAllText);

        var action = loader.Invoking(candidate => candidate.Load());

        action.Should().Throw<InvalidDataException>().WithMessage("*Missing required configuration*");
    }

    private static TomlApplicationConfigurationLoader Loader(string contents) => new(
        "config.toml",
        candidatePath => true,
        candidatePath => contents);

    private static ConsoleKeyInfo Key(
        ConsoleKey key,
        bool shift = false,
        bool alt = false,
        bool control = false) => new('\0', key, shift, alt, control);

    private static ConsoleKeyInfo Key(char character) =>
        new(character, ConsoleKey.NoName, false, false, false);
}
