using Android.App;
using Android.Runtime;

namespace Dayline;

[Application]
public class MainApplication(IntPtr handle, JniHandleOwnership ownership)
    : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Android.OS.Bundle? state)
    {
        base.OnCreate(state);
        if (Window == null) return;
        Window.DecorView.SetBackgroundColor(Android.Graphics.Color.Rgb(250,249,245));
#pragma warning disable CA1422, CS0618
        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            Window.SetStatusBarColor(Android.Graphics.Color.Rgb(250,249,245));
#pragma warning restore CA1422, CS0618
        AndroidX.Core.View.WindowCompat.GetInsetsController(Window, Window.DecorView)!.AppearanceLightStatusBars = true;
    }
}




