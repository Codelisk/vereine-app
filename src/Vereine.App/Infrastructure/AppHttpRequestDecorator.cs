using System.Net.Http.Headers;
using Shiny.Mediator.Http;

namespace Vereine.App.Infrastructure;

/// <summary>
/// Ergaenzt jeden HTTP-Aufruf, den Shiny Mediator an vereine-api schickt, um App-Version, Geraet,
/// Sprache, Zeitzone und das Token der Sitzung.
/// </summary>
public sealed class AppHttpRequestDecorator(IPlatform platform, SessionStore session) : IHttpRequestDecorator
{
    public Task Decorate(HttpRequestMessage httpMessage, IMediatorContext context, CancellationToken cancellationToken)
    {
        httpMessage.Headers.UserAgent.ParseAdd($"{platform.ApplicationIdentifier ?? "vereine"}/{platform.AppVersion} ({platform.Platform}; {platform.DeviceModel}; {platform.DeviceManufacturer})");
        httpMessage.Headers.Add("X-Device-Locale", platform.CurrentCulture.Name);
        httpMessage.Headers.Add("X-Device-Timezone", platform.CurrentTimeZone.Id);

        if (session.Token is { } token)
        {
            httpMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return Task.CompletedTask;
    }
}
