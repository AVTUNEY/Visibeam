using System.Globalization;
using Visibeam.Domain.Reporting;

namespace Visibeam.Components.Formatting;

public sealed class ReportFormat(CultureInfo culture, TimeZoneInfo zone, DurationUnits units)
{
    private const string NoValue = "–";
    private const string NoBreak = "\u00A0";
    private const double SmallestChange = 0.0005;
    private const int CompactFrom = 100_000;
    private const string Fraction = "#,##0.##";
    private const string LongFraction = "#,##0.####";
    private const int BytesPerUnit = 1024;
    private const int SecondsPerMinute = 60;
    private const int SecondsPerHour = 3600;

    private static readonly string[] _byteUnits = ["B", "KB", "MB", "GB", "TB"];

    public string Number(long value) => value.ToString("N0", culture);

    public string Compact(long value) => Math.Abs(value) switch
    {
        >= 1_000_000_000 => Scaled(value, 1_000_000_000, units.Billion),
        >= 1_000_000 => Scaled(value, 1_000_000, units.Million),
        >= CompactFrom => Scaled(value, 1_000, units.Thousand),
        _ => Number(value),
    };

    public string Compact(double? value) => value switch
    {
        null => NoValue,
        { } large when Math.Abs(large) >= CompactFrom => Compact((long)large),
        { } small => Number(small),
    };

    public string Number(double? value) => value is { } number ? number.ToString(Math.Abs(number) < 1 ? LongFraction : Fraction, culture) : NoValue;

    public string Money(decimal? amount, string currency) => amount is { } value
        ? Priced(value.ToString($"N{CurrencyStyle.Of(currency).Decimals}", culture), currency)
        : NoValue;

    public string CompactMoney(decimal? amount, string currency) => amount is { } value && Math.Abs(value) >= CompactFrom
        ? Priced(Compact((long)value), currency)
        : Money(amount, currency);

    public string Bytes(long bytes)
    {
        var (value, unit) = ((double)bytes, 0);
        for (; value >= BytesPerUnit && unit < _byteUnits.Length - 1; unit++)
        {
            value /= BytesPerUnit;
        }

        return $"{value.ToString(unit == 0 || value >= 100 ? "0" : "0.#", culture)}{NoBreak}{_byteUnits[unit]}";
    }

    public string Percent(double? value, int decimals = 0) =>
        value is { } share ? (share * 100).ToString($"N{decimals}", culture) + "%" : NoValue;

    public string Duration(double? seconds)
    {
        if (seconds is not { } total)
        {
            return NoValue;
        }

        var whole = (long)Math.Round(total, MidpointRounding.AwayFromZero);
        return whole switch
        {
            < SecondsPerMinute => $"{whole}{units.Second}",
            < SecondsPerHour => $"{whole / SecondsPerMinute}{units.Minute} {whole % SecondsPerMinute:00}{units.Second}",
            _ => $"{Number(whole / SecondsPerHour)}{units.Hour} {whole % SecondsPerHour / SecondsPerMinute:00}{units.Minute}",
        };
    }

    public string Change(double? change) => change switch
    {
        null => "",
        { } value when double.IsInfinity(value) => "",
        { } value when Math.Abs(value) < SmallestChange => Percent(0),
        { } value => $"{(value < 0 ? "−" : "+")}{Percent(Math.Abs(value), Math.Abs(value) < 0.1 ? 1 : 0)}",
    };

    public string Difference(long value) => value == 0 ? Number(0) : $"{(value < 0 ? "−" : "+")}{Number(Math.Abs(value))}";

    public string Points(double? difference) => difference is { } value
        ? Math.Abs(value) < SmallestChange ? $"0 {units.Points}" : $"{(value < 0 ? "−" : "+")}{Math.Abs(value * 100).ToString("N1", culture)} {units.Points}"
        : "";

    public string Bucket(DateTimeOffset at, BucketUnit unit)
    {
        var local = Local(at);
        return unit switch
        {
            BucketUnit.Minute or BucketUnit.Hour => local.ToString("t", culture),
            BucketUnit.Day => local.ToString(DayPattern, culture),
            BucketUnit.Month => local.ToString("MMM", culture),
            _ => local.ToString("yyyy", culture),
        };
    }

    public string Moment(DateTimeOffset at, BucketUnit unit)
    {
        var local = Local(at);
        return unit switch
        {
            BucketUnit.Minute or BucketUnit.Hour => $"{local.ToString("ddd", culture)} {local.ToString(DayPattern, culture)}, {local.ToString("t", culture)}",
            BucketUnit.Day => $"{local.ToString("ddd", culture)} {local.ToString(DayPattern, culture)}",
            BucketUnit.Month => local.ToString("Y", culture),
            _ => local.ToString("yyyy", culture),
        };
    }

    public string Time(DateTimeOffset at) => Local(at).ToString("t", culture);

    public string ExactTime(DateTimeOffset at) => Local(at).ToString("T", culture);

    public string Date(DateTimeOffset at) => Local(at).ToString("D", culture);

    public DateOnly LocalDate(DateTimeOffset at) => DateOnly.FromDateTime(Local(at));

    public string Hour(int hour) => new DateTime(1, 1, 1, hour, 0, 0).ToString(
        culture.DateTimeFormat.ShortTimePattern.Contains('H', StringComparison.Ordinal) ? "HH:mm" : "h tt", culture);

    public string Weekday(DayOfWeek day) => culture.DateTimeFormat.GetDayName(day);

    public string ShortWeekday(DayOfWeek day) => culture.DateTimeFormat.GetAbbreviatedDayName(day);

    public DayOfWeek FirstDayOfWeek => culture.DateTimeFormat.FirstDayOfWeek;

    public string Timestamp(DateTimeOffset at)
    {
        var local = Local(at);
        return $"{local.ToString(DayPattern, culture)} {local.ToString("yyyy", culture)}, {local.ToString("t", culture)}";
    }

    public string Date(DateOnly day) => $"{day.ToString(DayPattern, culture)} {day.ToString("yyyy", culture)}";

    public string Exact(decimal value) => value.ToString("#,0.####", culture);

    public string Span(DateRange range) => Span(Local(range.From), Local(range.Until.AddTicks(-1)));

    public string Days(DateOnly first, DateOnly last) => Span(first.ToDateTime(TimeOnly.MinValue), last.ToDateTime(TimeOnly.MinValue));

    private string Span(DateTime first, DateTime last)
    {
        if (first.Date == last.Date)
        {
            return $"{first.ToString(DayPattern, culture)} {first.Year}";
        }

        var from = first.Year == last.Year ? first.ToString(DayPattern, culture) : $"{first.ToString(DayPattern, culture)} {first.Year}";
        return $"{from} – {last.ToString(DayPattern, culture)} {last.Year}";
    }

    private string DayPattern => culture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal);

    private DateTime Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).DateTime;

    private string Priced(string number, string currency)
    {
        var style = CurrencyStyle.Of(currency);
        var isBefore = culture.NumberFormat.CurrencyPositivePattern is 0 or 2;
        return isBefore ? $"{style.Symbol}{(style.IsCode ? NoBreak : "")}{number}" : $"{number}{NoBreak}{style.Symbol}";
    }

    private string Scaled(long value, long scale, string suffix)
    {
        var scaled = (double)value / scale;
        return scaled.ToString(Math.Abs(scaled) < 100 ? "0.#" : "#,0", culture) + suffix;
    }
}
