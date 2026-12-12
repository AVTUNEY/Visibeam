using Npgsql;
using NpgsqlTypes;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkCopy(NpgsqlBinaryImporter importer)
{
    public BulkCopy Row()
    {
        importer.StartRow();
        return this;
    }

    public BulkCopy Id(Guid value)
    {
        importer.Write(value, NpgsqlDbType.Uuid);
        return this;
    }

    public BulkCopy Small(short value)
    {
        importer.Write(value, NpgsqlDbType.Smallint);
        return this;
    }

    public BulkCopy Whole(int value)
    {
        importer.Write(value, NpgsqlDbType.Integer);
        return this;
    }

    public BulkCopy Moment(long ticks)
    {
        importer.Write(new DateTime(ticks, DateTimeKind.Utc), NpgsqlDbType.TimestampTz);
        return this;
    }

    public BulkCopy Number(decimal? value)
    {
        if (value is null)
        {
            importer.WriteNull();
        }
        else
        {
            importer.Write(value.Value, NpgsqlDbType.Numeric);
        }

        return this;
    }

    public BulkCopy Text(string? value)
    {
        if (value is null)
        {
            importer.WriteNull();
        }
        else
        {
            importer.Write(value, NpgsqlDbType.Text);
        }

        return this;
    }
}
