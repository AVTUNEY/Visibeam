namespace Visibeam.Storage.Accounts;

public sealed record ProfileDraft(string Name, string Theme, string? Culture, string? TimeZone, DayOfWeek? FirstDayOfWeek, string? StandardRange);
