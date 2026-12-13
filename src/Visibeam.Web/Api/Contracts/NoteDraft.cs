namespace Visibeam.Web.Api.Contracts;

internal sealed record NoteDraft(string Text, DateOnly Day, TimeOnly? Time = null, string? Zone = null);
