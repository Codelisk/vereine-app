using System.Threading.Channels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebView;
using Microsoft.Extensions.FileProviders;
using Microsoft.JSInterop;
using Vereine.App.Infrastructure;

namespace Vereine.App.Tests;

/// <summary>
/// Die WebView der App ohne Gerät: Der Test schickt die Nachrichten, die sonst blazor.webview.js schickt. Reflection-JSON
/// ist im csproj aus, wie in der veröffentlichten App (docs/adr/0002-nativeaot.md).
/// </summary>
public sealed class WebViewStartTests
{
    /// <summary>Einmal je Prozess wie in der App: Nach der ersten Nachricht sind die Optionen der WebView gesperrt.</summary>
    private static readonly ServiceProvider Services = BuildServices();

    [Fact]
    public async Task Erste_Seite_erscheint()
    {
        await using var app = await Open<Start>();

        await app.Next("RenderBatch");
    }

    [Fact]
    public async Task Navigation_zur_naechsten_Seite_kommt_an()
    {
        await using var app = await Open<GoesToLogin>();

        await app.Next("Navigate", "anmelden");
    }

    [Fact]
    public async Task Zurueck_erreicht_den_Verlauf_der_Seite()
    {
        await using var app = await Open<GoesBack>();
        await app.Next("RenderBatch");
        app.Receive("""__bwv:["OnRenderCompleted",1,null]""");

        await app.Next("BeginInvokeJS", "history.back");
    }

    private static async Task<TestWebView> Open<TComponent>() where TComponent : IComponent
    {
        var app = new TestWebView(Services);
        await app.AddRootComponentAsync(typeof(TComponent), "#app", ParameterView.Empty);
        app.Receive("""__bwv:["AttachPage","app://0.0.0.1/","app://0.0.0.1/"]""");
        return app;
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddBlazorWebView();
        services.AddBlazorAotJson();
        return services.BuildServiceProvider();
    }

    private sealed class Start : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "Servus");
    }

    private sealed class GoesToLogin : ComponentBase
    {
        [Inject] public required NavigationManager Navigation { get; init; }

        protected override void OnInitialized() => Navigation.NavigateTo("anmelden");
    }

    private sealed class GoesBack : ComponentBase
    {
        [Inject] public required IJSRuntime Js { get; init; }

        protected override Task OnAfterRenderAsync(bool firstRender) => Js.GoBack();
    }

    private sealed class TestWebView(ServiceProvider services) : WebViewManager(
        services,
        Dispatcher.CreateDefault(),
        new Uri("app://0.0.0.1/"),
        new NullFileProvider(),
        new JSComponentConfigurationStore(),
        "index.html")
    {
        private readonly Channel<string> sent = Channel.CreateUnbounded<string>();

        public void Receive(string message) => MessageReceived(new Uri("app://0.0.0.1/"), message);

        /// <summary>Wartet, bis die Seite eine Nachricht dieser Art bekommt.</summary>
        public async Task Next(string kind, string content = "")
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var seen = new List<string>();
            try
            {
                while (true)
                {
                    var message = await sent.Reader.ReadAsync(timeout.Token);
                    if (message.StartsWith($"__bwv:[\"{kind}\"", StringComparison.Ordinal) && message.Contains(content, StringComparison.Ordinal))
                    {
                        return;
                    }

                    seen.Add(message[..Math.Min(message.Length, 300)]);
                }
            }
            catch (OperationCanceledException)
            {
                Assert.Fail($"Die WebView hat „{kind}“ {content} nicht geschickt, nur: {string.Join(" | ", seen)}");
            }
        }

        protected override void NavigateCore(Uri absoluteUri)
        {
        }

        protected override void SendMessage(string message) => sent.Writer.TryWrite(message);
    }
}
