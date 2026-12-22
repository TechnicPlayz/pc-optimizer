using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using VeloraPC.Core;
using VeloraPC.Services;
using VeloraPC.UI;

namespace VeloraPC.Views;

/// <summary>Home: the live memory dial, one button, and what the PC is really doing.</summary>
public sealed class DashboardView : PageView
{
    readonly TextBlock headline = Ui.Text("Checking your PC", 34, true, "TextBrush", Ui.Display);
    readonly Dial dial = new() { Width = 252, Height = 252 };
    readonly TextBlock ramPct = Ui.Text("0%", 48, true, "TextBrush", Ui.Display);
    readonly TextBlock ramSub = Ui.Text("", 13, false, "MutedBrush");
    readonly TextBlock cpuVal = Ui.Text("0%", 28, true, "TextBrush", Ui.Display);
    readonly Sparkline cpuLine = new() { Height = 54 };
    readonly TextBlock diskVal = Ui.Text("—", 28, true, "TextBrush", Ui.Display);
    readonly TextBlock diskSub = Ui.Text("", 13, false, "MutedBrush");
    readonly ProgressBar diskBar = Ui.Bar();
    readonly StackPanel healthHost = new();
    DispatcherTimer? timer;

    public DashboardView() : base(null, null)
    {
        if (UpdateService.Pending is { } upd)
        {
            var msg = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            msg.Children.Add(Ui.Text($"Velora {upd.Latest} is ready to install", 14.5, true));
            var banner = Ui.Card(Ui.Row(msg, Ui.Btn("See update", () => App.Shell.Navigate("settings"), "SecondaryButton")), 14);
            banner.Margin = new Thickness(0, 0, 0, 20);
            Body.Children.Add(banner);
        }

        var hero = BuildHero();
        Body.Children.Add(hero);
        Ui.FadeIn(hero);

        var live = new Grid { Margin = new Thickness(0, 30, 0, 0) };
        live.ColumnDefinitions.Add(new ColumnDefinition());
        live.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        live.ColumnDefinitions.Add(new ColumnDefinition());
        var cpu = Reading("cpu", "Processor", cpuVal, Ui.Text("in use, last 2 minutes", 13, false, "MutedBrush"), cpuLine);
        var disk = Reading("clean", "System drive", diskVal, diskSub, diskBar);
        Grid.SetColumn(disk, 2);
        live.Children.Add(cpu);
        live.Children.Add(disk);
        Body.Children.Add(live);

        var health = Ui.Card(healthHost, 22);
        health.Margin = new Thickness(0, 14, 0, 0);
        healthHost.Children.Add(Ui.Text("Running health checks…", 14, false, "MutedBrush"));
        Body.Children.Add(health);

        var (total, free) = SystemInfo.SystemDrive();
        if (total > 0)
        {
            diskVal.Text = $"{Fmt.Bytes(free)} free";
            diskSub.Text = $"of {Fmt.Bytes(total)}";
            diskBar.Value = (total - free) * 100.0 / total;
        }

        Tick();
        _ = LoadHealthAsync();
        Unloaded += (_, _) => timer?.Stop();
    }

