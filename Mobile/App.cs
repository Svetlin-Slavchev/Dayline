namespace Dayline;

public class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        UserAppTheme = AppTheme.Light;
        return new Window(new NavigationPage(new Planner()));
    }
}

public partial class Planner : ContentPage
{
    readonly PlanStore store = Reminders.Store;
    readonly VerticalStackLayout body = new();
    readonly Label dateLabel = Center("", 19, Ink, true);
    readonly Label heading = Txt("", 54);
    readonly Label schedule = Txt(L("Schedule", "Задачи"), 19);
    readonly Label progress = Txt("", 14, Grey);
    readonly ContentView tasks = new();
    readonly List<(Border Cell, Label Name, Label Number)> weekdays = new();
    DateOnly Monday => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    List<Plan> plans;
    static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    DateOnly day = Today;

    public Planner(DateOnly? selected = null)
    {
        NavigationPage.SetHasNavigationBar(this, false);
        day = selected ?? Today;
        BackgroundColor = Cream;
        plans = store.Read();
        Reminders.Restore();
        BuildLayout();
        ResizeHeading(400);
        SizeChanged += (_, _) =>
        {
            if (Width <= 0) return;
            var inset = (Width - Math.Min(Width * 0.9, 1050)) / 2;
            if (Math.Abs(body.Padding.Left - inset) < 0.1) return;
            body.Padding = new Thickness(inset, 32, inset, 110);
            ResizeHeading(Width);
            RefreshTasks();
        };
        var scroll = new ScrollView { Content = body };
        foreach (var direction in new[] { SwipeDirection.Left, SwipeDirection.Right })
        {
            var swipe = new SwipeGestureRecognizer { Direction = direction, Threshold = 45 };
            swipe.Swiped += (_, _) => Show(day.AddDays(direction == SwipeDirection.Left ? 7 : -7));
            scroll.GestureRecognizers.Add(swipe);
        }
        var add = IconButton("plus", 28, 64, L("Add task", "Добави задача"), () => Edit(null), Red);
        add.HorizontalOptions = LayoutOptions.End;
        add.VerticalOptions = LayoutOptions.End;
        add.Margin = new Thickness(20, 12);
        add.ZIndex = 5;
        add.Shadow = new Shadow { Brush = Ink, Offset = new Point(0, 4), Radius = 9, Opacity = 0.12f };
        Content = new Grid { Children = { scroll, add } };
        Show(day);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Reminders.Changed += ReloadPlans;
        ReloadPlans();
    }

    protected override void OnDisappearing()
    {
        Reminders.Changed -= ReloadPlans;
        base.OnDisappearing();
    }

    void ReloadPlans()
    {
        plans = store.Read();
        RefreshTasks();
    }

    void BuildLayout()
    {
        var today = Control(L("Today", "Днес"), () => Show(Today));
        today.BorderColor = Color.FromArgb("#CCCAC3");
        today.BorderWidth = 1;
        today.WidthRequest = 82;
        var wordmark = Txt(Language.AppName, 23, Ink, true);
        wordmark.CharacterSpacing = -1;
        body.Add(Line((Icon("sun", 37), 37), (new Grid(), 12), (wordmark, -1), (IconButton("settings", 24, 48, L("Settings", "Настройки"), SettingsMenu), 48), (today, 0)));
        var date = Line(
            (IconButton("dayBack", 20, 48, L("Previous day", "Предишен ден"), () => Show(day.AddDays(-1))), 48),
            (dateLabel, -1),
            (IconButton("dayForward", 20, 48, L("Next day", "Следващ ден"), () => Show(day.AddDays(1))), 48));
        date.Margin = new Thickness(-10, 10, -10, 0);
        body.Add(date);
        heading.MaxLines = 1;
        heading.Loaded += (_, _) => StyleWeekday(heading);
        body.Add(heading);
        body.Add(Divider(true));
        var days = Enumerable.Range(0, 7).Select(i =>
        {
            var name = Center(ShortDay((DayOfWeek)((i + 1) % 7)).ToUpperInvariant(), 12);
            name.CharacterSpacing = 1;
            var number = Center("", 22);
            var labels = new VerticalStackLayout { InputTransparent = true, Spacing = 7,
                VerticalOptions = LayoutOptions.Center, Children = { name, number } };
            var cell = Box(labels, 9);
            cell.HeightRequest = 81;
            weekdays.Add((cell, name, number));
            return ((View)Tap(cell, () => Show(Monday.AddDays(i))), -1d);
        }).ToArray();
        var week = Line(days);
        week.ColumnSpacing = 4;
        week.Margin = new Thickness(0, 10);
        body.Add(week);
        body.Add(Divider(true));
        schedule.CharacterSpacing = -0.7;
        var section = Line((schedule, -1), (progress, 0));
        section.Margin = new Thickness(0, 40, 0, 12);
        body.Add(section);
        body.Add(tasks);
    }

