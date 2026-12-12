using Visibeam.Conformance.Comparing;

namespace Visibeam.Conformance.Running;

public sealed record CaseRun(Task<FactSet> Reference, Task<FactSet> Twin, Task<FactSet> Visibeam);
