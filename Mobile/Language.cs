global using static Dayline.Language;
using System.Globalization;

namespace Dayline;

internal static class Language
{
    internal static bool Bg
    {
        get => Preferences.Default.Get("language", CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "bg";
        set => Preferences.Default.Set("language", value ? "bg" : "en");
    }
    internal static string L(string english, string bulgarian) => Bg ? bulgarian : english;
    internal static string AppName => L("My Day", "Моят ден");
    internal static CultureInfo AppCulture => CultureInfo.GetCultureInfo(L("en-US", "bg-BG"));
    internal static string DayName(DayOfWeek day) => AppCulture.TextInfo.ToTitleCase(AppCulture.DateTimeFormat.GetDayName(day));
    internal static string ShortDay(DayOfWeek day) => Bg
        ? new[] { "Нд", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" }[(int)day]
        : AppCulture.DateTimeFormat.GetAbbreviatedDayName(day);
}

public partial class Planner
{
    async void SettingsMenu()
    {
        var page = new ContentPage { BackgroundColor = Cream };
        NavigationPage.SetHasNavigationBar(page, false);
        var form = new VerticalStackLayout { Padding = 22, Spacing = 16 };
        var close = IconButton("close", 24, 48, L("Close","Затвори"), async () => await Navigation.PopAsync());
        close.HorizontalOptions = LayoutOptions.Start;
        form.Add(close);
        form.Add(Head(L("Settings","Настройки"), 40));
        form.Add(Txt(L("Language","Език"), 20, Ink, true));
        foreach (var bg in new[] { false, true })
        {
            form.Add(Control(bg ? "Български" : "English", async () =>
            {
                if (Bg == bg) { await Navigation.PopAsync(); return; }
                Bg = bg;
                if (page.Window is { } window) window.Page = new NavigationPage(new Planner(day));
            }, bg == Bg));
        }
        form.Add(Divider());
        form.Add(Txt(L("Android permissions","Разрешения на Android"), 19, Ink, true));
        form.Add(Control(L("Notifications","Известия"), Reminders.OpenNotifications));
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            form.Add(Control(L("Alarms & reminders","Аларми и напомняния"), Reminders.OpenSettings));
        if (OperatingSystem.IsAndroidVersionAtLeast(34))
            form.Add(Control(L("Full-screen alarms","Аларми на цял екран"), Reminders.OpenFullScreen));
        form.Add(Divider());
        form.Add(Control(L("Privacy policy","Поверителност"), async () =>
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("privacy.html");
            using var reader = new StreamReader(stream);
            var html = await reader.ReadToEndAsync();
            var start = Bg ? html.LastIndexOf("<h1>", StringComparison.Ordinal) : html.IndexOf("<h1>", StringComparison.Ordinal);
            var end = html.IndexOf(Bg ? "</section>" : "<section", start, StringComparison.Ordinal);
            var policy = new ContentPage { BackgroundColor = Cream };
            NavigationPage.SetHasNavigationBar(policy, false);
            var text = Txt("", 16);
            text.TextType = TextType.Html;
            text.Text = html[start..end];
            var back = IconButton("close", 24, 48, L("Close","Затвори"), async () => await Navigation.PopAsync());
            back.HorizontalOptions = LayoutOptions.Start;
            policy.Content = new ScrollView { Content = new VerticalStackLayout
                { Padding = 22, Children = { back, text } } };
            await Navigation.PushAsync(policy);
        }));
        page.Content = new ScrollView { Content = form };
        await Navigation.PushAsync(page);
    }
}

