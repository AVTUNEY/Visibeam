using Microsoft.AspNetCore.Mvc;
using Visibeam.Web.Features.Campaigns;

namespace Visibeam.Web.Api.Reports;

internal sealed record CampaignQuery : TableQuery
{
    [FromQuery(Name = "by")]
    public Code<CampaignView>? View { get; init; }
}
