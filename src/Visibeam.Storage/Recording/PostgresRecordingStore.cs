using System.Data.Common;
using Npgsql;
using Visibeam.Domain.Recording;
using Visibeam.Ingestion.Recording;
using Visibeam.Storage.Events;

namespace Visibeam.Storage.Recording;

internal sealed class PostgresRecordingStore(CollectorDataSource database, RecordingOptions options, TimeProvider clock) : IRecordingStore
{
    private const int InteractionBytes = 200;
    private const int MostPages = 1_000;

    private static readonly TimeSpan _pageIsFreshFor = TimeSpan.FromDays(7);

    public Task<RecordingAnswer> AppendAsync(RecordedChunk chunk, CancellationToken cancellationToken) =>
        InViewAsync(chunk.Pass, async (scope, view) =>
        {
            var pass = chunk.Pass;
            await scope.ExecuteAsync(
                RecordingSql.Begin, pass.SiteId, view.VisitId, view.WorkspaceId, view.SessionId, chunk.StartedAt.UtcDateTime);
            if (await ExecuteAsync(
                scope, RecordingSql.AddChunk, pass.SiteId, view.VisitId, pass.ViewId, chunk.Number, view.WorkspaceId, chunk.StartedAt.UtcDateTime, chunk.Content) == 0)
            {
                return RecordingAnswer.Stored;
            }

            var extended = await ExecuteAsync(
                scope,
                RecordingSql.Extend,
                pass.SiteId,
                view.VisitId,
                chunk.StartedAt.UtcDateTime,
                chunk.EndedAt.UtcDateTime,
                chunk.Moments,
                (long)chunk.Content.Length,
                (double)chunk.LongestSeconds,
                options.LargestRecordingBytes,
                options.MostChunks);
            return extended == 0 ? RecordingAnswer.Finished : await SpendAsync(scope, pass, view, chunk.Content.Length);
        }, cancellationToken);

    public Task<RecordingAnswer> AddAsync(RecorderPass pass, IReadOnlyList<RecordedInteraction> interactions, CancellationToken cancellationToken) =>
        InViewAsync(pass, async (scope, view) =>
        {
            await AddInteractionsAsync(scope, pass, view, interactions);
            var answer = await SpendAsync(scope, pass, view, interactions.Count * InteractionBytes);
            var width = WidthClasses.Of(interactions[^1].ViewportWidth);
            var oldest = (clock.GetUtcNow() - _pageIsFreshFor).UtcDateTime;
            await using var command = scope.Command(RecordingSql.HasFreshPage, pass.SiteId, view.Path, (short)width, oldest, MostPages);
            return answer == RecordingAnswer.Stored && await command.ExecuteScalarAsync(scope.CancellationToken) is false
                ? RecordingAnswer.StoredAndWantsPage
                : answer;
        }, cancellationToken);

    public Task<RecordingAnswer> KeepPageAsync(RecordedPage page, CancellationToken cancellationToken) =>
        InViewAsync(page.Pass, async (scope, view) =>
        {
            var (pass, width, now) = (page.Pass, (short)WidthClasses.Of(page.ViewportWidth), clock.GetUtcNow());
            await using var command = scope.Command(RecordingSql.HasFreshPage, pass.SiteId, view.Path, width, (now - _pageIsFreshFor).UtcDateTime, MostPages);
            if (await command.ExecuteScalarAsync(scope.CancellationToken) is true)
            {
                return RecordingAnswer.Stored;
            }

            await scope.ExecuteAsync(
                RecordingSql.KeepPage, pass.SiteId, view.Path, width, view.WorkspaceId, view.SessionId, now.UtcDateTime, page.PageWidth, page.PageHeight, page.Content);
            return await SpendAsync(scope, pass, view, page.Content.Length);
        }, cancellationToken);

    private async Task<RecordingAnswer> InViewAsync(
        RecorderPass pass, Func<WriteScope, ViewedPage, Task<RecordingAnswer>> write, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            var scope = new WriteScope(connection, transaction, cancellationToken);
            if (await FindViewAsync(scope, pass) is not { } view)
            {
                return RecordingAnswer.UnknownView;
            }

            var answer = await write(scope, view);
            if (answer is RecordingAnswer.Stored or RecordingAnswer.StoredAndWantsPage)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return answer;
        }
        catch (Exception exception) when (exception is DbException or TimeoutException or IOException)
        {
            return RecordingAnswer.Unavailable;
        }
    }

    private static async Task<ViewedPage?> FindViewAsync(WriteScope scope, RecorderPass pass)
    {
        await scope.ExecuteAsync(RecordingSql.LockSession, pass.SiteId, pass.ViewedAt.UtcDateTime, pass.ViewId);
        await using var command = scope.Command(RecordingSql.View, pass.SiteId, pass.ViewedAt.UtcDateTime, pass.ViewId);
        await using var reader = await command.ExecuteReaderAsync(scope.CancellationToken);
        return await reader.ReadAsync(scope.CancellationToken)
            ? new(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), reader.GetString(3))
            : null;
    }

    private async Task<RecordingAnswer> SpendAsync(WriteScope scope, RecorderPass pass, ViewedPage view, long bytes)
    {
        var day = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        await using var command = scope.Command(RecordingSql.Spend, pass.SiteId, day, view.WorkspaceId, bytes);
        return await command.ExecuteScalarAsync(scope.CancellationToken) is long spent && spent <= options.SiteBytesPerDay
            ? RecordingAnswer.Stored
            : RecordingAnswer.SiteIsFull;
    }

    private static Task AddInteractionsAsync(WriteScope scope, RecorderPass pass, ViewedPage view, IReadOnlyList<RecordedInteraction> items)
    {
        var unique = items.DistinctBy(static item => item.Number).ToArray();
        return scope.ExecuteAsync(
            RecordingSql.AddInteractions,
            pass.SiteId,
            pass.ViewId,
            view.WorkspaceId,
            view.SessionId,
            view.VisitId,
            view.Path,
            Column(unique, static item => (short)item.Number),
            Column(unique, static item => (short)item.Kind),
            Column(unique, static item => item.At.UtcDateTime),
            Column(unique, static item => (short)WidthClasses.Of(item.ViewportWidth)),
            Column(unique, static item => item.PageWidth),
            Column(unique, static item => item.PageHeight),
            Column(unique, static item => item.X),
            Column(unique, static item => item.Y),
            Column(unique, static item => (short?)item.Depth),
            Column(unique, static item => item.Element));
    }

    private static T[] Column<T>(RecordedInteraction[] items, Func<RecordedInteraction, T> value) => [.. items.Select(value)];

    private static async Task<int> ExecuteAsync(WriteScope scope, string sql, params object[] values)
    {
        await using var command = scope.Command(sql, values);
        return await command.ExecuteNonQueryAsync(scope.CancellationToken);
    }
}
