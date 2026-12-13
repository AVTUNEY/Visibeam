namespace Visibeam.Ingestion.Payloads;

public sealed record PayloadProblem(string Code, string Message)
{
    public static PayloadProblem MissingSite { get; } = new("site_required", "The payload needs a site id.");

    public static PayloadProblem UnknownSite { get; } = new("site_unknown", "No site has this id.");

    public static PayloadProblem UnknownKind { get; } = new("kind_unknown", "The kind must be view, event, identify, vitals or error.");

    public static PayloadProblem NameRequired { get; } = new("name_required", "An event needs a name.");

    public static PayloadProblem NoVitals { get; } = new("vitals_required", "The payload needs at least one valid measurement.");

    public static PayloadProblem ErrorRequired { get; } = new("error_required", "The payload needs an error with a name or a message.");

    public static PayloadProblem TooManyErrors { get; } = new("errors_too_many", "The site sent too many errors in this minute.");

    public static PayloadProblem QuotaReached { get; } =
        new("quota_reached", "The workspace has used up the events of its plan for this month. The event was not stored.");

    public static PayloadProblem InvalidUrl { get; } = new("url_invalid", "The address is neither a full URL nor a path.");

    public static PayloadProblem InvalidHost { get; } = new("host_invalid", "The host is not a valid hostname.");

    public static PayloadProblem InvalidTime { get; } = new("time_invalid", "The time is too far in the past or in the future.");

    public static PayloadProblem ServerSideFieldsDisabled { get; } =
        new("server_fields_disabled", "This installation does not accept an explicit time, address or user agent.");

    public static PayloadProblem PropertiesNotAnObject { get; } = new("properties_invalid", "Properties must be a JSON object.");

    public static PayloadProblem PropertiesTooDeep { get; } = new("properties_too_deep", "Properties are nested too deeply.");

    public static PayloadProblem TooManyProperties { get; } = new("properties_too_many", "The payload has too many properties.");

    public static PayloadProblem InvalidPass { get; } = new("pass_invalid", "The recorder pass is missing, altered or too old.");

    public static PayloadProblem RecorderOff { get; } = new("recorder_off", "The site does not record.");

    public static PayloadProblem InvalidRecording { get; } = new("recording_invalid", "The body is not a valid part of a recording.");

    public static PayloadProblem RecordingFinished { get; } = new("recording_finished", "The recording has reached its longest duration or size.");

    public static PayloadProblem UnknownView { get; } = new("view_unknown", "No stored view belongs to this pass.");

    public static PayloadProblem TooMuchRecorded { get; } = new("recordings_too_many", "The site recorded too much today.");

    public static PayloadProblem NumberOutOfRange { get; } = new("number_out_of_range", "A number is too large to store.");
}
