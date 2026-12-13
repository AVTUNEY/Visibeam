namespace Visibeam.Client;

public interface IPage<out T>
{
    IReadOnlyList<T> Items { get; }

    long Total { get; }

    int Page { get; }

    int Limit { get; }
}
