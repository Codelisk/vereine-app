using Android.App;
using Android.Runtime;

namespace Vereine.App;

// Klartext-HTTP nur im Debug-Build: dort spricht die App mit der lokalen API. Der Release-Build geht nur ueber HTTPS.
#if DEBUG
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
