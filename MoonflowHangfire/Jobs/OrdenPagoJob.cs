using MoonflowHangfire.Data;
using MoonflowHangfire.Models;
using Serilog;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MoonflowHangfire.Jobs
{
    public class OrdenPagoJob
    {
        private readonly OrdenPagoRepository _repository;
        private readonly IHttpClientFactory _httpClientFactory;

        public OrdenPagoJob(OrdenPagoRepository repository, IHttpClientFactory httpClientFactory)
        {
            _repository = repository;
            _httpClientFactory = httpClientFactory;
        }

        public async Task EnviarPagosAsync()
        {
            var pagos = _repository.ObtenerPagos();
            Log.Information("🔄 Iniciando envío de {Cantidad} órdenes de pago...", pagos.Count);

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.Add("moonflow-authorization", "QSC5JHOTYSYQJO7KHOK42K4W71XF1E");

            foreach (var pago in pagos)
            {
                var json = JsonSerializer.Serialize(pago);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync("https://api.moonflow.ai/api/paymentorder", content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    try
                    {
                        var errorJson = JsonDocument.Parse(errorContent);

                        if (errorJson.RootElement.TryGetProperty("errors", out var errors) &&
                            errors.ValueKind == JsonValueKind.Array)
                        {
                            var errorMessages = errors.EnumerateArray().Select(e => e.GetString()).ToList();
                            var fullError = string.Join(" | ", errorMessages);

                            Log.Error("❌ Error al enviar orden de pago {Codigo}: {StatusCode} - {Detalles}", pago.paymentCode, response.StatusCode, fullError);
                            continue;
                        }

                        Log.Error("❌ Error desconocido al enviar orden de pago {Codigo}: {StatusCode} - {Raw}", pago.paymentCode, response.StatusCode, errorContent);
                    }
                    catch (JsonException ex)
                    {
                        Log.Error(ex, "❌ JSON inválido al enviar orden de pago {Codigo}: {StatusCode}", pago.paymentCode, response.StatusCode);
                    }
                }
                else
                {
                    Log.Information("✅ Orden de pago enviada correctamente: {Codigo}", pago.paymentCode);
                }
            }
        }
    }
}
