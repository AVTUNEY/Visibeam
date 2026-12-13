using Visibeam.Storage.Branding;

namespace Visibeam.Storage.Tests.Branding;

internal sealed class KnownRecords : IDomainRecords
{
    public Dictionary<string, IReadOnlyList<string>> Records { get; } = [];

    public bool IsDown { get; set; }

    public Task<IReadOnlyList<string>?> TextAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(IsDown ? null : Records.GetValueOrDefault(name) ?? []);
}
