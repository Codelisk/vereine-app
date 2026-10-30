using System.Text.Json.Serialization;
using Shiny.Mediator.Http;

namespace Vereine.App.Api;

// Von Hand nach der OpenAPI-Beschreibung von vereine-api (README, Abschnitt API-Anbindung).
// Der Mediator-Generator erzeugt daraus die Handler, der JSON-Generator das AOT-taugliche JSON.

public sealed record RequestLoginCodeBody(string Email);

public sealed record LoginCodeResponse(DateTimeOffset ResendAt);

[Post("/login/code")]
public sealed class RequestLoginCode : IRequest<LoginCodeResponse>
{
    [Body]
    public RequestLoginCodeBody? Body { get; set; }
}

public sealed record VerifyLoginCodeBody(string Email, string Code, string? DisplayName);

public sealed record VerifyLoginCodeResponse(bool NameRequired, string? Token, DateTimeOffset? ExpiresAt);

[Post("/login/verify")]
public sealed class VerifyLoginCode : IRequest<VerifyLoginCodeResponse>
{
    [Body]
    public VerifyLoginCodeBody? Body { get; set; }
}

public sealed record AccountResponse(Guid Id, string Email, string DisplayName, DateTimeOffset CreatedAt);

[Get("/account")]
public sealed class GetAccount : IRequest<AccountResponse>;

[Delete("/session")]
public sealed class EndSession : IRequest<HttpResponseMessage>;

[ShinyJsonContext]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RequestLoginCodeBody))]
[JsonSerializable(typeof(LoginCodeResponse))]
[JsonSerializable(typeof(VerifyLoginCodeBody))]
[JsonSerializable(typeof(VerifyLoginCodeResponse))]
[JsonSerializable(typeof(AccountResponse))]
internal sealed partial class ApiJsonContext : JsonSerializerContext;
