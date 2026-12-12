namespace Visibeam.Ingestion.Payloads;

public sealed record PayloadProblem(string Code, string Message)
{
    public static PayloadProblem MissingSite { get; } = new("site_required", "The payload needs a site id.");

    public static PayloadProblem UnknownSite { get; } = new("site_unknown", "No site has this id.");

    public static PayloadProblem UnknownKind { get; } = new("kind_unknown", "The kind must be view, event or identify.");

    public static PayloadProblem NameRequired { get; } = new("name_required", "An event needs a name.");

    public static PayloadProblem InvalidUrl { get; } = new("url_invalid", "The address is neither a full URL nor a path.");

    public static PayloadProblem InvalidHost { get; } = new("host_invalid", "The host is not a valid hostname.");

    public static PayloadProblem InvalidTime { get; } = new("time_invalid", "The time is too far in the past or in the future.");

    public static PayloadProblem ServerSideFieldsDisabled { get; } =
        new("server_fields_disabled", "This installation does not accept an explicit time, address or user agent.");

    public static PayloadProblem PropertiesNotAnObject { get; } = new("properties_invalid", "Properties must be a JSON object.");

    public static PayloadProblem PropertiesTooDeep { get; } = new("properties_too_deep", "Properties are nested too deeply.");

    public static PayloadProblem TooManyProperties { get; } = new("properties_too_many", "The payload has too many properties.");

    public static PayloadProblem NumberOutOfRange { get; } = new("number_out_of_range", "A number is too large to store.");
}
