using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Web;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Visibeam.Web.Tests.Providers;

internal sealed class FakeProvider : HttpMessageHandler
{
    public const string Issuer = "https://login.example";
    public const string Client = "dashboard-client";
    public const string Secret = "client-secret-for-tests";

    private readonly RSA _key = RSA.Create(2048);
    private readonly RSA _otherKey = RSA.Create(2048);
    private string? _nonce;
    private string? _challenge;

    public Dictionary<string, object> Claims { get; } = [];

    public JsonObject UserInformation { get; } = [];

    public bool SignsWithAnotherKey { get; set; }

    public bool SignsNothing { get; set; }

    public bool IsDown { get; set; }

    public Dictionary<string, string> Asked { get; private set; } = [];

    public Uri Answer(Uri question)
    {
        var query = HttpUtility.ParseQueryString(question.Query);
        Asked = query.AllKeys.ToDictionary(static name => name!, name => query[name]!, StringComparer.Ordinal);
        (_nonce, _challenge) = (Asked["nonce"], Asked["code_challenge"]);
        return new($"{Asked["redirect_uri"]}?code=the-code&state={Uri.EscapeDataString(Asked["state"])}");
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        IsDown ? new(HttpStatusCode.ServiceUnavailable) : request.RequestUri!.AbsolutePath switch
        {
            "/.well-known/openid-configuration" => Json(new JsonObject
            {
                ["issuer"] = Issuer,
                ["authorization_endpoint"] = $"{Issuer}/authorize",
                ["token_endpoint"] = $"{Issuer}/token",
                ["userinfo_endpoint"] = $"{Issuer}/people",
                ["jwks_uri"] = $"{Issuer}/keys",
            }),
            "/keys" => Json(Keys()),
            "/token" => await TokenAsync(request.Content!, cancellationToken),
            "/people" => Json((JsonObject)UserInformation.DeepClone()),
            _ => new(HttpStatusCode.NotFound),
        };

    protected override void Dispose(bool disposing)
    {
        _key.Dispose();
        _otherKey.Dispose();
        base.Dispose(disposing);
    }

    private static HttpResponseMessage Json(JsonObject content) => new(HttpStatusCode.OK) { Content = JsonContent.Create(content) };

    private JsonObject Keys()
    {
        var key = _key.ExportParameters(false);
        return new()
        {
            ["keys"] = new JsonArray(new JsonObject
            {
                ["kty"] = "RSA",
                ["use"] = "sig",
                ["kid"] = "one",
                ["n"] = Base64UrlEncoder.Encode(key.Modulus),
                ["e"] = Base64UrlEncoder.Encode(key.Exponent),
            }),
        };
    }

    private async Task<HttpResponseMessage> TokenAsync(HttpContent content, CancellationToken cancellationToken)
    {
        var form = HttpUtility.ParseQueryString(await content.ReadAsStringAsync(cancellationToken));
        var proof = Base64UrlEncoder.Encode(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(form["code_verifier"] ?? "")));
        if (form["code"] != "the-code" || form["client_secret"] != Secret || proof != _challenge)
        {
            return new(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { error = "invalid_grant" }) };
        }

        var now = TimeProvider.System.GetUtcNow().UtcDateTime;
        var claims = new Dictionary<string, object>
        {
            ["iss"] = Issuer,
            ["aud"] = Client,
            ["nonce"] = _nonce!,
            ["iat"] = EpochTime.GetIntDate(now),
            ["exp"] = EpochTime.GetIntDate(now.AddMinutes(5)),
        };
        foreach (var (name, value) in Claims)
        {
            claims[name] = value;
        }

        var token = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Claims = claims,
            SigningCredentials = SignsNothing ? null : new(new RsaSecurityKey(SignsWithAnotherKey ? _otherKey : _key) { KeyId = "one" }, SecurityAlgorithms.RsaSha256),
        });
        return Json(new() { ["id_token"] = token, ["access_token"] = "an-access-token", ["token_type"] = "Bearer", ["expires_in"] = 300 });
    }
}
