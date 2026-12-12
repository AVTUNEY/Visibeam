using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Audiences;

public sealed record AudienceChange(Audience? Audience, AudienceProblem Problem);
