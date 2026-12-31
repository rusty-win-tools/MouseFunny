using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Storage;
using Windows.System;
using Windows.UI;

namespace RustyPreview;

public sealed partial class MainWindow
{
    private readonly TrailSurface surface = new();
    private readonly ComboBox effect = new() { Header = "Trail style", HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox theme = new() { Header = "Canvas background", HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ColorPicker picker = new() { IsAlphaEnabled = false };
    private readonly Button customColor = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Dictionary<uint, Button> palette = [];
    private readonly Slider intensity = new(), size = new(), fade = new();
    private readonly CheckBox reduced = new() { Content = "Reduced motion" };
    private readonly Button demo = new() { Content = "Play demo" };
    private readonly TextBlock instructions = Caption("Loading styles…");
    private readonly TextBlock fadeValue = Caption(""), stageTitle = Label("");
    private readonly Ellipse marker = new() { Width = 16, Height = 16, StrokeThickness = 2,
        Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private readonly SolidColorBrush studioInk = new();
    private readonly TextBox lookName = new() { PlaceholderText = "Name your look", MaxLength = 24 };
    private readonly Button saveLook = new() { Content = "Save current look", IsEnabled = false, Style = StyleFor("AccentButtonStyle") };
    private readonly TextBlock saveHelp = new() { TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel gallery = new() { Spacing = 12 }, library = new() { Spacing = 12 };
    private readonly ComboBox duration = new() { Header = "Session length" };
    private readonly Button start = new() { Content = "Start overlay…", IsEnabled = false, Style = StyleFor("AccentButtonStyle") };
    private readonly Button end = new() { Content = "Stop now", Visibility = Visibility.Collapsed };
    private readonly TextBlock status = Label("Desktop off"), clock = Label("");
    private readonly StackPanel preview = new() { Spacing = 12 };
    private readonly StackPanel stopBar = new() { Orientation = Orientation.Horizontal, Spacing = 10, Visibility = Visibility.Collapsed };
    private readonly ProgressBar remaining = new() { Maximum = 1, Visibility = Visibility.Collapsed };
    private readonly ProgressBar sessionProgress = new() { Maximum = 1 };
    private readonly DispatcherTimer frames = new() { Interval = TimeSpan.FromMilliseconds(24) };
    private readonly DispatcherTimer sessions = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly List<string> effects = [];
    private readonly List<int> seconds = [];
    private JsonElement initial, sessionLook, savedLook;
    private Task? initializing;
    private Point? tip;
    private bool loadingLook, playing, drawing, reset, dirty, running, checking, sessionReduced, saving, starting, canSave;
    private int currentPage;
    private bool Reduced => reduced.IsChecked == true;

    private void BuildPages()
    {
        BuildShortcutHelp();
        CanClosePreviewAsync = async () =>
        {
            if (saving || starting) return false;
            if (running) await StopAsync();
            return await DiscardLookAsync(true);
        };
        reduced.IsChecked = !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
        stopBar.Children.Add(new StackPanel { Spacing = 4, Children = { clock, sessionProgress } });
        stopBar.Children.Add(ActionButton("Stop overlay", StopAsync, true));
        ToolTipService.SetToolTip(clock, "Stop anywhere: Ctrl+Alt+Shift+F9. Press Esc here.");
        AutomationProperties.SetName(sessionProgress, "Time remaining in desktop session");
        AutomationProperties.SetName(remaining, "Time remaining in desktop session");
        AddPage("Motion studio", "\uE962", Studio(), () => ShowAsync(0), stopBar);
        AddPage("Look book", "\uE8B9", Book(), () => ShowAsync(1), stopBar);
        AddPage("Desktop", "\uE7F4", Desktop(), () => ShowAsync(2), stopBar);
        AddAccelerator(VirtualKey.D, VirtualKeyModifiers.Control, ToggleDemo);
        AddAccelerator(VirtualKey.S, VirtualKeyModifiers.Control, SaveLook);
        AddAccelerator(VirtualKey.Escape, VirtualKeyModifiers.None, async () =>
        {
            if (playing) ToggleDemo();
            if (running || starting) await GuardAsync(StopAsync);
        });
        frames.Tick += async (_, _) => await GuardAsync(FrameAsync);
        sessions.Tick += async (_, _) =>
        {
            if (checking) return;
            checking = true;
            try { await GuardAsync(async () => UpdateSession(await CallAsync(new { op = "status" }))); }
            finally { checking = false; }
        };
    }

    private void BuildShortcutHelp()
    {
        var button = IconButton("\uE765", "Keyboard shortcuts (F1)");
        button.Margin = new(6);
        button.Flyout = new Flyout { Content = new StackPanel { Spacing = 10, Children = {
            Heading("Shortcuts"), new TextBlock { Text = "Ctrl+1–3   Switch pages\nCtrl+D   Toggle studio demo\nCtrl+S   Name a look\nEsc   Stop demo or overlay\nCtrl+Alt+Shift+F9   Stop overlay anywhere\nCtrl+B   Toggle navigation\nCtrl+Alt+J   Worksets and guide" } } } };
        Navigation.PaneFooter = button;
        AddAccelerator(VirtualKey.F1, VirtualKeyModifiers.None, () => button.Flyout.ShowAt(button));
    }

    private async Task ShowAsync(int page)
    {
        currentPage = page;
        start.IsEnabled = false;
        frames.Stop();
        tip = null;
        playing = false;
        if (initializing == null || initializing.IsFaulted) initializing = InitializeStylesAsync();
        await initializing;
        if (page != currentPage) return;
        if (page == 0) Changed();
        else if (page == 1) await RefreshBookAsync();
        else await ReviewAsync();
    }

    private async Task InitializeStylesAsync()
    {
        var data = await CallAsync(new { op = "collection", reduced = Reduced });
        foreach (var style in data.GetProperty("effects").EnumerateArray())
        {
            effect.Items.Add(style.GetProperty("name").GetString() ?? "");
            effects.Add(style.GetProperty("id").GetString() ?? "");
        }
        foreach (var item in data.GetProperty("themes").EnumerateArray()) theme.Items.Add(item.GetString() ?? "");
        foreach (var item in data.GetProperty("durations").EnumerateArray())
        {
            seconds.Add(item.GetInt32());
            duration.Items.Add($"{item.GetInt32()} seconds");
        }
        duration.SelectedIndex = 1;
        initial = data.GetProperty("gallery")[0].GetProperty("look");
        Apply(initial);
    }

    private FrameworkElement Studio()
    {
        var grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new());
        grid.ColumnDefinitions.Add(new() { Width = new(302) });
        var stage = new Grid { RowSpacing = 10 };
        stage.RowDefinitions.Add(new() { Height = GridLength.Auto });
        stage.RowDefinitions.Add(new());
        stage.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var save = new Button { Content = "Save look", Style = StyleFor("AccentButtonStyle") };
        ToolTipService.SetToolTip(save, "Name a look in Look book (Ctrl+S)");
        ToolTipService.SetToolTip(demo, "Toggle the figure-eight demo (Ctrl+D)");
        ToolTipService.SetToolTip(reduced, "Short trails with no drift, spin or demo. Enabling this also stops the current overlay.");
        save.Click += (_, _) => SaveLook();
        var restore = new Button { Content = "Reset" };
        restore.Click += async (_, _) => await GuardAsync(async () =>
        {
            if (effects.Count == 0 || !await DiscardLookAsync()) return;
            playing = false;
            Apply(initial);
        });
        demo.Click += (_, _) => ToggleDemo();
        stage.Children.Add(Row(demo, restore, save));
        var canvas = surface.Canvas;
        AutomationProperties.SetName(canvas, "Trail canvas. Move the pointer here, or use Ctrl+D to run a demo.");
        canvas.PointerMoved += (_, e) => { tip = e.GetCurrentPoint(canvas).Position; RequestFrame(); };
        canvas.PointerExited += (_, _) => { tip = null; RequestFrame(); };
        canvas.SizeChanged += (_, _) => RequestFrame(true);
        stageTitle.Foreground = marker.Stroke = studioInk;
        stageTitle.Margin = new(16);
        stageTitle.VerticalAlignment = VerticalAlignment.Top;
        stageTitle.IsHitTestVisible = marker.IsHitTestVisible = false;
        var surround = new Grid { CornerRadius = new(12), Children = { canvas, marker, stageTitle } };
        Grid.SetRow(surround, 1);
        stage.Children.Add(surround);
        instructions.TextWrapping = TextWrapping.Wrap;
        Grid.SetRow(instructions, 2);
        stage.Children.Add(instructions);
        grid.Children.Add(stage);

        var swatches = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (uint rgb in new uint[] { 0xFF73C1, 0xFF816E, 0xFFC65C, 0x69E1CB, 0x5EC5FF, 0xA495FF, 0xF4F5FF })
        {
            var button = new Button { Width = 32, Height = 32, Padding = new(4),
                Content = new Ellipse { Width = 20, Height = 20, Fill = new SolidColorBrush(TrailSurface.Rgb(rgb)) } };
            button.Click += (_, _) => picker.Color = TrailSurface.Rgb(rgb);
            AutomationProperties.SetName(button, $"Select color #{rgb:X6}");
            ToolTipService.SetToolTip(button, $"#{rgb:X6}");
            palette.Add(rgb, button);
            swatches.Children.Add(button);
        }
        customColor.Flyout = new Flyout { Content = picker };
        picker.ColorChanged += (_, _) => Changed();
        effect.SelectionChanged += (_, _) => Changed();
        theme.SelectionChanged += (_, _) => Changed();
        reduced.Click += async (_, _) =>
        {
            if (Reduced) playing = false;
            Changed();
            if (Reduced && running) await GuardAsync(StopAsync);
        };
        var panel = new StackPanel
        {
            Spacing = 10, Children = { Heading("Mix a trail"), effect, swatches, customColor,
                Dial(intensity, "Intensity", 15, 100), Dial(size, "Size", 50, 160),
                Dial(fade, "Fade", 200, 1400, 10), theme, reduced }
        };
        var scroll = new ScrollViewer { Content = Card(panel) };
        Grid.SetColumn(scroll, 1);
        grid.Children.Add(scroll);
        return grid;
    }

    private FrameworkElement Dial(Slider slider, string name, int min, int max, int step = 1)
    {
        slider.Minimum = min;
        slider.Maximum = max;
        slider.StepFrequency = step;
        AutomationProperties.SetName(slider, name);
        var readout = slider == fade ? fadeValue : Caption("");
        slider.ValueChanged += (_, _) =>
        {
            readout.Text = $"{slider.Value:0}{(slider == fade ? " ms" : "%")}";
            Changed();
        };
        return new StackPanel { Children = { Row(new TextBlock { Text = name }, new Border(), readout), slider } };
    }

    private JsonElement Look()
    {
        var c = picker.Color;
        return JsonSerializer.SerializeToElement(new
        {
            effect = effects[effect.SelectedIndex], theme = theme.SelectedItem as string,
            color = new int[] { c.R, c.G, c.B }, intensity = (int)intensity.Value,
            size = (int)size.Value, tail_ms = (int)fade.Value
        });
    }

    private void Apply(JsonElement look)
    {
        loadingLook = true;
        effect.SelectedIndex = effects.IndexOf(look.GetProperty("effect").GetString() ?? "");
        theme.SelectedIndex = theme.Items.Cast<string>().ToList().IndexOf(look.GetProperty("theme").GetString() ?? "");
        var rgb = look.GetProperty("color");
        picker.Color = Color.FromArgb(255, rgb[0].GetByte(), rgb[1].GetByte(), rgb[2].GetByte());
        intensity.Value = look.GetProperty("intensity").GetInt32();
        size.Value = look.GetProperty("size").GetInt32();
        fade.Value = look.GetProperty("tail_ms").GetInt32();
        loadingLook = false;
        savedLook = Look();
        Changed();
    }

    private async Task<bool> DiscardLookAsync(bool closing = false)
    {
        if (saving) return false;
        bool changed = savedLook.ValueKind == JsonValueKind.Object && !JsonElement.DeepEquals(savedLook, Look());
        bool naming = closing && !string.IsNullOrWhiteSpace(lookName.Text);
        return !(changed || naming) || await ConfirmAsync("Discard unsaved look?",
            "The trail or name you’re working on hasn’t been saved in Look book.", "Discard");
    }

    private void SaveLook()
    {
        GoTo(1);
        lookName.Focus(FocusState.Programmatic);
    }

    private void ToggleDemo()
    {
        if (currentPage != 0 || Reduced || initial.ValueKind != JsonValueKind.Object) return;
        playing = !playing;
        Changed();
    }

    private void Changed()
    {
        if (loadingLook || effect.SelectedIndex < 0 || theme.SelectedIndex < 0) return;
        var c = picker.Color;
        customColor.Content = $"Mix color   ·   #{c.R:X2}{c.G:X2}{c.B:X2}";
        uint selected = (uint)(c.R << 16 | c.G << 8 | c.B);
        foreach (var (rgb, button) in palette)
        {
            button.BorderThickness = new(rgb == selected ? 2 : 0);
            AutomationProperties.SetItemStatus(button, rgb == selected ? "Selected" : "");
        }
        surface.Backdrop(theme.SelectedItem as string ?? "");
        stageTitle.Text = effect.SelectedItem as string ?? "";
        studioInk.Color = TrailSurface.Rgb(theme.SelectedItem as string == "Paper" ? 0x4D324Cu : 0xF4F5FFu);
        marker.Visibility = Visibility.Collapsed;
        fadeValue.Text = Reduced ? "180 ms" : $"{fade.Value:0} ms";
        demo.IsEnabled = fade.IsEnabled = !Reduced;
        demo.Content = playing ? "Stop demo" : "Play demo";
        instructions.Text = playing ? "Figure eight  ·  Ctrl+D to stop" : Reduced
            ? "Short 180 ms fade  ·  No drift, spin or demo" : "Move over the canvas to draw. No click needed.  ·  Ctrl+D for a demo";
        RequestFrame(true);
    }

    private void RequestFrame(bool clear = false)
    {
        if (currentPage != 0 || effect.SelectedIndex < 0 || theme.SelectedIndex < 0) return;
        reset |= clear;
        dirty = true;
        if (!frames.IsEnabled) frames.Start();
    }

    private async Task FrameAsync()
    {
        if (drawing) return;
        double width = surface.Canvas.ActualWidth, height = surface.Canvas.ActualHeight;
        if (currentPage != 0 || width < 1 || height < 1) { frames.Stop(); return; }
        drawing = true;
        try
        {
            var request = new
            {
                op = "frame", look = Look(), width, height, reset, demo = playing, reduced = Reduced,
                pointer = !playing && tip is Point p ? new[] { p.X, p.Y } : null
            };
            dirty = reset = false;
            var data = await CallAsync(request);
            if (!reset && currentPage == 0)
            {
                surface.Draw(data.GetProperty("marks"));
                var point = data.GetProperty("marker");
                marker.Visibility = ShowIf(playing && point.ValueKind == JsonValueKind.Array);
                if (marker.Visibility == Visibility.Visible)
                    marker.RenderTransform = new TranslateTransform { X = point[0].GetDouble() - 8, Y = point[1].GetDouble() - 8 };
            }
            if (!dirty && !data.GetProperty("active").GetBoolean()) frames.Stop();
        }
        catch (PreviewException) { frames.Stop(); throw; }
        finally { drawing = false; }
    }

    private FrameworkElement Book()
    {
        AutomationProperties.SetName(lookName, "New look name");
        saveLook.Click += async (_, _) => await GuardAsync(SaveCurrentAsync);
        lookName.TextChanged += (_, _) => RefreshSave();
        lookName.KeyDown += async (_, e) =>
        {
            if (e.Key != VirtualKey.Enter || !saveLook.IsEnabled) return;
            e.Handled = true;
            await GuardAsync(SaveCurrentAsync);
        };
        var form = Card(new StackPanel { Spacing = 8, Children = {
            Row(new FontIcon { Glyph = "\uE74E" }, lookName, saveLook), saveHelp } });
        return new ScrollViewer { Content = new StackPanel { Spacing = 12, Children = {
            form, Row(Heading("My looks"), new Border(), ActionButton("Reload", RefreshBookAsync)),
            library, Heading("Studio collection"), gallery } } };
    }

    private void RefreshSave() => saveLook.IsEnabled = canSave && !saving && !string.IsNullOrWhiteSpace(lookName.Text);

    private async Task SaveCurrentAsync()
    {
        if (saving || !canSave || savedLook.ValueKind != JsonValueKind.Object) return;
        saving = true;
        RefreshSave();
        lookName.IsEnabled = false;
        try
        {
            var look = Look();
            var data = await CallAsync(new { op = "save", name = lookName.Text, look, reduced = Reduced });
            savedLook = look;
            ShowLooks(library, data, true);
            lookName.Text = "";
            Notify("Look saved on this PC.", InfoBarSeverity.Success);
        }
        finally { saving = false; lookName.IsEnabled = true; RefreshSave(); }
    }

    private async Task RefreshBookAsync()
    {
        if (saving) return;
        canSave = false;
        RefreshSave();
        saveHelp.Text = "Checking the look book…";
        var data = await CallAsync(new { op = "collection", reduced = Reduced });
        ShowLooks(gallery, data.GetProperty("gallery"), false);
        library.Children.Clear();
        library.Children.Add(Caption("Reading your looks…"));
        try { ShowLooks(library, await CallAsync(new { op = "library", reduced = Reduced }), true); }
        catch (PreviewException)
        {
            library.Children.Clear();
            saveHelp.Text = "Couldn’t read saved looks. Back up and repair or move looks.json, then reload. No changes were made.";
            library.Children.Add(ActionButton("Open looks folder", async () =>
            {
                var data = await CallAsync(new { op = "folder" });
                var folder = await StorageFolder.GetFolderFromPathAsync(data.GetProperty("path").GetString());
                if (!await Launcher.LaunchFolderAsync(folder)) Notify("Unable to open the folder.", InfoBarSeverity.Warning);
            }));
            throw;
        }
    }

    private void ShowLooks(StackPanel target, JsonElement entries, bool saved)
    {
        target.Children.Clear();
        if (saved)
        {
            canSave = entries.GetArrayLength() < 12;
            saveHelp.Text = canSave ? "Only colors and style controls are saved. Motion and desktop sessions stay separate."
                : "All 12 looks are used. Remove one before saving another.";
            RefreshSave();
            target.Children.Add(Caption(entries.GetArrayLength() == 0 ?
                "No saved looks yet. Tune a trail and use Ctrl+S to keep it." : $"{entries.GetArrayLength()} / 12 looks"));
        }
        var current = Look();
        if (entries.GetArrayLength() == 0) return;
        var tiles = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        target.Children.Add(tiles);
        foreach (var entry in entries.EnumerateArray())
        {
            string name = entry.GetProperty("name").GetString() ?? "";
            var look = entry.GetProperty("look");
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            bool selected = JsonElement.DeepEquals(current, look);
            var apply = new Button { Content = selected ? "In studio" : "Try in studio" };
            apply.Click += async (_, _) => await GuardAsync(async () =>
            {
                if (selected) { GoTo(0); return; }
                if (!await DiscardLookAsync()) return;
                Apply(look);
                GoTo(0);
            });
            actions.Children.Add(apply);
            if (saved) actions.Children.Add(ActionButton("Remove…", async () =>
            {
                if (saving || !await ConfirmAsync("Remove look?", $"Remove “{name}” from your collection? This can’t be undone.", "Remove")) return;
                saving = true;
                RefreshSave();
                try
                {
                    ShowLooks(library, await CallAsync(new { op = "delete", name, look, reduced = Reduced, confirmed = true }), true);
                }
                finally { saving = false; RefreshSave(); }
            }));
            var tile = Card(new StackPanel { Spacing = 8, Children = {
                TrailSurface.Proof(look, entry.GetProperty("proof")), Label(name),
                Caption($"{entry.GetProperty("effect")}  ·  {look.GetProperty("theme")}"), actions } });
            if (selected) tile.BorderThickness = new(2);
            ToolTipService.SetToolTip(tile, name);
            tiles.Children.Add(tile);
        }
        void Reflow(double width)
        {
            int columns = width >= 840 ? 3 : width >= 550 ? 2 : 1;
            if (columns == tiles.ColumnDefinitions.Count) return;
            tiles.ColumnDefinitions.Clear();
            tiles.RowDefinitions.Clear();
            for (int i = 0; i < columns; i++) tiles.ColumnDefinitions.Add(new());
            for (int i = 0; i < tiles.Children.Count; i++)
            {
                if (i % columns == 0) tiles.RowDefinitions.Add(new() { Height = GridLength.Auto });
                var tile = (FrameworkElement)tiles.Children[i];
                Grid.SetColumn(tile, i % columns);
                Grid.SetRow(tile, i / columns);
            }
        }
        Reflow(target.ActualWidth);
        tiles.SizeChanged += (_, e) => Reflow(e.NewSize.Width);
    }

    private FrameworkElement Desktop()
    {
        start.Click += async (_, _) => await GuardAsync(StartAsync);
        end.Click += async (_, _) => await GuardAsync(StopAsync);
        duration.SelectionChanged += (_, _) =>
        {
            if (duration.SelectedIndex >= 0) start.Content = $"Start overlay for {seconds[duration.SelectedIndex]} s…";
        };
        var description = new TextBlock
        {
            Text = "This transparent, click-through layer uses pointer positions only during your timed session. " +
                   "It doesn’t record clicks, capture the screen or change the cursor.",
            TextWrapping = TextWrapping.Wrap
        };
        var controls = Card(new StackPanel { Spacing = 12, Children = {
            Row(Heading("One timed session"), new Border(), ActionButton("Edit in studio", () => { GoTo(0); return Task.CompletedTask; })),
            description, status, remaining, duration, start, end,
            Label("Stop anywhere: Ctrl+Alt+Shift+F9"),
            new TextBlock { Text = "Press Esc here, use Stop overlay, or close this app. The timer continues while minimized.",
                TextWrapping = TextWrapping.Wrap } } });
        return new ScrollViewer { Content = new StackPanel { Spacing = 14, Children = { Card(preview), controls } } };
    }

    private async Task ReviewAsync()
    {
        var look = running ? sessionLook : Look();
        var motion = running ? sessionReduced : Reduced;
        var data = await CallAsync(new { op = "frame", look, width = 260, height = 100,
            demo = false, reduced = motion, reset = true });
        var id = look.GetProperty("effect").GetString() ?? "";
        var color = look.GetProperty("color");
        string hex = $"#{color[0].GetByte():X2}{color[1].GetByte():X2}{color[2].GetByte():X2}";
        int lifetime = motion ? 180 : look.GetProperty("tail_ms").GetInt32();
        preview.Children.Clear();
        preview.Children.Add(Heading($"{effect.Items[effects.IndexOf(id)]}  ·  {(motion ? "Reduced motion" : "Full motion")}"));
        preview.Children.Add(TrailSurface.Proof(look, data.GetProperty("marks")));
        preview.Children.Add(Caption($"{hex}   ·   {look.GetProperty("intensity")}% intensity   ·   {look.GetProperty("size")}% size   ·   {lifetime} ms fade"));
        preview.Children.Add(Caption("The background is only for preview. The session keeps its starting look."));
        start.IsEnabled = currentPage == 2 && !running && !starting;
    }

    private async Task StartAsync()
    {
        if (running || starting || !start.IsEnabled || currentPage != 2 || duration.SelectedIndex < 0) return;
        int length = seconds[duration.SelectedIndex];
        var look = Look();
        bool motion = Reduced;
        string effectName = effect.SelectedItem as string ?? "";
        if (!await ConfirmAsync("Start a desktop overlay?",
            $"Draw {effectName} with {(motion ? "reduced" : "full")} motion around your pointer across apps for {length} seconds? Ctrl+Alt+Shift+F9 stops it from anywhere.", "Start overlay")) return;
        starting = true;
        reduced.IsEnabled = duration.IsEnabled = start.IsEnabled = false;
        try
        {
            sessionLook = look;
            sessionReduced = motion;
            UpdateSession(await CallAsync(new { op = "start", look = sessionLook, reduced = sessionReduced,
                seconds = length, confirmed = true }));
        }
        finally { starting = false; reduced.IsEnabled = true; duration.IsEnabled = start.IsEnabled = !running; }
    }

    private async Task StopAsync() => UpdateSession(await CallAsync(new { op = "stop" }));

    private void UpdateSession(JsonElement data)
    {
        bool wasRunning = running;
        running = data.GetProperty("active").GetBoolean();
        stopBar.Visibility = remaining.Visibility = ShowIf(running);
        start.IsEnabled = duration.IsEnabled = !running;
        start.Visibility = duration.Visibility = ShowIf(!running);
        end.Visibility = ShowIf(running);
        if (running)
        {
            status.Text = clock.Text = $"{data.GetProperty("state")}  ·  {data.GetProperty("effect")}  ·  {data.GetProperty("seconds")} s";
            Title = $"Rusty Mouse Funny  ·  {status.Text}";
            end.IsEnabled = data.GetProperty("state").GetString() != "Stopping";
            remaining.Value = sessionProgress.Value = data.GetProperty("fraction").GetDouble();
            if (!sessions.IsEnabled) sessions.Start();
        }
        else
        {
            sessions.Stop();
            status.Text = "Desktop off";
            Title = "Rusty Mouse Funny";
            if (wasRunning && currentPage == 2) GoTo(2);
            if (data.TryGetProperty("error", out var problem)) Notify(problem.GetString() ?? "", InfoBarSeverity.Error);
            else if (data.TryGetProperty("message", out var message)) Notify(message.GetString() ?? "");
        }
    }

    partial void OnPreviewClosed()
    {
        frames.Stop();
        sessions.Stop();
        tip = null;
    }
}
