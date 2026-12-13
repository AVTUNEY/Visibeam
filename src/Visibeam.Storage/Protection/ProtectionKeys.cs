using Npgsql;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Protection;

public sealed class ProtectionKeys(WebDataSource database)
{
    public IReadOnlyList<string> Read()
    {
        using var command = database.Source.CreateCommand("select content from protection_keys order by created_at, name");
        using var reader = command.ExecuteReader();
        var found = new List<string>();
        while (reader.Read())
        {
            found.Add(reader.GetString(0));
        }

        return found;
    }

    public void Add(string name, string content)
    {
        using var command = database.Source.CreateCommand("insert into protection_keys (name, content) values ($1, $2)");
        command.Parameters.Add(new NpgsqlParameter { Value = name });
        command.Parameters.Add(new NpgsqlParameter { Value = content });
        command.ExecuteNonQuery();
    }
}
