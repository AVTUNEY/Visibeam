using Npgsql;
using NpgsqlTypes;

namespace Visibeam.Storage.Events;

internal sealed class RowWriter(NpgsqlBinaryImporter importer, CancellationToken cancellationToken)
{
    public Task StartAsync() => importer.StartRowAsync(cancellationToken);

    public Task WriteAsync(Guid value) => importer.WriteAsync(value, NpgsqlDbType.Uuid, cancellationToken);

    public Task WriteAsync(short value) => importer.WriteAsync(value, NpgsqlDbType.Smallint, cancellationToken);

    public Task WriteAsync(DateTimeOffset value) => importer.WriteAsync(value.UtcDateTime, NpgsqlDbType.TimestampTz, cancellationToken);

    public Task WriteAsync(string? value) =>
        value is null ? importer.WriteNullAsync(cancellationToken) : importer.WriteAsync(value, NpgsqlDbType.Text, cancellationToken);

    public Task WriteAsync(decimal? value) =>
        value is null ? importer.WriteNullAsync(cancellationToken) : importer.WriteAsync(value.Value, NpgsqlDbType.Numeric, cancellationToken);

    public Task WriteAsync(double? value) =>
        value is null ? importer.WriteNullAsync(cancellationToken) : importer.WriteAsync(value.Value, NpgsqlDbType.Double, cancellationToken);

    public Task WriteAsync(bool value) => importer.WriteAsync(value, NpgsqlDbType.Boolean, cancellationToken);

    public Task WriteJsonAsync(string value) => importer.WriteAsync(value, NpgsqlDbType.Jsonb, cancellationToken);

    public Task WriteAsync(DateTimeOffset? value) => value is null ? importer.WriteNullAsync(cancellationToken) : WriteAsync(value.Value);
}
