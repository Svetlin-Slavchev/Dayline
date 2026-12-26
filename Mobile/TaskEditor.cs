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
        var editor = new Editor { Text = existing?.Title, Placeholder = "Task name", Keyboard = Keyboard.Text,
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
        root.Add(new ScrollView { Content = form });
        page.Content = root;
        bool saving = false;
        async void Commit()
        {
            if (saving) return;
            if (string.IsNullOrWhiteSpace(editor.Text)) { editor.Focus(); return; }
            saving = true;
            var next = new Plan(existing?.Id ?? Guid.NewGuid(), editor.Text.Trim(), date, time, repeat, mode)
                { Completed = existing?.Completed ?? [] };
            if (!Save(page, existing, next)) { saving = false; return; }
            if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
                await Permissions.RequestAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
                await page.DisplayAlertAsync("Notifications disabled", "Enable notifications in Android settings for reminders.", "OK");
            else if (!Reminders.Exact && await page.DisplayAlertAsync("Allow exact reminders?",
                "Android may delay reminders without Alarms & reminders access.", "Settings", "Later"))
                Reminders.OpenSettings();
            Show(existing != null && next.Includes(day) ? day :
                Enumerable.Range(0, 7).Select(date.AddDays).First(next.Includes));
            await Navigation.PopAsync();
        }
        var close = IconButton("close", 24, 48, "Close",
            async () => await Navigation.PopAsync());
        form.Add(Line((close, 48), (new Grid(), -1), (Pill("Save", Ink, White, Commit, 36), 0)));
        var heading = Head(existing == null ? "New task" : "Edit task", 44);
        heading.Margin = new Thickness(0, 18, 0, 0);
        form.Add(heading);
        form.Add(field);
        form.Add(Divider());
        var dateText = Txt("", 17);
        var timeText = Txt("", 17);
        var repeatText = Txt("", 17);
        void Refresh()
        {
            dateText.Text = date.ToString("ddd, MMM d", En);
            timeText.Text = time.ToString("HH:mm", En);
            repeatText.Text = repeat.Length switch
            {
                0 => "Once", 7 => "Every day",
                _ => string.Join(", ", repeat.Select(d => d.ToString()[..3]))
            };
        }
        Refresh();
        void Row(string key, string title, Label value, Action choose)
        {
            value.HorizontalTextAlignment = TextAlignment.End;
            var row = Line((Icon(key, 23), 36), (new Grid(), 10), (Txt(title, 17, Ink, true), 74),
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
        Row("date", "Date", dateText, () =>
        {
            if (page.Popup != null) root.Remove(page.Popup);
            page.Popup = DatePanel(date, picked => { date = picked; Refresh(); });
            root.Add(page.Popup);
        });
        Row("clock", "Time", timeText, Pick);
        Row("repeat", "Repeat", repeatText, Pick);
        var reminder = Txt("Reminder", 23, Ink, true);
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
                    Txt(choice.ToString(), 18, Ink, true),
                    Txt(alarm ? "Plays alarm sound" : "One notification", 14, Grey)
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
            form.Add(Pill("Delete task", Cream, Red, async () =>
            {
                if (await page.DisplayAlertAsync("Delete task?", "This includes all repeats.", "Delete", "Cancel")
                    && Save(page, existing, null))
                {
                    Show(day);
                    await Navigation.PopAsync();
                }
            }));
        await Navigation.PushAsync(page);
    }
}


