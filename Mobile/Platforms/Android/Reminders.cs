using Android.App;
using Android.Content;
using Android.Media;
using Android.Provider;
using Uri = Android.Net.Uri;

namespace Dayline;

internal static class Reminders
{
    static Context Context => Android.App.Application.Context;
    static AlarmManager Manager => (AlarmManager)Context.GetSystemService(Android.Content.Context.AlarmService)!;
    static NotificationManager Notifications => (NotificationManager)Context.GetSystemService(Android.Content.Context.NotificationService)!;
    public static bool Exact => !OperatingSystem.IsAndroidVersionAtLeast(31) || Manager.CanScheduleExactAlarms();
    public static PlanStore Store => new(Path.Combine(FileSystem.AppDataDirectory, "plans.json"));

    public static void OpenSettings()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            Context.StartActivity(new Intent(Settings.ActionRequestScheduleExactAlarm,
                Uri.Parse("package:" + Context.PackageName)).AddFlags(ActivityFlags.NewTask));
    }

    static PendingIntent Token(Guid id, long ticks = 0)
    {
        var intent = new Intent(Context, typeof(DueReceiver)).SetAction(id.ToString()).PutExtra("due", ticks);
        return PendingIntent.GetBroadcast(Context, 0, intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
    }

    public static void Cancel(Guid id)
    {
        Manager.Cancel(Token(id));
        Notifications.Cancel(id.ToString(), 1);
        RefreshActiveGroups();
    }

    public static void Schedule(Plan plan)
    {
        if (plan.Next(DateTime.Now) is not DateTime next) return;
        var when = new DateTimeOffset(next).ToUnixTimeMilliseconds();
        var token = Token(plan.Id, next.Ticks);
        if (Exact)
        {
            try
            {
                Manager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, when, token);
                return;
            }
            catch (Java.Lang.SecurityException) { /* Access was revoked while scheduling. */ }
        }
        Manager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, when, token);
    }

    public static void Restore()
    {
        foreach (var plan in Store.Read())
        {
            Manager.Cancel(Token(plan.Id));
            Schedule(plan);
        }
    }


    public static event Action? Changed;
    public static event Action<DateTime>? GroupChanged;
    public static bool FullScreen => !OperatingSystem.IsAndroidVersionAtLeast(34) || Notifications.CanUseFullScreenIntent();

    public static void OpenFullScreen()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(34))
            Context.StartActivity(new Intent("android.settings.MANAGE_APP_USE_FULL_SCREEN_INTENT",
                Uri.Parse("package:" + Context.PackageName)).AddFlags(ActivityFlags.NewTask));
    }

    public static void OpenNotifications() =>
        Context.StartActivity(new Intent(Settings.ActionAppNotificationSettings)
            .PutExtra(Settings.ExtraAppPackage, Context.PackageName).AddFlags(ActivityFlags.NewTask));

    const int AlarmId = 2;
    static string Tag(DateTime due) => $"alarm:{due.Ticks}";

    static void RefreshActiveGroups()
    {
        foreach (var active in Notifications.GetActiveNotifications() ?? [])
        {
            if (active.Id != AlarmId || active.Tag is not string tag || !tag.StartsWith("alarm:")) continue;
            if (long.TryParse(tag[6..], out var ticks)) Refresh(new DateTime(ticks));
        }
    }

    static void Refresh(DateTime due)
    {
        var pending = AlarmActions.Pending(Store.Read(), due);
        if (pending.Count == 0) Notifications.Cancel(Tag(due), AlarmId);
        else Notify(pending[0], due, pending, true);
        GroupChanged?.Invoke(due);
    }

    public static bool Respond(DateTime due, int minutes, Guid? only = null)
    {
        var plans = Store.Read();
        var changed = AlarmActions.ApplyGroup(plans, due, DateTime.Now, minutes, only);
        if (changed.Count == 0) return false;
        try { Store.Save(plans); }
        catch (IOException) { return false; }
        foreach (var plan in plans.Where(p => changed.Contains(p.Id)))
        {
            Manager.Cancel(Token(plan.Id));
            Schedule(plan);
        }
        Refresh(due);
        Changed?.Invoke();
        return true;
    }

    public static void Deliver(Plan plan, DateTime due)
    {
        if (plan.Mode == Reminder.Notification)
        {
            Notify(plan, due, []);
            return;
        }

        due = AlarmActions.Minute(due);
        // Receivers are serialized on the Android main thread. All members
        // schedule their next occurrence, only the first one opens the UI.
        const string key = "recent-alarm-minutes";
        var recent = Preferences.Default.Get(key, "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (recent.Contains(Tag(due))) return;
        var pending = AlarmActions.Pending(Store.Read(), due);
        if (pending.Count == 0) return;
        Notify(plan, due, pending);
        Preferences.Default.Set(key, string.Join(",", recent.TakeLast(31).Append(Tag(due))));
    }

    static void Notify(Plan plan, DateTime due, List<Plan> pending, bool update = false)
    {
        if (!Notifications.AreNotificationsEnabled()) return;
        var alarm = plan.Mode == Reminder.Alarm;
        var title = alarm ? string.Join(" · ", pending.Select(p => p.Title)) : plan.Title;
        // Only one owner opens the alarm screen. In the foreground Android
        // supplies sound and shade controls without a second heads-up alert.
        var foreground = alarm && Platform.CurrentActivity is MainActivity { HasWindowFocus: true } main
            ? main : null;
        var channel = new NotificationChannel(
            foreground != null ? "ring-in-app-v1" : alarm ? "ring-v2" : "message-v2",
            foreground != null ? L($"Alarms while using {Language.AppName}", $"Аларми при отворен {Language.AppName}") :
                alarm ? L("Task alarms","Аларми") : L("Task notifications","Известия за задачи"),
            alarm && foreground == null ? NotificationImportance.High : NotificationImportance.Default);
        if (update)
        {
            var previous = Notifications.GetActiveNotifications()?.FirstOrDefault(n => n.Tag == Tag(due));
            if (previous?.Notification?.ChannelId is not string channelId) return;
            channel = Notifications.GetNotificationChannel(channelId) ?? channel;
        }
        var attrs = new AudioAttributes.Builder()!.SetUsage(alarm ? AudioUsageKind.Alarm : AudioUsageKind.Notification)!
            .SetContentType(AudioContentType.Sonification)!.Build();
        if (!update) channel.SetSound(RingtoneManager.GetDefaultUri(alarm ? RingtoneType.Alarm : RingtoneType.Notification), attrs);
        if (!update) Notifications.CreateNotificationChannel(channel);
        var builder = new Notification.Builder(Context, channel.Id!)!
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)!
            .SetContentTitle($"{Language.AppName} · {due:HH:mm}")!
            .SetContentText(title)!.SetOnlyAlertOnce(alarm)!
            .SetVisibility(NotificationVisibility.Private)!;
        const PendingIntentFlags flags = PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent;
        if (alarm)
        {
            var key = due.Ticks.ToString();
            var open = new Intent(Context, typeof(AlarmActivity)).SetAction(key)
                .AddFlags(ActivityFlags.NewTask | ActivityFlags.MultipleTask);
            var view = PendingIntent.GetActivity(Context, 0, open, flags)!;
            var stop = PendingIntent.GetBroadcast(Context, 0,
                new Intent(Context, typeof(AlarmActionReceiver)).SetAction(key), flags)!;
            builder.SetCategory(Notification.CategoryAlarm)!.SetContentIntent(view)!.SetOngoing(true)!
                .AddAction(new Notification.Action.Builder(null, pending.Count > 1 ? L("Stop all","Спри всички") : L("Stop","Спри"), stop).Build())!
                .AddAction(new Notification.Action.Builder(null, L("Snooze","Отложи"), view).Build());
            var expanded = new Android.Widget.RemoteViews(Context.PackageName, Resource.Layout.dayline_alarm);
            expanded.SetTextViewText(Resource.Id.alarm_title, $"{title} · {L("Snooze","Отложи")}");
            foreach (var (button, minutes, label) in new[] {
                (Resource.Id.delay_minutes, 10, L("10 min","10 мин")),
                (Resource.Id.delay_hour, 60, L("1 hour","1 час")),
                (Resource.Id.delay_day, 1440, L("1 day","1 ден")) })
            {
                expanded.SetTextViewText(button, label);
                var action = new Intent(Context, typeof(AlarmActionReceiver)).SetAction(key).PutExtra("minutes", minutes);
                expanded.SetOnClickPendingIntent(button, PendingIntent.GetBroadcast(Context, minutes, action, flags));
            }
            builder.SetStyle(new Notification.DecoratedCustomViewStyle());
            builder.SetCustomBigContentView(expanded);
            if (!update && foreground != null) foreground.StartActivity(open);
            else if (!update && FullScreen) builder.SetFullScreenIntent(view, true);
        }
        else
        {
            builder.SetGroup("dayline.tasks")!.SetGroupAlertBehavior(NotificationGroupAlertBehavior.Children);
            var launch = Context.PackageManager!.GetLaunchIntentForPackage(Context.PackageName!);
            builder.SetAutoCancel(true)!.SetContentIntent(PendingIntent.GetActivity(Context, 0, launch!, flags));
        }
        var notification = builder.Build()!;
        if (alarm) notification.Flags |= NotificationFlags.Insistent;
        if (alarm) Notifications.Notify(Tag(due), AlarmId, notification);
        else
        {
            Notifications.Notify(plan.Id.ToString(), 1, notification);
            var summary = new Notification.Builder(Context, channel.Id!)!
                .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)!
                .SetContentTitle(Language.AppName)!.SetGroup("dayline.tasks")!.SetGroupSummary(true)!
                .SetGroupAlertBehavior(NotificationGroupAlertBehavior.Children)!.Build();
            Notifications.Notify("summary", 3, summary);
        }
    }

    public static DateTime FromIntent(Intent? intent) =>
        long.TryParse(intent?.Action, out var ticks) ? new DateTime(ticks) : default;
}

[BroadcastReceiver(Exported = false)]
public class AlarmActionReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        var due = Reminders.FromIntent(intent);
        Reminders.Respond(due, intent?.GetIntExtra("minutes", 0) ?? 0);
    }
}
[BroadcastReceiver(Exported = false)]
public class DueReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (!Guid.TryParse(intent?.Action, out var id)) return;
        var plan = Reminders.Store.Read().Find(p => p.Id == id);
        if (plan == null) return;
        var due = new DateTime(intent!.GetLongExtra("due", 0));
        var day = DateOnly.FromDateTime(due);
        Reminders.Schedule(plan);
        if (plan.Includes(day) && !plan.Completed.Contains(day) && plan.Time == TimeOnly.FromDateTime(due))
            Reminders.Deliver(plan, due);
    }
}

[BroadcastReceiver(Exported = false)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionTimezoneChanged, Intent.ActionTimeChanged,
    Intent.ActionMyPackageReplaced, "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED" })]
public class RestoreReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent) => Reminders.Restore();
}






