using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using MoonflowHangfire.Models;

namespace MoonflowHangfire.Data
{
    public class InteraccionRepository
    {
        private readonly DbConnectionProvider _connectionProvider;
        public InteraccionRepository(DbConnectionProvider connectionProvider)
        {
            _connectionProvider = connectionProvider;
        }

        // Usa el método de tu provider (ajústalo si tu método se llama distinto)
        private SqlConnection GetConn() => _connectionProvider.GetClientesConnection();

        public async Task<long> StartRunAsync()
        {
            using var conn = GetConn();
            using var cmd = new SqlCommand("etl.PE_MFLOW_Interactions_StartRun", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };
            await conn.OpenAsync();
            var obj = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(obj);
        }

        public async Task EndRunAsync(long runId, string status, int pages, string? error = null)
        {
            using var conn = GetConn();
            using var cmd = new SqlCommand("etl.PE_MFLOW_Interactions_EndRun", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };
            cmd.Parameters.AddWithValue("@RunId", runId);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@Pages", pages);
            cmd.Parameters.AddWithValue("@ErrorMessage", (object?)error ?? DBNull.Value);

            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<DateTime> GetSinceUtcOrDefaultAsync(int defaultDays)
        {
            using var conn = GetConn();
            using var cmd = new SqlCommand("etl.PE_MFLOW_Interactions_GetSinceUtc", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };
            cmd.Parameters.AddWithValue("@DefaultSinceDays", defaultDays);

            await conn.OpenAsync();
            var obj = await cmd.ExecuteScalarAsync();
            return Convert.ToDateTime(obj);
        }

        public async Task SaveCheckpointAsync(DateTime sinceUtc, DateTime untilUtc)
        {
            using var conn = GetConn();
            using var cmd = new SqlCommand("etl.PE_MFLOW_Interactions_SaveCheckpoint", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };
            cmd.Parameters.AddWithValue("@SinceUtc", sinceUtc);
            cmd.Parameters.AddWithValue("@UntilUtc", untilUtc);

            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpsertPageAsync(long runId, IEnumerable<InteraccionModel> items, int commandTimeoutSec)
        {
            using var conn = GetConn();
            await conn.OpenAsync();

            // ---- cargar staging con SqlBulkCopy
            var table = new DataTable();
            table.Columns.Add("run_id", typeof(long));
            table.Columns.Add("interaction_id", typeof(string));
            table.Columns.Add("updated_at_utc", typeof(DateTime));
            table.Columns.Add("payload_json", typeof(string));

            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.InteractionId)) continue;
                table.Rows.Add(runId, it.InteractionId, it.UpdatedAtUtc, JsonSerializer.Serialize(it));
            }

            using (var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.TableLock, null)
            {
                DestinationTableName = "dbo.PE_MFLOW_Interaccion_stg",
                BatchSize = 5000,
                BulkCopyTimeout = commandTimeoutSec
            })
            {
                bulk.ColumnMappings.Add("run_id", "run_id");
                bulk.ColumnMappings.Add("interaction_id", "interaction_id");
                bulk.ColumnMappings.Add("updated_at_utc", "updated_at_utc");
                bulk.ColumnMappings.Add("payload_json", "payload_json");
                await bulk.WriteToServerAsync(table);
            }

            // ---- ejecutar MERGE
            using var cmd = new SqlCommand("etl.PE_MFLOW_Interaccion_Merge", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = commandTimeoutSec
            };
            cmd.Parameters.AddWithValue("@RunId", runId);
            await cmd.ExecuteNonQueryAsync();
        }

        // opcional: limpiar staging
        public async Task CleanStagingAsync(long runId)
        {
            using var conn = GetConn();
            using var cmd = new SqlCommand("etl.PE_MFLOW_Interaccion_CleanStg", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 60
            };
            cmd.Parameters.AddWithValue("@RunId", runId);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
