using Microsoft.Extensions.DependencyInjection;
using Shiny.Extensions.Stores;

namespace Vereine.App.Infrastructure;

/// <summary>Das Token der Sitzung, im sicheren Speicher des Geraets (Android: verschluesselt, iOS: Schluesselbund).</summary>
public sealed class SessionStore([FromKeyedServices(StoreKeys.Secure)] IKeyValueStore secure)
{
    private const string Key = "session-token";

    public string? Token { get; private set; } = secure.Get<string>(Key);

    public void Save(string token)
    {
        secure.Set(Key, token);
        Token = token;
    }

    public void Clear()
    {
        secure.Remove(Key);
        Token = null;
    }
}
