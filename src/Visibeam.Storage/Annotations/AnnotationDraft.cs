namespace Visibeam.Storage.Annotations;

public sealed record AnnotationDraft(DateOnly Day, TimeOnly? Time, string Note);
