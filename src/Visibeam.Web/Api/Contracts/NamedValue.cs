using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Contracts;

internal sealed record NamedValue(FilterField Field, string Value, string Name);
