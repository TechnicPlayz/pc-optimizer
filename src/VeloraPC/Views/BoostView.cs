using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using VeloraPC.Core;
using VeloraPC.Services;
using VeloraPC.UI;

namespace VeloraPC.Views;

/// <summary>Live optimization screen + results. Progress comes only from real completed operations.</summary>
public sealed class BoostView : PageView
{
    static bool adminPromptShown;   // ask once per app session, not on every boost

    readonly Dial ring = new() { Width = 264, Height = 264 };
    readonly TextBlock pct = Ui.Text("0%", 52, true, "TextBrush", Ui.Display);
    readonly TextBlock heading = Ui.Text("Boosting your PC", 28, true, "TextBrush", Ui.Display);
    readonly TextBlock taskText = Ui.Text("Getting ready…", 14, false, "MutedBrush");
    readonly List<(Border Slot, TextBlock Detail)> rows = new();
    readonly Button cancel;
    CancellationTokenSource? cts;
    bool started;

    public bool IsRunning { get; private set; }

    public BoostView() : base(null, null)
    {
        cancel = Ui.Btn("Cancel", () => { cts?.Cancel(); }, "SecondaryButton", 140);
        BuildRunning();
    }

    void BuildRunning()
    {
        Body.Children.Clear();
        heading.Margin = new Thickness(0, 0, 0, 2);
        Body.Children.Add(heading);
        Body.Children.Add(Ui.Text("Every step is real work. Anything your PC doesn't need is skipped.", 14.5, false, "MutedBrush"));

        var g = new Grid { Margin = new Thickness(0, 30, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition());

        var left = new StackPanel { Width = 264, Margin = new Thickness(0, 0, 40, 0) };
        var face = new Grid { Width = 264, Height = 264 };
        face.Children.Add(ring);
        pct.HorizontalAlignment = HorizontalAlignment.Center;
        pct.VerticalAlignment = VerticalAlignment.Center;
        face.Children.Add(pct);
        left.Children.Add(face);
        taskText.TextAlignment = TextAlignment.Center;
        taskText.MinHeight = 40;
        left.Children.Add(taskText);
        cancel.HorizontalAlignment = HorizontalAlignment.Center;
        cancel.Margin = new Thickness(0, 14, 0, 0);
        left.Children.Add(cancel);
        g.Children.Add(left);

        var list = new StackPanel();
        rows.Clear();
        foreach (var title in BoostService.StepTitles)
        {
            var line = new Grid { Margin = new Thickness(0, 10, 0, 10) };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            line.ColumnDefinitions.Add(new ColumnDefinition());
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var slot = new Border { Child = Dot("TrackBrush") };
            var name = Ui.Text(title, 14.5);
            Grid.SetColumn(name, 1);
            var detail = Ui.Text("", 13, false, "MutedBrush");
            detail.TextAlignment = TextAlignment.Right;
            detail.VerticalAlignment = VerticalAlignment.Center;
            detail.MaxWidth = 170;
            Grid.SetColumn(detail, 2);
            line.Children.Add(slot); line.Children.Add(name); line.Children.Add(detail);
            list.Children.Add(line);
            rows.Add((slot, detail));
        }
        var card = Ui.Card(list, 22);
        card.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(card, 1);
        g.Children.Add(card);
        Body.Children.Add(g);
        Ui.FadeIn(g);
    }

    static Border Dot(string brush)
    {
        var d = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        d.SetResourceReference(Border.BackgroundProperty, brush);
        return d;
    }

    public override void OnShown()
    {
        if (started) return;
        started = true;
        _ = RunAsync();
    }

    public override void OnHidden() => cts?.Cancel();

    /// <summary>Explains why admin rights help and lets the user restart elevated, continue, or cancel.</summary>
    async Task<bool> AdminCheckAsync()
    {
        if (Admin.IsAdmin || adminPromptShown) return true;
        adminPromptShown = true;

        int choice = await App.Shell.Choose("Administrator access recommended",
            BoostService.AdminExplanation +
            "\n\nYou can continue without it (those two steps are skipped), or restart as administrator — " +
            "Windows will ask for your permission once.",
            new[] { "Cancel", "Continue without admin", "Restart as administrator" });

        if (choice == 0) { App.Shell.Navigate("dashboard"); return false; }
        if (choice == 2)
        {
            if (Admin.Relaunch("--page=boost")) { Application.Current.Shutdown(); return false; }
            App.Shell.Toast("Administrator permission wasn't granted. Continuing without it.", ToastKind.Warning);
        }
        return true;
    }

    async Task RunAsync()
    {
        if (!await AdminCheckAsync()) return;

        if (Config.Current.ConfirmCleanup)
        {
            bool ok = await App.Shell.Confirm("Start Ultra Ultra Fast PC?",
                "Velora will clean temporary files, free memory, check Windows health and apply " +
                "safe settings. Your personal files are never touched.", "Start boost", "Cancel");
            if (!ok) { App.Shell.Navigate("dashboard"); return; }
        }

        IsRunning = true;
        cts = new CancellationTokenSource();
        var progress = new Progress<BoostEvent>(OnEvent);
        try
        {
            var result = await BoostService.RunAsync(progress, cts.Token);
            IsRunning = false;
            ShowResults(result);
        }
        catch (Exception ex)
        {
            IsRunning = false;
            Logger.Error("Boost failed", ex);
            Body.Children.Clear();
            Body.Children.Add(Ui.ErrorPanel(Friendly.Message(ex), () => { started = false; BuildRunning(); OnShown(); }));
        }
    }

    void OnEvent(BoostEvent e)
    {
        if (e.Step < 0 || e.Step >= rows.Count) return;
        var (slot, detail) = rows[e.Step];

        switch (e.State)
        {
            case StepState.Running: slot.Child = Ui.Spinner(18); ((FrameworkElement)slot.Child).HorizontalAlignment = HorizontalAlignment.Left; break;
            case StepState.Done: slot.Child = Ui.Icon("check", 18, "GoodBrush"); break;
            case StepState.Skipped: slot.Child = Ui.Icon("minus", 18); break;
            case StepState.Failed: slot.Child = Ui.Icon("warn", 18, "BadBrush"); break;
        }
        if (e.Detail.Length > 0) detail.Text = e.Detail;
        if (e.Task != null) taskText.Text = e.Task;

        ring.To(e.Overall, 350);
        pct.Text = $"{e.Overall * 100:0}%";
    }

    // ---------------- Results ----------------

    void ShowResults(BoostResult r)
    {
        Body.Children.Clear();
        var c = new StackPanel();
        var title = Ui.Text(r.Cancelled ? "Boost stopped" : "Boost complete", 34, true, "TextBrush", Ui.Display);
        c.Children.Add(title);
        var sub = Ui.Text(r.Cancelled ? "Anything that had already finished was kept." : "Here's what changed, measured on your PC.", 14.5, false, "MutedBrush");
        sub.Margin = new Thickness(0, 4, 0, 24);
        c.Children.Add(sub);

        var tiles = new UniformGrid { Columns = 4, Margin = new Thickness(-6, 0, -6, 0) };
        var t1 = Tile(Fmt.Bytes(r.BytesCleaned), "cleaned", null);
        var t2 = Tile(Fmt.Bytes(r.MemoryFreed), "memory freed", null);
        var t3 = Tile(r.TasksCompleted.ToString(), r.TasksCompleted == 1 ? "task completed" : "tasks completed", null);
        var t4 = Tile(r.Problems.ToString(), r.Problems == 1 ? "problem found" : "problems found", r.Problems == 0 ? "GoodBrush" : "WarnBrush");
        int delay = 120;
        foreach (var t in new[] { t1, t2, t3, t4 }) { tiles.Children.Add(t); Ui.FadeIn(t, 360, 18, delay); delay += 90; }
        c.Children.Add(tiles);

        var did = new StackPanel();
        did.Children.Add(Ui.Text("What we did", 16, true, "TextBrush", Ui.Display));
        foreach (var (state, text) in r.Lines)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 11, 0, 0) };
            var (glyph, brush) = state switch
            {
                StepState.Done => ("check", "GoodBrush"),
                StepState.Skipped => ("minus", "MutedBrush"),
                _ => ("warn", "BadBrush")
            };
            var g = Ui.Icon(glyph, 17, brush); g.Width = 30;
            line.Children.Add(g);
            var tx = Ui.Text(text, 13.5, false, state == StepState.Skipped ? "MutedBrush" : "TextBrush");
            tx.MaxWidth = 600;
            line.Children.Add(tx);
            did.Children.Add(line);
        }
        foreach (var note in r.Notes)
        {
            var n = Ui.Text(note, 13.5, false, "WarnBrush");
            n.Margin = new Thickness(0, 12, 0, 0);
            did.Children.Add(n);
        }
        var didCard = Ui.Card(did, 22, 16);
        didCard.Margin = new Thickness(0, 22, 0, 0);
        c.Children.Add(didCard);
        Ui.FadeIn(didCard, 380, 18, 480);

        var details = Ui.Card(Ui.LogBox(r.Details.ToString()), 14, 14);
        details.Margin = new Thickness(0, 14, 0, 0);
        details.Visibility = Visibility.Collapsed;
        c.Children.Add(details);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 22, 0, 0) };
        var done = Ui.Btn("Done", () => App.Shell.Navigate("dashboard"), "PrimaryButton", 130);
        done.Margin = new Thickness(0, 0, 10, 0);
        buttons.Children.Add(done);
        buttons.Children.Add(Ui.Btn("View details", () => details.Visibility = details.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible, "SecondaryButton"));
        c.Children.Add(buttons);

        Body.Children.Add(c);
        if (!r.Cancelled) App.Shell.Toast("Boost complete", ToastKind.Success);
    }

    static Border Tile(string value, string label, string? brush)
    {
        var sp = new StackPanel();
        var v = Ui.Text(value, 28, true, brush ?? "TextBrush", Ui.Display);
        var l = Ui.Text(label, 12.5, false, "MutedBrush");
        sp.Children.Add(v); sp.Children.Add(l);
        var card = Ui.Card(sp, 20);
        card.Margin = new Thickness(6);
        return card;
    }
}
