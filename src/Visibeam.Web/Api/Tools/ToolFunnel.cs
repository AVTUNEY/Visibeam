using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Api.Tools;

internal sealed record ToolFunnel(Funnel Funnel, FunnelNumbers Now, FunnelNumbers? Before);
