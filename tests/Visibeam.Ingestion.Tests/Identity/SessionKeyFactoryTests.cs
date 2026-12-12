using System.Net;
using Visibeam.Ingestion.Identity;

namespace Visibeam.Ingestion.Tests.Identity;

public sealed class SessionKeyFactoryTests
{
    private static readonly IPAddress _address = IPAddress.Parse("203.0.113.7");
    private static readonly DateTimeOffset _endOfMarch = new(2026, 3, 31, 23, 59, 59, TimeSpan.Zero);

    [Fact]
    public void Create_IsStableWithinTheMonthAndChangesAfterIt()
    {
        var keys = Factory(SaltRotation.Monthly);

        Assert.Equal(Key(keys, _endOfMarch.AddDays(-30)), Key(keys, _endOfMarch));
        Assert.NotEqual(Key(keys, _endOfMarch), Key(keys, _endOfMarch.AddSeconds(1)));
    }

    [Fact]
    public void SaltPeriod_FollowsUtc_WhateverTheOffset()
    {
        var inTbilisi = new DateTimeOffset(2026, 4, 1, 2, 0, 0, TimeSpan.FromHours(4));

        Assert.Equal(Key(Factory(SaltRotation.Monthly), _endOfMarch), Key(Factory(SaltRotation.Monthly), inTbilisi));
    }

    [Fact]
    public void Create_SeparatesSitesAddressesAndAgents()
    {
        var keys = Factory(SaltRotation.Never);
        var site = Guid.NewGuid();
        Guid[] all =
        [
            keys.Create(site, _address, "a", null, _endOfMarch),
            keys.Create(Guid.NewGuid(), _address, "a", null, _endOfMarch),
            keys.Create(site, IPAddress.Parse("203.0.113.8"), "a", null, _endOfMarch),
            keys.Create(site, _address, "b", null, _endOfMarch),
        ];

        Assert.Equal(all.Length, all.Distinct().Count());
    }

    [Fact]
    public void Create_UsesTheClientSaltOnlyWhenAllowed()
    {
        var site = Guid.NewGuid();
        var strict = Factory(SaltRotation.Never);
        var open = new SessionKeyFactory(new byte[32], SaltRotation.Never, allowClientSalt: true);

        Assert.Equal(strict.Create(site, _address, "a", "x", _endOfMarch), strict.Create(site, _address, "a", "y", _endOfMarch));
        Assert.NotEqual(open.Create(site, _address, "a", "x", _endOfMarch), open.Create(site, _address, "a", "y", _endOfMarch));
    }

    private static SessionKeyFactory Factory(SaltRotation rotation) => new(new byte[32], rotation, allowClientSalt: false);

    private static Guid Key(SessionKeyFactory keys, DateTimeOffset moment) => keys.Create(Guid.Empty, _address, "agent", null, moment);
}
