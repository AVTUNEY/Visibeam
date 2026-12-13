using System.Data.Common;

namespace Visibeam.Storage;

public static class StorageFaults
{
    public static bool IsFault(Exception exception) =>
        exception is not OperationCanceledException
        && (exception is DbException or TimeoutException || (exception.InnerException is { } inner && IsFault(inner)));
}
