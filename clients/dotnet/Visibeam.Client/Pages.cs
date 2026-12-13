using System.Runtime.CompilerServices;

namespace Visibeam.Client;

public static class Pages
{
    public static async IAsyncEnumerable<T> ReadAllAsync<T>(
        Func<int, CancellationToken, Task<IPage<T>>> read, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(read);
        for (var number = 1; ; number++)
        {
            var page = await read(number, cancellationToken).ConfigureAwait(false);
            foreach (var item in page.Items)
            {
                yield return item;
            }

            if (page.Items.Count == 0 || (long)number * page.Limit >= page.Total)
            {
                yield break;
            }
        }
    }
}
