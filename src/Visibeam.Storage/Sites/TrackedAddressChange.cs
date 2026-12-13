using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Sites;

public sealed record TrackedAddressChange(Site? Site, TrackedAddressProblem Problem);
