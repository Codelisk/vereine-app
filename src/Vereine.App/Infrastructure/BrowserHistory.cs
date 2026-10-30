using Microsoft.JSInterop;

namespace Vereine.App.Infrastructure;

public static class BrowserHistory
{
    /// <summary>Derselbe Weg wie die Zurück-Taste von Android, damit der Verlauf keine doppelten Schritte sammelt.</summary>
    public static async Task GoBack(this IJSRuntime js)
    {
        try
        {
            await js.InvokeVoidAsync("history.back");
        }
        catch (JSDisconnectedException)
        {
            // Die Seite ist schon weg, es gibt nichts mehr zurückzugehen.
        }
    }
}
