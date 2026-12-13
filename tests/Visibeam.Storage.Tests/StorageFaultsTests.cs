using Npgsql;

namespace Visibeam.Storage.Tests;

public sealed class StorageFaultsTests
{
    [Fact]
    public void IsFault_SeesTheDatabaseBehindOtherExceptions()
    {
        Assert.True(StorageFaults.IsFault(new NpgsqlException("down")));
        Assert.True(StorageFaults.IsFault(new InvalidOperationException("wrapped", new NpgsqlException("down"))));
        Assert.True(StorageFaults.IsFault(new TimeoutException()));
        Assert.False(StorageFaults.IsFault(new InvalidOperationException("a mistake of ours")));
    }
}
