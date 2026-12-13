using Microsoft.Extensions.Localization;
using Visibeam.Storage.Branding;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Brands;

internal static class BrandWords
{
    public static string? Of(BrandProblem problem, IStringLocalizer<Text> text) => problem == BrandProblem.None ? null : text[$"Brand{problem}"].Value;
}
