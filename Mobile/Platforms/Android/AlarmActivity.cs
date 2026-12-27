using Android.App;
using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using AColor = Android.Graphics.Color;
using AButton = Android.Widget.Button;
using ARadio = Android.Widget.RadioButton;

namespace Dayline;

[Activity(Theme = "@android:style/Theme.Material.Light.NoActionBar", Exported = false,
    ExcludeFromRecents = true, TaskAffinity = "com.tiriron.dayline.alarm")]
public class AlarmActivity : Activity
{
    readonly Dictionary<Guid, Android.Widget.CheckBox> checks = new();
    DateTime due;

    protected override void OnCreate(Bundle? state)
    {
        base.OnCreate(state);
        due = Reminders.FromIntent(Intent);
        var tasks = AlarmActions.Pending(Reminders.Store.Read(), due);
        if (tasks.Count == 0) { Finish(); return; }
        Reminders.GroupChanged += UpdateGroup;
        if (OperatingSystem.IsAndroidVersionAtLeast(27))
        {
            SetShowWhenLocked(true);
            SetTurnScreenOn(true);
        }
        else
        {
#pragma warning disable CS0618, CA1422
            Window!.AddFlags(WindowManagerFlags.ShowWhenLocked | WindowManagerFlags.TurnScreenOn);
#pragma warning restore CS0618, CA1422
        }
        Window!.AddFlags(WindowManagerFlags.KeepScreenOn);
        var ink = AColor.Rgb(33,34,29);
        var orange = AColor.Rgb(255,96,46);
        int Dp(int n) => (int)(n * Resources!.DisplayMetrics!.Density);
        var body = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Vertical };
        body.SetPadding(Dp(30), Dp(56), Dp(30), Dp(54));
        body.SetGravity(GravityFlags.CenterVertical);
        var scroll = new Android.Widget.ScrollView(this) { FillViewport = true };
        scroll.SetBackgroundColor(AColor.Rgb(250,249,245));
        scroll.AddView(body);
        void Text(string value, int size, bool bold = false)
        {
            var label = new TextView(this) { Text = value, TextSize = size, Gravity = GravityFlags.Center };
            if (bold) label.SetTypeface(Android.Graphics.Typeface.DefaultBold, Android.Graphics.TypefaceStyle.Bold);
            label.SetTextColor(ink);
            label.SetPadding(0,Dp(6),0,Dp(10));
            body.AddView(label);
        }
        void ActionButton(string caption, AColor fill, Func<int> minutes)
        {
            var button = new AButton(this) { Text = caption, TextSize = 19 };
            button.SetAllCaps(false);
            button.SetTextColor(AColor.White);
            var shape = new Android.Graphics.Drawables.GradientDrawable();
            shape.SetColor(fill);
            shape.SetCornerRadius(Dp(28));
            button.Background = shape;
            button.Click += (_, _) =>
            {
                if (!Reminders.Respond(due, minutes()))
                    Toast.MakeText(this, L("Unable to update task","Неуспешна промяна на задачата"), ToastLength.Short)?.Show();
            };
            var layout = new LinearLayout.LayoutParams(-1, Dp(56));
            layout.SetMargins(0,Dp(16),0,Dp(16));
            body.AddView(button, layout);
        }
        Text(Language.AppName, 18);
        Text(due.ToString("HH:mm"), 28);
        if (tasks.Count == 1) Text(tasks[0].Title, 40, true);
        else foreach (var task in tasks)
        {
            var box = new Android.Widget.CheckBox(this)
            {
                Text = task.Title, TextSize = 32, Gravity = GravityFlags.CenterVertical,
                ButtonTintList = Android.Content.Res.ColorStateList.ValueOf(orange)
            };
            box.SetTypeface(Android.Graphics.Typeface.DefaultBold, Android.Graphics.TypefaceStyle.Bold);
            box.SetTextColor(ink);
            box.SetPadding(Dp(10), Dp(10), 0, Dp(10));
            box.Click += (_, _) =>
            {
                if (Reminders.Respond(due, 0, task.Id)) return;
                box.Checked = false;
                Toast.MakeText(this, L("Unable to update task","Неуспешна промяна на задачата"), ToastLength.Short)?.Show();
            };
            checks.Add(task.Id, box);
            body.AddView(box);
        }
        ActionButton(tasks.Count == 1 ? L("Stop","Спри") : L("Stop all","Спри всички"), ink, () => 0);
        Text(L("Snooze for","Отложи с"), 18);
        var group = new RadioGroup(this);
        int delay = 10;
        foreach (var (minutes, caption) in new[] { (10,L("10 minutes","10 минути")),
            (60,L("1 hour","1 час")), (1440,L("1 day","1 ден")) })
        {
            var option = new ARadio(this) { Text = caption, TextSize = 18, Id = Android.Views.View.GenerateViewId() };
            option.SetTextColor(ink);
            option.ButtonTintList = Android.Content.Res.ColorStateList.ValueOf(orange);
            option.CheckedChange += (_, e) => { if (e.IsChecked) delay = minutes; };
            group.AddView(option, new RadioGroup.LayoutParams(-1, Dp(48)));
            if (minutes == 10) group.Check(option.Id);
        }
        body.AddView(group);
        ActionButton(L("Snooze","Отложи"), orange, () => delay);
        SetContentView(scroll);
    }

    void UpdateGroup(DateTime changed)
    {
        if (changed != due) return;
        var pending = AlarmActions.Pending(Reminders.Store.Read(), due);
        if (pending.Count == 0) { Finish(); return; }
        foreach (var (id, box) in checks)
        {
            if (pending.Any(p => p.Id == id)) continue;
            box.Checked = true;
            box.Enabled = false;
            box.Alpha = 0.5f;
            box.PaintFlags |= Android.Graphics.PaintFlags.StrikeThruText;
        }
    }

    protected override void OnDestroy()
    {
        Reminders.GroupChanged -= UpdateGroup;
        base.OnDestroy();
    }
}