    Grid BuildHero()
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition());

        var face = new Grid { Width = 252, Height = 252, Margin = new Thickness(0, 0, 44, 0) };
        face.Children.Add(dial);
        var centre = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        ramPct.HorizontalAlignment = HorizontalAlignment.Center;
        centre.Children.Add(ramPct);
        var cap = Ui.Text("memory in use", 13, false, "MutedBrush");
        cap.HorizontalAlignment = HorizontalAlignment.Center;
        centre.Children.Add(cap);
        face.Children.Add(centre);
        ramSub.HorizontalAlignment = HorizontalAlignment.Center;
        ramSub.VerticalAlignment = VerticalAlignment.Bottom;
        ramSub.Margin = new Thickness(0, 0, 0, 14);
        face.Children.Add(ramSub);
        g.Children.Add(face);

        var side = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        side.Children.Add(Ui.Text(Fmt.Greeting(), 14.5, false, "MutedBrush"));
        headline.Margin = new Thickness(0, 4, 0, 10);
        side.Children.Add(headline);
        var what = Ui.Text("Ultra Ultra Fast PC frees memory, clears temporary files, checks Windows and tidies settings. " +
                           "It skips anything your PC doesn't need, and never touches your personal files.", 14.5, false, "MutedBrush");
        what.LineHeight = 22;
        what.MaxWidth = 440;
        what.HorizontalAlignment = HorizontalAlignment.Left;
        side.Children.Add(what);

        var btn = Ui.Btn("Boost my PC", () => App.Shell.StartBoost(), "HeroButton");
        btn.HorizontalAlignment = HorizontalAlignment.Left;
        btn.Margin = new Thickness(0, 22, 0, 12);
        side.Children.Add(btn);
        side.Children.Add(Ui.Text(Config.Current.LastBoostUtc == null ? "You haven't run a boost yet."
            : $"Last boost: {Fmt.When(Config.Current.LastBoostUtc)}", 13, false, "MutedBrush"));
        Grid.SetColumn(side, 1);
        g.Children.Add(side);
        return g;
    }

    static Border Reading(string icon, string label, TextBlock value, TextBlock sub, FrameworkElement chart)
    {
        var d = new DockPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(Ui.Icon(icon, 16));
        var l = Ui.Text(label, 13.5, true);
        l.Margin = new Thickness(9, 0, 0, 0);
        head.Children.Add(l);
        DockPanel.SetDock(head, Dock.Top);
        d.Children.Add(head);

        var row = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        value.Margin = new Thickness(0, 0, 9, 0);
        row.Children.Add(value);
        sub.VerticalAlignment = VerticalAlignment.Bottom;
        sub.Margin = new Thickness(0, 0, 0, 5);
        row.Children.Add(sub);
        DockPanel.SetDock(row, Dock.Top);
        d.Children.Add(row);

        chart.Margin = new Thickness(0, 14, 0, 0);
        chart.VerticalAlignment = VerticalAlignment.Bottom;
        d.Children.Add(chart);
        return Ui.Card(d, 22);
    }

    async Task LoadHealthAsync()
    {
        try
        {
            var checks = await Task.Run(HealthService.Evaluate);
            int n = checks.Count(c => c.Status is HealthStatus.Attention or HealthStatus.Warning);
            headline.Text = n == 0 ? "Your PC looks good" : n == 1 ? "One thing to look at" : $"{n} things to look at";

            healthHost.Children.Clear();
            var title = Ui.Text("Health checks", 15.5, true, "TextBrush", Ui.Display);
            title.VerticalAlignment = VerticalAlignment.Center;
            var open = Ui.Btn("See all", () => App.Shell.Navigate("health"), "GhostButton");
            open.Padding = new Thickness(10, 5, 10, 5);
            open.Margin = new Thickness(0, -4, -10, 0);
            healthHost.Children.Add(Ui.Row(title, open));

            // problems first, so the list always opens with what matters
            foreach (var c in checks.OrderByDescending(c => c.Status is HealthStatus.Warning ? 3 : c.Status is HealthStatus.Attention ? 2 : 0).Take(5))
            {
                var line = new Grid { Margin = new Thickness(0, 12, 0, 0) };
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
                line.ColumnDefinitions.Add(new ColumnDefinition());
                bool ok = c.Status == HealthStatus.Good;
                line.Children.Add(Ui.Icon(ok ? "check" : c.Status == HealthStatus.Unknown ? "minus" : "warn", 17, HealthService.BrushKey(c.Status)));
                var name = Ui.Text(c.Name, 14);
                Grid.SetColumn(name, 1);
                line.Children.Add(name);
                var detail = Ui.Text(c.Detail, 13.5, false, "MutedBrush");
                Grid.SetColumn(detail, 2);
                line.Children.Add(detail);
                healthHost.Children.Add(line);
            }
        }
        catch (Exception ex)
        {
            Logger.Error("Dashboard health check failed", ex);
            headline.Text = "Ready when you are";
            healthHost.Children.Clear();
            healthHost.Children.Add(Ui.Text("The health checks couldn't be read. Open PC Health to try again.", 14, false, "MutedBrush"));
        }
    }

    void Tick()
    {
        var m = SystemInfo.Memory();
        ramPct.Text = $"{m.Percent:0}%";
        ramSub.Text = $"{Fmt.Gb(m.Used)} of {m.Total / 1073741824.0:0} GB";
        dial.To(m.Percent / 100);

        double cpu = SystemInfo.CpuPercent();
        cpuVal.Text = $"{cpu:0}%";
        cpuLine.Push(cpu);
    }

    public override void OnShown()
    {
        timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    public override void OnHidden() => timer?.Stop();
}
