using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Visibeam.Web.Api;

internal sealed class MoneyConverter : JsonConverter<decimal>
{
    private const string Format = "0.00######";

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        decimal.TryParse(reader.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : throw new JsonException();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}
