using Visibeam.Analytics.Recording;
using Visibeam.Domain.Recording;

namespace Visibeam.Web.Features.Replays;

public sealed record ReplaysData(RecordingList? List, RecorderSettings? Recorder);
