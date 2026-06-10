using MoonflowHangfire.Data;
using MoonflowHangfire.Services;

namespace MoonflowHangfire.Jobs
{
    public class InteraccionJob
    {
        private readonly InteraccionRepository _repo;
        private readonly InteraccionesPullService _api;
        private readonly IConfiguration _cfg;
        private readonly ILogger<InteraccionJob> _log;

        public InteraccionJob(
            InteraccionRepository repo,
            InteraccionesPullService api,
            IConfiguration cfg,
            ILogger<InteraccionJob> log)
        {
            _repo = repo;
            _api = api;
            _cfg = cfg;
            _log = log;
        }

        // Método que ejecutará Hangfire
        public async Task SincronizarAsync()
        {
            var defaultDays = int.Parse(_cfg["ApiPullInteractions:DefaultSinceDays"] ?? "7");
            var actionType = _cfg["ApiPullInteractions:DefaultActionType"]; // puede ser ""
            var cmdTimeout = int.Parse(_cfg["PullInteractionsJob:CommandTimeoutSeconds"] ?? "120");

            var untilUtc = DateTime.UtcNow;
            var sinceUtc = await _repo.GetSinceUtcOrDefaultAsync(defaultDays);

            // 👇 LOG de la ventana que usará el service
            _log.LogInformation("Interacciones ventana: since={Since:yyyy-MM-dd} until={Until:yyyy-MM-dd}",
                sinceUtc, untilUtc);


            long runId = 0;
            var pages = 0;

            try
            {
                runId = await _repo.StartRunAsync();
                _log.LogInformation("PE_MFLOW Interacciones RUN={RunId} Ventana {Since} -> {Until}",
                    runId, sinceUtc, untilUtc);

                await foreach (var lote in _api.GetPagedAsync(sinceUtc, untilUtc, actionType))
                {
                    if (lote.Count == 0) break;
                    pages++;
                    await _repo.UpsertPageAsync(runId, lote, cmdTimeout);
                }

                await _repo.SaveCheckpointAsync(sinceUtc, untilUtc);
                await _repo.EndRunAsync(runId, "OK", pages);

                // opcional:
                // await _repo.CleanStagingAsync(runId);

                _log.LogInformation("PE_MFLOW Interacciones OK RUN={RunId} Páginas={Pages}", runId, pages);
            }
            catch (Exception ex)
            {
                if (runId != 0)
                    await _repo.EndRunAsync(runId, "ERROR", pages, ex.Message);

                _log.LogError(ex, "PE_MFLOW Interacciones ERROR RUN={RunId} Páginas={Pages}", runId, pages);
                throw; // para que Hangfire marque el intento como fallido
            }
        }
    }
}
