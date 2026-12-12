using System.Text;

namespace Visibeam.Web.Features.Export;

public sealed class CsvWriter(Stream output) : IAsyncDisposable
{
    private const string Separator = ",";
    private const string LineEnd = "\r\n";
    private const int BufferedCharacters = 16 * 1024;

    private readonly StreamWriter _writer = new(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), BufferedCharacters, leaveOpen: true);

    public async Task WriteAsync(IEnumerable<string> cells, CancellationToken cancellationToken)
    {
        await _writer.WriteAsync(string.Join(Separator, cells).AsMemory(), cancellationToken);
        await _writer.WriteAsync(LineEnd.AsMemory(), cancellationToken);
    }

    public ValueTask DisposeAsync() => _writer.DisposeAsync();
}
