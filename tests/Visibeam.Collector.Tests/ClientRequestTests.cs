using System.Net;
using Microsoft.AspNetCore.Http;
using Visibeam.Collector.Collecting;
using Visibeam.Domain.Networks;
using Visibeam.Ingestion;
using Visibeam.Ingestion.Enrichment;

namespace Visibeam.Collector.Tests;

public sealed class ClientRequestTests
{
    [Theory]
    [InlineData("CF-IPCountry", "CF-Region-Code", "CF-IPCity", "Zürich")]
    [InlineData("X-Vercel-IP-Country", "X-Vercel-IP-Country-Region", "X-Vercel-IP-City", "Z%C3%BCrich")]
    [InlineData("CloudFront-Viewer-Country", "CloudFront-Viewer-Country-Region", "CloudFront-Viewer-City", "Zürich")]
    public void Origin_ReadsThePlaceOfATrustedNetwork(string country, string region, string city, string cityValue) =>
        Assert.Equal(new Place("CH", "CH-ZH", "Zürich"), Place("10.0.0.2", true, (country, "CH"), (region, "ZH"), (city, cityValue)));

    [Fact]
    public void Origin_IgnoresPlacesFromStrangersUnknownCountriesAndWhenSwitchedOff()
    {
        Assert.Null(Place("198.51.100.7", true, ("CF-IPCountry", "CH")));
        Assert.Null(Place("10.0.0.2", false, ("CF-IPCountry", "CH")));
        Assert.Null(Place("10.0.0.2", true, ("CF-IPCountry", "T1")));
        Assert.Null(Place("10.0.0.2", true));
    }

    private static Place? Place(string peer, bool isAccepted, params (string Name, string Value)[] headers)
    {
        var options = new CollectionOptions { AcceptPlaceHeaders = isAccepted };
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
        foreach (var (name, value) in headers)
        {
            context.Request.Headers[name] = value;
        }

        return new ClientRequest(new(new(PrivateNetworks.All)), options).Origin(context).EdgePlace;
    }
}
