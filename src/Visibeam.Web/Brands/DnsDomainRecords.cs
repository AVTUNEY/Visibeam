using DnsClient;
using Visibeam.Storage.Branding;

namespace Visibeam.Web.Brands;

internal sealed partial class DnsDomainRecords(IDnsQuery dns, ILogger<DnsDomainRecords> logger) : IDomainRecords
{
    public async Task<IReadOnlyList<string>?> TextAsync(string name, CancellationToken cancellationToken)
    {
        try
        {
            var answer = await dns.QueryAsync(name, QueryType.TXT, cancellationToken: cancellationToken);
            return answer.HasError && answer.Header.ResponseCode != DnsHeaderResponseCode.NotExistentDomain
                ? null
                : [.. answer.Answers.TxtRecords().Select(static record => string.Concat(record.Text))];
        }
        catch (DnsResponseException exception)
        {
            LookupFailed(exception);
            return null;
        }
    }

    [LoggerMessage(3201, LogLevel.Warning, "A TXT record could not be looked up.")]
    private partial void LookupFailed(Exception exception);
}
