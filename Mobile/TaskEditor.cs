namespace Dayline;

public partial class Planner
{
    sealed class EditPage : ContentPage
    {
        public View? Popup;
        protected override bool OnBackButtonPressed()
        {
            if (Popup?.IsVisible != true) return base.OnBackButtonPressed();
            Popup.IsVisible = false;
            return true;
        }
    }

    async void Edit(Plan? existing)
    {
        if (Navigation.NavigationStack.LastOrDefault() is EditPage) return;
        var page = new EditPage { BackgroundColor = Cream };
        NavigationPage.SetHasNavigationBar(page, false);
        var date = existing?.Start ?? day;
        var time = existing?.Time ?? new TimeOnly(9, 0);
        var repeat = existing?.Repeat ?? [];
        var mode = existing?.Mode ?? Reminder.Alarm;
        var editor = new Editor { Text = existing?.Title, Placeholder = L("Task name", "Име на задачата"), Keyboard = Keyboard.Text,
            FontSize = 25, TextColor = Ink, BackgroundColor = Colors.Transparent };
        editor.HandlerChanged += (_, _) =>
        {
            if (editor.Handler?.PlatformView is Android.Widget.EditText native)
            {
                native.ImeHintLocales = Android.OS.LocaleList.ForLanguageTags("bg-BG,en-US");
                native.Background = null;
                native.SetPadding(0,0,0,0);
            }
        };
        var field = Box(editor, 14, Paper);
        field.Padding = new Thickness(16, 10);
        field.HeightRequest = 156;
        field.Margin = new Thickness(0, 16, 0, 18);
        var root = new Grid();
        var form = new VerticalStackLayout { Padding = new Thickness(20, 16, 20, 30) };
        var layout = new Grid { RowDefinitions = new RowDefinitionCollection(
            new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)) };
        layout.Add(new ScrollView { Content = form }, 0, 1);
        root.Add(layout);
        page.Content = root;
        bool saving = false;
        async void Commit()
        {
            if (saving) return;
            if (string.IsNullOrWhiteSpace(editor.Text)) { editor.Focus(); return; }
            saving = true;
            var next = new Plan(existing?.Id ?? Guid.NewGuid(), editor.Text.Trim(), date, time, repeat, mode)
                { Completed = existing?.Completed ?? [], Exceptions = existing?.Exceptions ?? [] };
            if (store.Read().Any(next.Duplicates) &&
                !await page.DisplayAlertAsync(L("Duplicate task", "Дублирана задача"),
                    L("An identical task already exists. Save another copy?",
                        "Вече има същата задача. Да запазя ли още едно копие?"),
                    L("Save", "Запази"), L("Cancel", "Отказ")))
            {
                saving = false;
                return;
            }
            if (!Save(page, existing, next)) { saving = false; return; }
            if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
                await Permissions.RequestAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
                await page.DisplayAlertAsync(L("Notifications disabled", "Известията са изключени"), L("Enable notifications in Android settings for reminders.", "Включете известията в настройките на Android."), "OK");
            else if (!Reminders.Exact && await page.DisplayAlertAsync(L("Allow exact reminders?", "Разрешавате ли точни аларми?"),
                L("Android may delay reminders without Alarms & reminders access.", "Без разрешение за точни аларми напомнянията може да закъснеят."), L("Settings", "Настройки"), L("Later", "По-късно")))
                Reminders.OpenSettings();
            else if (mode == Reminder.Alarm && !Reminders.FullScreen &&
                await page.DisplayAlertAsync(L("Full-screen alarms", "Аларми на цял екран"),
                    L($"Allow {Language.AppName} to show alarms on the lock screen?", "Разрешавате ли аларми на заключения екран?"),
                    L("Settings", "Настройки"), L("Later", "По-късно")))
                Reminders.OpenFullScreen();
            Show(existing != null && next.Includes(day) ? day :
                Enumerable.Range(0, 7 * (next.Exceptions.Length + 1)).Select(date.AddDays).First(next.Includes));
            await Navigation.PopAsync();
        }
        var close = IconButton("close", 24, 48, L("Close", "Затвори"),
            async () => await Navigation.PopAsync());
        close.HorizontalOptions = LayoutOptions.Start;
        var header = new VerticalStackLayout { Padding = new Thickness(20, 6, 20, 0) };
        header.Add(close);
        var heading = Txt((existing == null ? L("New task", "Нова задача") : L("Edit task", "Редакция")) + ".", Bg ? 30 : 40, Ink);
        heading.MaxLines = 1;
        heading.Loaded += (_, _) => StyleWeekday(heading, Math.Min(154, Width * 0.135));
        var save = Control(L("Save", "Запази"), Commit, true);
        save.HeightRequest = 46;
        save.FontSize = 17;
        header.Add(Line((heading, -1), (save, 0)));
        layout.Add(header);
        form.Add(field);
        form.Add(Divider());
        var dateText = Txt("", 17);
        var timeText = Txt("", 17);
        var repeatText = Txt("", 17);
        void Refresh()
        {
            dateText.Text = date.ToString(L("ddd, MMM d", "ddd, d MMM"), AppCulture);
            timeText.Text = time.ToString("HH:mm", En);
            repeatText.Text = repeat.Length switch
            {
                0 => L("Once", "Веднъж"), 7 => L("Every day", "Всеки ден"),
                _ => string.Join(", ", repeat.Select(ShortDay))
            };
        }
        Refresh();
        void Row(string key, string title, Label value, Action choose)
        {
            value.HorizontalTextAlignment = TextAlignment.End;
            var row = Line((Icon(key, 23), 36), (new Grid(), 10), (Txt(title, 17, Ink, true), Bg ? 116 : 74),
                (value, -1), (Icon("next", 16), 28));
            row.MinimumHeightRequest = 48;
            form.Add(Tap(row, () => { editor.Unfocus(); choose(); }));
            form.Add(Divider());
        }
        void Pick()
        {
            if (page.Popup != null) root.Remove(page.Popup);
            page.Popup = TimePanel(time, repeat, (t, days) => { time = t; repeat = days; Refresh(); });
            root.Add(page.Popup);
        }
        Row("date", L("Date", "Дата"), dateText, () =>
        {
            if (page.Popup != null) root.Remove(page.Popup);
            page.Popup = DatePanel(date, picked => { date = picked; Refresh(); });
            root.Add(page.Popup);
        });
        Row("clock", L("Time", "Час"), timeText, Pick);
        Row("repeat", L("Repeat", "Повторение"), repeatText, Pick);
        var reminder = Txt(L("Reminder", "Напомняне"), 23, Ink, true);
        reminder.Margin = new Thickness(0, 20, 0, 14);
        form.Add(reminder);
        var options = new VerticalStackLayout();
        form.Add(options);
        void Options()
        {
            options.Clear();
            options.Add(Divider());
            foreach (var choice in Enum.GetValues<Reminder>())
            {
                bool alarm = choice == Reminder.Alarm;
                var text = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children =
                {
                    Txt(alarm ? L("Alarm", "Аларма") : L("Notification", "Известие"), 18, Ink, true),
                    Txt(alarm ? L("Plays alarm sound", "Звук на аларма") : L("One notification", "Кратък звук"), 14, Grey)
                }};
                var dot = Box(new Grid(), 7, choice == mode ? Red : White);
                var radio = Box(dot, 12, White, choice == mode ? Red : Grey);
                radio.Padding = 4;
                radio.WidthRequest = radio.HeightRequest = 23;
                radio.VerticalOptions = LayoutOptions.Center;
                var row = Line((Icon(alarm ? "alarm" : "bell", 23), 36), (new Grid(), 16),
                    (text, -1), (radio, 23));
                row.MinimumHeightRequest = 62;
                options.Add(Tap(row, () => { mode = choice; Options(); }));
                options.Add(Divider());
            }
        }
        Options();
        if (existing != null)
            form.Add(Pill(L("Delete task", "Изтрий задачата"), Cream, Red, async () =>
            {
                if (await page.DisplayAlertAsync(L("Delete task?", "Изтриване на задачата?"), L("This includes all repeats.", "Ще се изтрият и всички повторения."), L("Delete", "Изтрий"), L("Cancel", "Отказ"))
                    && Save(page, existing, null))
                {
                    Show(day);
                    await Navigation.PopAsync();
                }
            }));
        await Navigation.PushAsync(page);
    }
}





