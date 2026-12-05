using System.Diagnostics;
using MemeGenerator.Core;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace MemeGenerator.Storage;

/// <inheritdoc />
public sealed class PostgresTemplateRepository : ITemplateRepository
{
    private readonly NpgsqlDataSource _source;
    private readonly ILogger<PostgresTemplateRepository> _logger;

    /// <summary>Creates a repository backed by pooled PostgreSQL connections.</summary>
    /// <param name="source">Configured connection pool.</param>
    /// <param name="logger">Operation timing logger.</param>
    public PostgresTemplateRepository(NpgsqlDataSource source, ILogger<PostgresTemplateRepository> logger)
    {
        _source = source;
        _logger = logger;
    }

    /// <summary>Applies the single non-destructive initial schema on explicit startup initialization.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Schema initialization completion.</returns>
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var lease = await LockAsync(cancellationToken).ConfigureAwait(false);
        await using (lease.ConfigureAwait(false))
        {
            using var stream = typeof(PostgresTemplateRepository).Assembly.GetManifestResourceStream("MemeGenerator.Storage.Migrations.001_initial.sql")!;
            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            await ExecuteAsync(sql, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task<IAsyncDisposable> LockAsync(CancellationToken cancellationToken)
    {
        var connection = await _source.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock(782164092)", connection, transaction);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return new MutationLease(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<TemplateModel?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        await using var connection = await _source.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand("""
            SELECT t.id,t.name,t.object_key,t.width,t.height,z.label,z.x,z.y,z.width,z.height
            FROM templates t LEFT JOIN text_zones z ON z.template_id=t.id
            WHERE t.id=$1 ORDER BY z.ordinal
            """, connection);
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        TemplateDbo? row = null;
        var zones = new List<ZoneDbo>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            row ??= new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3), reader.GetInt32(4));
            if (!reader.IsDBNull(5)) zones.Add(new(reader.GetString(5), reader.GetDouble(6), reader.GetDouble(7), reader.GetDouble(8), reader.GetDouble(9)));
        }
        _logger.LogInformation("Storage {Operation} completed in {ElapsedMs} ms", "GetTemplate", Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return row?.ToModelFromDbo(zones.ToArray());
    }

    /// <inheritdoc />
    public async Task<TemplatePageModel> ListAsync(string search, int page, CancellationToken cancellationToken)
    {
        await using var connection = await _source.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        // One repeatable-read transaction keeps the page count and selection consistent.
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken).ConfigureAwait(false);
        await using var count = new NpgsqlCommand("SELECT count(*) FROM templates WHERE strpos(lower(name),lower($1)) > 0", connection, transaction);
        count.Parameters.AddWithValue(search);
        var total = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        await using var command = new NpgsqlCommand("""
            SELECT t.id,t.name,t.object_key,t.width,t.height,z.label,z.x,z.y,z.width,z.height
            FROM (SELECT * FROM templates WHERE strpos(lower(name),lower($1)) > 0
                  ORDER BY updated_at DESC,id LIMIT 12 OFFSET $2) t
            LEFT JOIN text_zones z ON z.template_id=t.id ORDER BY t.updated_at DESC,t.id,z.ordinal
            """, connection, transaction);
        command.Parameters.AddWithValue(search);
        command.Parameters.AddWithValue((page - 1) * 12);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rows = new List<TemplateDbo>();
        var zones = new Dictionary<Guid, List<ZoneDbo>>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var id = reader.GetGuid(0);
            if (!zones.TryGetValue(id, out var list))
            {
                rows.Add(new(id, reader.GetString(1), reader.GetString(2), reader.GetInt32(3), reader.GetInt32(4)));
                list = new();
                zones.Add(id, list);
            }
            if (!reader.IsDBNull(5)) list.Add(new(reader.GetString(5), reader.GetDouble(6), reader.GetDouble(7), reader.GetDouble(8), reader.GetDouble(9)));
        }
        return new(rows.Select(r => r.ToModelFromDbo(zones[r.Id].ToArray())).ToArray(), total);
    }

    /// <inheritdoc />
    public async Task ReserveAsync(string key, CancellationToken cancellationToken)
    {
        await ExecuteAsync("INSERT INTO image_objects(object_key) VALUES($1)", cancellationToken, key).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<TemplateModel> SaveAsync(TemplateModel model, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        await using var connection = await _source.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new NpgsqlCommand("""
            INSERT INTO templates(id,name,object_key,width,height) VALUES($1,$2,$3,$4,$5)
            ON CONFLICT(id) DO UPDATE SET name=excluded.name,object_key=excluded.object_key,
            width=excluded.width,height=excluded.height,updated_at=now()
            """, connection, transaction);
        foreach (var value in new object[] { model.Id, model.Name, model.ObjectKey, model.Width, model.Height }) command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await using var remove = new NpgsqlCommand("DELETE FROM text_zones WHERE template_id=$1", connection, transaction);
        remove.Parameters.AddWithValue(model.Id);
        await remove.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        for (var index = 0; index < model.Zones.Length; index++)
        {
            var zone = model.Zones[index];
            await using var insert = new NpgsqlCommand("INSERT INTO text_zones VALUES($1,$2,$3,$4,$5,$6,$7)", connection, transaction);
            foreach (var value in new object[] { model.Id, index, zone.Label, zone.X, zone.Y, zone.Width, zone.Height }) insert.Parameters.AddWithValue(value);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        cancellationToken.ThrowIfCancellationRequested();
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Storage {Operation} completed in {ElapsedMs} ms", "SaveTemplate", Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return model;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        return await ExecuteAsync("DELETE FROM templates WHERE id=$1", cancellationToken, id).ConfigureAwait(false) > 0;
    }

    /// <inheritdoc />
    public async Task<string[]> FindOrphansAsync(CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            SELECT object_key FROM image_objects o WHERE created_at < now()-interval '1 hour'
            AND NOT EXISTS(SELECT 1 FROM templates t WHERE t.object_key=o.object_key) LIMIT 100
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var keys = new List<string>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) keys.Add(reader.GetString(0));
        return keys.ToArray();
    }

    /// <inheritdoc />
    public async Task ForgetAsync(string key, CancellationToken cancellationToken)
    {
        await ExecuteAsync("DELETE FROM image_objects WHERE object_key=$1", cancellationToken, key).ConfigureAwait(false);
    }

    /// <summary>Executes a parameterized metadata command.</summary>
    /// <param name="sql">Trusted statement text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="values">Positional parameter values.</param>
    /// <returns>Affected row count.</returns>
    private async Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = _source.CreateCommand(sql);
        foreach (var value in values) command.Parameters.AddWithValue(value);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Owns a transaction-scoped cross-process mutation lock.</summary>
    private sealed class MutationLease : IAsyncDisposable
    {
        private readonly NpgsqlConnection _connection;
        private readonly NpgsqlTransaction _transaction;

        /// <summary>Takes ownership of the lock transaction and its connection.</summary>
        /// <param name="connection">Lock connection.</param>
        /// <param name="transaction">Lock transaction.</param>
        public MutationLease(NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            _connection = connection;
            _transaction = transaction;
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            try { await _transaction.DisposeAsync().ConfigureAwait(false); }
            finally { await _connection.DisposeAsync().ConfigureAwait(false); }
        }
    }
}
