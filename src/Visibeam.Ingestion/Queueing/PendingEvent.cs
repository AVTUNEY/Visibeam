using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Queueing;

internal sealed class PendingEvent(CollectedEvent collected)
{
    private readonly TaskCompletionSource<WriteResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public CollectedEvent Event { get; } = collected;

    public Task<WriteResult> Completion => _completion.Task;

    public void Complete(WriteResult result) => _completion.TrySetResult(result);
}
