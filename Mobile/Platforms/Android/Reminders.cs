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

    static PendingIntent Token(Guid id)
    {
        var intent = new Intent(Context, typeof(DueReceiver)).SetAction(id.ToString());
        return PendingIntent.GetBroadcast(Context, 0, intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
    }

    public static void Cancel(Guid id)
    {
        Manager.Cancel(Token(id));
        Notifications.Cancel(id.ToString(), 1);
    }

    public static void Schedule(Plan plan)
    {
        if (plan.Next(DateTime.Now) is not DateTime next) return;
        var when = new DateTimeOffset(next).ToUnixTimeMilliseconds();
        var token = Token(plan.Id);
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

    public static void Notify(Plan plan)
    {
        var sound = plan.Mode == Reminder.Alarm;
        var channel = new NotificationChannel(sound ? "alarms" : "silent",
            sound ? "Task alarms" : "Silent reminders",
            sound ? NotificationImportance.High : NotificationImportance.Low);
        if (sound)
        {
            var attrs = new AudioAttributes.Builder()!.SetUsage(AudioUsageKind.Alarm)!
                .SetContentType(AudioContentType.Sonification)!.Build();
            channel.SetSound(RingtoneManager.GetDefaultUri(RingtoneType.Alarm), attrs);
        }
        else channel.SetSound(null, null);
        Notifications.CreateNotificationChannel(channel);
        if (!Notifications.AreNotificationsEnabled()) return;
        var launch = Context.PackageManager!.GetLaunchIntentForPackage(Context.PackageName!);
        var tap = PendingIntent.GetActivity(Context, 0, launch!, PendingIntentFlags.Immutable);
        var notification = new Notification.Builder(Context, channel.Id!)!
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)!
            .SetContentTitle($"Dayline · {plan.Time:HH:mm}")!
            .SetContentText(plan.Title)!.SetAutoCancel(true)!.SetContentIntent(tap)!.Build();
        Notifications.Notify(plan.Id.ToString(), 1, notification);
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
        Reminders.Schedule(plan);
        Reminders.Notify(plan);
    }
}

[BroadcastReceiver(Exported = false)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionTimezoneChanged, Intent.ActionTimeChanged,
    Intent.ActionMyPackageReplaced, "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED" })]
public class RestoreReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent) => Reminders.Restore();
}

