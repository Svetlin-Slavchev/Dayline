using Android.Graphics;
using Android.Text;
using Android.Text.Style;
using Android.Widget;
using Microsoft.Maui.Platform;

namespace Dayline;

public partial class Planner
{
    const string BulgarianLetters = "АБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЬЮЯЍабвгдежзийклмнопрстуфхцчшщъьюяѝ";

    static void StyleWeekday(Label label, double? dotSize = null)
    {
        if (string.IsNullOrEmpty(label.Text)) return;
        var title = label.Text[..^1];
        if (label.Handler?.PlatformView is not TextView text) return;

        // Apply after MAUI maps the font. Keep the word in one shaping run.
        var face = OperatingSystem.IsAndroidVersionAtLeast(28)
            ? Typeface.Create(Typeface.Default, 450, false)
            : Typeface.Default;
        using var probe = new Android.Graphics.Paint();
        probe.SetTypeface(face);
        text.Typeface = BulgarianLetters.All(ch => probe.HasGlyph(ch.ToString()))
            ? face : Typeface.Default;
        text.LetterSpacing = -0.083f;

        using var value = new SpannableString(title + ".");
        const SpanTypes flags = SpanTypes.ExclusiveExclusive;
        value.SetSpan(new ForegroundColorSpan(Accent.ToPlatform()), title.Length, title.Length + 1, flags);
        value.SetSpan(new StyleSpan(TypefaceStyle.Bold), title.Length, title.Length + 1, flags);
        value.SetSpan(new RelativeSizeSpan((float)(1.12 * (dotSize ?? label.FontSize) / label.FontSize)), title.Length, title.Length + 1, flags);
        text.SetText(value, TextView.BufferType.Spannable);
    }
}

