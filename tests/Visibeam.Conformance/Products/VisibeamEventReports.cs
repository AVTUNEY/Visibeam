using System.Globalization;
using Visibeam.Analytics.Events;
using Visibeam.Analytics.Properties;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamEventReports(TenantSession session, ReportScope scope, BucketUnit unit, BucketLabels labels, CancellationToken cancellationToken)
{
    private const int MostRows = 100;

    private readonly EventFacts _facts = new();

    public async Task<EventFacts> ReadAsync(EventRequest request)
    {
        var totals = await EventTotalsQuery.RunAsync(session, scope, request.Event, cancellationToken);
        _facts.Add("events.total", totals.Events);
        _facts.Add("events.visitors", totals.Visitors);
        _facts.Add("events.visits", totals.Visits);
        _facts.Add("events.names", totals.Names);
        var log = await EventLogQuery.RunAsync(session, scope, new(new(1, MostRows), Name: request.Event), cancellationToken);
        _facts.Add("log.total", log.Total);
        foreach (var (row, index) in log.Rows.Select(static (row, index) => (row, index)))
        {
            _facts.Add($"log[{index + 1}]", row.Name ?? row.Path);
        }

        if (request.Event is null)
        {
            await AddNamesAsync();
        }
        else
        {
            await AddPropertiesAsync(PropertySubject.Events(request.Event), request.Properties);
        }

        return _facts;
    }

    private async Task AddNamesAsync()
    {
        foreach (var name in await EventNamesQuery.RunAsync(session, scope, MostRows, cancellationToken))
        {
            _facts.Add($"event[{name.Name}]", name.Events);
            foreach (var (label, point) in Labelled(await EventSeriesQuery.RunAsync(session, scope, name.Name, unit, cancellationToken), static point => point.At))
            {
                _facts.Add($"event[{name.Name}, {label}]", point.Events);
            }
        }
    }

    private async Task AddPropertiesAsync(PropertySubject subject, IReadOnlyList<PropertyKey> keys)
    {
        var totals = await PropertyTotalsQuery.RunAsync(session, scope, subject, cancellationToken);
        _facts.Add("properties.events", totals.Holders);
        _facts.Add("properties.names", totals.Names);
        _facts.Add("properties.values", totals.Values);
        foreach (var name in await PropertyNamesQuery.RunAsync(session, scope, subject, cancellationToken))
        {
            _facts.Name(name.Key, name.Kind, name.Count);
        }

        foreach (var key in keys)
        {
            await (key.Kind switch
            {
                PropertyKind.Number => AddNumbersAsync(subject, key),
                PropertyKind.Date => AddDatesAsync(subject, key),
                _ => AddValuesAsync(subject, key),
            });
        }

        await AddRowsAsync(subject);
    }

    private async Task AddNumbersAsync(PropertySubject subject, PropertyKey key)
    {
        var numbers = await NumberQuery.TotalsAsync(session, scope, subject, key.Name, cancellationToken);
        _facts.Add($"{key.Name}.sum", Exact(numbers.Sum));
        _facts.Add($"{key.Name}.average", Exact(numbers.Average));
        _facts.Add($"{key.Name}.median", Exact(numbers.Median));
        _facts.Add($"{key.Name}.largest", Exact(numbers.Maximum));
        _facts.Add($"{key.Name}.smallest", Exact(numbers.Minimum));
        foreach (var (label, point) in Labelled(await NumberQuery.SeriesAsync(session, scope, subject, key.Name, unit, cancellationToken), static point => point.At))
        {
            _facts.Add($"{key.Name}.sum[{label}]", Exact(point.Statistics.Sum));
            _facts.Add($"{key.Name}.average[{label}]", Exact(point.Statistics.Average));
        }
    }

    private async Task AddDatesAsync(PropertySubject subject, PropertyKey key)
    {
        var dates = await DateQuery.RunAsync(session, scope, subject, key.Name, cancellationToken);
        var names = labels.FromInstants(dates.Points.Select(static point => point.At), scope.TimeZone, dates.Unit);
        foreach (var (label, point) in names.Zip(dates.Points))
        {
            _facts.Value(key.Name, label, point.Count);
        }
    }

    private async Task AddValuesAsync(PropertySubject subject, PropertyKey key)
    {
        var breakdown = await PropertyBreakdownQuery.RunAsync(session, scope, subject, key, MostRows, cancellationToken);
        _facts.Add($"{key.Name}.values", breakdown.Total);
        foreach (var row in breakdown.Rows)
        {
            _facts.Value(key.Name, row.Value, row.Count);
            var series = await PropertySeriesQuery.RunAsync(session, scope, subject, key, row.Value, unit, cancellationToken);
            foreach (var (label, point) in Labelled(series, static point => point.At))
            {
                _facts.Bucket(key.Name, row.Value, label, point.Count);
            }
        }
    }

    private async Task AddRowsAsync(PropertySubject subject)
    {
        var table = await PropertyTableQuery.RunAsync(session, scope, subject, new(1, MostRows), cancellationToken);
        _facts.Add("rows.total", table.Total);
        foreach (var (row, index) in table.Rows.Select(static (row, index) => (row, index)))
        {
            foreach (var property in row.Properties)
            {
                _facts.Cell(index + 1, property.Key, Cell(property));
            }
        }
    }

    private string Cell(EventProperty property) => property switch
    {
        { Number: { } number } => EventFacts.Text(number),
        { Date: { } date } => TimeZoneInfo.ConvertTime(date, TimeZoneInfo.FindSystemTimeZoneById(scope.TimeZone))
            .ToString(ReferenceEventReports.CellDate, CultureInfo.InvariantCulture),
        _ => property.Text ?? "",
    };

    private IEnumerable<(string Label, T Point)> Labelled<T>(IReadOnlyList<T> points, Func<T, DateTimeOffset> moment) =>
        labels.FromInstants(points.Select(moment), scope.TimeZone, unit).Zip(points);

    private static decimal Exact(double? number) => (decimal)(number ?? 0);
}