    void ResizeHeading(double width)
    {
        var size = Math.Min(154, width * 0.135);
        heading.FontSize = size;
        heading.HeightRequest = Math.Ceiling(size * 1.4);
        heading.Margin = new Thickness(-0.05 * size, 0, 0, 40);
        schedule.FontSize = width > 600 ? 22 : 19;
        if (heading.IsLoaded) StyleWeekday(heading);
    }

    void Show(DateOnly selected)
    {
        if (selected != day || string.IsNullOrEmpty(dateLabel.Text))
        {
            day = selected;
            dateLabel.Text = day.ToString(L("MMMM d, yyyy", "d MMMM yyyy"), AppCulture);
            heading.Text = DayName(day.DayOfWeek) + ".";
            if (heading.IsLoaded) StyleWeekday(heading);
            var start = Monday;
            for (int i = 0; i < weekdays.Count; i++)
            {
                var d = start.AddDays(i);
                var (cell, name, number) = weekdays[i];
                number.Text = d.Day.ToString();
                name.TextColor = number.TextColor = d == day ? White : Ink;
                cell.BackgroundColor = d == day ? ActiveDay : Colors.Transparent;
                SemanticProperties.SetDescription(cell, d.ToString("D", AppCulture));
            }
        }
        RefreshTasks();
    }

    void RefreshTasks()
    {
        var list = plans.Where(p => p.Includes(day)).OrderBy(p => p.Time).ToList();
        var count = list.Count(p => p.Completed.Contains(day));
        progress.Text = L($"{count} of {list.Count} done", $"Завършени {count} от {list.Count}");
        var rows = new VerticalStackLayout();
        if (list.Count == 0) rows.Add(new VerticalStackLayout { Padding = new Thickness(0, 32),
            Children = { Center(L("No tasks planned", "Няма планирани задачи"), 17, Grey) } });
        foreach (var plan in list)
        {
            var done = plan.Completed.Contains(day);
            var mark = Box(Center(done ? "✓" : "", 15, White, true), 12,
                done ? Red : Cream, done ? Red : Color.FromArgb("#999999"));
            mark.HeightRequest = mark.WidthRequest = 25;
            mark.StrokeThickness = 1.5;
            mark.HorizontalOptions = mark.VerticalOptions = LayoutOptions.Center;
            var title = Txt(plan.Title, Math.Clamp(Width * 0.03, 20, 34), done ? Color.FromArgb("#85857D") : Ink);
            title.CharacterSpacing = -0.04 * title.FontSize;
            title.LineBreakMode = LineBreakMode.CharacterWrap;
            if (done) title.TextDecorations = TextDecorations.Strikethrough;
            var check = Tap(new Grid { Children = { mark } }, () =>
            {
                var changed = plan.Toggle(day);
                if (Save(this, plan, changed)) Show(day);
            }, done ? L("Mark incomplete", "Отмени завършването") : L("Mark complete", "Завърши"));
            var clock = Txt(plan.Time.ToString("HH:mm"), Width > 600 ? 18 : 15, Ink);
            title.Padding = new Thickness(0, 12);
            var row = Line((Tap(clock, () => Edit(plan)), Width > 600 ? 61 : 42),
                (check, Width > 600 ? 73 : 49), (Tap(title, () => Edit(plan)), -1));
            row.MinimumHeightRequest = 72;
            rows.Add(row);
            rows.Add(Divider());
        }
        tasks.Content = rows;
    }

    bool Save(ContentPage page, Plan? previous, Plan? next)
    {
        var updated = store.Read().Where(p => p.Id != previous?.Id).ToList();
        if (next != null) updated.Add(next);
        try { store.Save(updated); }
        catch (IOException)
        {
            _ = page.DisplayAlertAsync(L("Could not save", "Неуспешен запис"), L("Check available storage.", "Проверете свободното място."), "OK");
            return false;
        }
        plans = updated;
        if (previous != null) Reminders.Cancel(previous.Id);
        if (next != null) Reminders.Schedule(next);
        return true;
    }
}








