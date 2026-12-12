using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Visibeam.Conformance.Scenarios;

internal static class YamlFile
{
    private static readonly IDeserializer _deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .WithAttemptingUnquotedStringTypeDeserialization()
        .Build();

    public static T Load<T>(params string[] path) =>
        _deserializer.Deserialize<T>(File.ReadAllText(Path.Combine([AppContext.BaseDirectory, .. path])));
}
