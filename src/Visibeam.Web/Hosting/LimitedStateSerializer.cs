using System.Buffers;
using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace Visibeam.Web.Hosting;

public sealed class LimitedStateSerializer<T> : PersistentComponentStateSerializer<T>
{
    public const int LargestState = 256 * 1024;
    public const int LargestMessage = 2 * LargestState;

    public override void Persist(T value, IBufferWriter<byte> writer)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, JsonSerializerOptions.Web);
        writer.Write(json.Length <= LargestState ? json : "null"u8);
    }

    public override T Restore(ReadOnlySequence<byte> data)
    {
        var reader = new Utf8JsonReader(data);
        return JsonSerializer.Deserialize<T>(ref reader, JsonSerializerOptions.Web)!;
    }
}
