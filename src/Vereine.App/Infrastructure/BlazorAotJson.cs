using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;

namespace Vereine.App.Infrastructure;

/// <summary>
/// Gibt der Blazor-WebView quellgeneriertes JSON (docs/adr/0002-nativeaot.md). Unter NativeAOT gibt es kein
/// Reflection-JSON; ohne diesen Schritt scheitert schon die erste Nachricht der Seite an <c>JsonElement[]</c>, und die
/// App bleibt weiß. Die Optionen der WebView und von <see cref="JSRuntime"/> sind nicht öffentlich, deshalb der Zugriff
/// über <see cref="UnsafeAccessorAttribute"/>: Er übersteht das Trimmen und schlägt beim Start sofort fehl, wenn ein
/// Paket-Update die Namen ändert. Entfällt, sobald die WebView das selbst mitbringt.
/// </summary>
internal static class BlazorAotJson
{
    private const string WebView = "Microsoft.AspNetCore.Components.WebView";

    /// <summary>Nach <c>AddMauiBlazorWebView</c> aufrufen: ersetzt dessen <see cref="IJSRuntime"/> durch denselben Typ mit Resolver.</summary>
    public static void AddBlazorAotJson(this IServiceCollection services)
    {
        MessageOptions(null).TypeInfoResolverChain.Insert(0, BlazorMessageJsonContext.Default);

        services.AddScoped<IJSRuntime>(_ =>
        {
            var runtime = NewWebViewRuntime();
            CallOptions((JSRuntime)runtime).TypeInfoResolverChain.Add(BlazorMessageJsonContext.Default);
            return (IJSRuntime)runtime;
        });
    }

    [UnsafeAccessor(UnsafeAccessorKind.StaticField, Name = "Options")]
    private static extern ref JsonSerializerOptions MessageOptions(
        [UnsafeAccessorType("Microsoft.AspNetCore.Components.JsonSerializerOptionsProvider, " + WebView)] object? type);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    [return: UnsafeAccessorType("Microsoft.AspNetCore.Components.WebView.Services.WebViewJSRuntime, " + WebView)]
    private static extern object NewWebViewRuntime();

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_JsonSerializerOptions")]
    private static extern JsonSerializerOptions CallOptions(JSRuntime runtime);
}

/// <summary>
/// Die Typen, die WebView und JS-Aufrufe tatsächlich verschicken (<c>IpcSender</c>, <c>IpcCommon</c>, <c>DotNetDispatcher</c>).
/// Eigene JS-Aufrufe mit weiteren Typen hier ergänzen.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(object))]
[JsonSerializable(typeof(object[]))]
[JsonSerializable(typeof(IEnumerable<object>))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(JsonElement[]))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(byte[]))]
[JsonSerializable(typeof(NavigationOptions))]
[JsonSerializable(typeof(JSCallResultType))]
[JsonSerializable(typeof(JSCallType))]
internal sealed partial class BlazorMessageJsonContext : JsonSerializerContext;
