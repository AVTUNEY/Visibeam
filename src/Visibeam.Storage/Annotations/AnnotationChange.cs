using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Annotations;

public sealed record AnnotationChange(Annotation? Note, AnnotationProblem Problem);
