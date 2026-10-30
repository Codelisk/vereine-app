namespace Vereine.App;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

#if ANDROID
    /// <summary>
    /// Die Zurück-Taste erreicht die WebView nicht von selbst. Auf den Wurzelseiten verlässt sie die App: Dahinter liegen
    /// nur Schritte, von denen die Layouts sofort wieder zurückleiten.
    /// </summary>
    protected override bool OnBackButtonPressed()
    {
        if (BlazorWebView.Handler?.PlatformView is Android.Webkit.WebView { Url: { } url } web
            && web.CanGoBack()
            && new Uri(url).AbsolutePath is not ("/" or "/einstieg"))
        {
            web.GoBack();
            return true;
        }

        return base.OnBackButtonPressed();
    }
#endif
}
