using System.Net;
using Vereine.App.Api;

namespace Vereine.App.Infrastructure;

public enum LoginStep
{
    Rejected,
    NameRequired,
    Done,
}

/// <summary>
/// Die laufende Anmeldung ueber die Schritte hinweg. Fehlertexte stehen hier, weil der Mediator-Handler bei einer
/// Ablehnung nur den Statuscode weitergibt, nicht die Meldung der API.
/// </summary>
public sealed class LoginFlow(IMediator mediator, SessionStore session)
{
    public const string Unavailable = "Das hat gerade nicht geklappt. Versuch es gleich nochmal.";

    /// <summary>Woher die Anmeldung kam, „anmelden“ oder „registrieren“: dorthin führt der Weg zurück.</summary>
    public string StartPath { get; set; } = "anmelden";

    public string Email { get; private set; } = "";
    public string Code { get; private set; } = "";
    public DateTimeOffset ResendAt { get; private set; }
    public string? Error { get; private set; }

    /// <summary>Jeder Schritt beginnt ohne die Meldung des vorherigen.</summary>
    public void ClearError() => Error = null;

    public async Task<bool> RequestCode(string email)
    {
        Error = null;
        try
        {
            var (_, response) = await mediator.Request(new RequestLoginCode { Body = new(email) });
            Email = email;
            ResendAt = response.ResendAt;
            return true;
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.BadRequest)
        {
            Error = "Bitte eine E-Mail-Adresse wie name@beispiel.at eingeben.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutException)
        {
            Error = Unavailable;
        }

        return false;
    }

    public async Task<LoginStep> Verify(string code, string? displayName)
    {
        Error = null;
        try
        {
            var (_, response) = await mediator.Request(new VerifyLoginCode { Body = new(Email, code, displayName) });
            if (response.Token is not { } token)
            {
                Code = code;
                Error = displayName is null ? null : "Bitte gib deinen Namen ein.";
                return LoginStep.NameRequired;
            }

            session.Save(token);
            Email = "";
            Code = "";
            return LoginStep.Done;
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.BadRequest)
        {
            Error = "Der Code stimmt nicht oder ist abgelaufen.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutException)
        {
            Error = Unavailable;
        }

        return LoginStep.Rejected;
    }
}
