using System.Security.Cryptography;

namespace Visibeam.Web.Hosting;

public static class SecurityHeaders
{
    private const string NonceKey = "script-nonce";
    private const int NonceBytes = 16;
    private const string OwnConnections = "connect-src 'self'";
    private const string NoFrames = "'none'";

    public static string ScriptNonce(this HttpContext context) => context.Items[NonceKey] as string ?? "";

    public static void AllowConnectionsTo(this HttpContext context, Uri address) => context.Response.Headers.ContentSecurityPolicy =
        context.Response.Headers.ContentSecurityPolicy.ToString().Replace(OwnConnections, $"{OwnConnections} {address.GetLeftPart(UriPartial.Authority)}", StringComparison.Ordinal);

    internal static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(NonceBytes));
        context.Items[NonceKey] = nonce;
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "same-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers.ContentSecurityPolicy = Policy(nonce, NoFrames);
        return next(context);
    });

    internal static void AllowFrames(this HttpContext context, IReadOnlyList<string> origins) =>
        context.Response.Headers.ContentSecurityPolicy = Policy(context.ScriptNonce(), origins.Count == 0 ? NoFrames : string.Join(' ', origins));

    private static string Policy(string nonce, string ancestors) =>
        $"default-src 'self'; script-src 'self' 'nonce-{nonce}'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; "
        + $"{OwnConnections}; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors {ancestors}";
}
