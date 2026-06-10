using MoonflowHangfire.Data;
using MoonflowHangfire.Models;
using Serilog;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MoonflowHangfire.Jobs
{
    public class OrdenPagoBatchJob
    {
        private readonly OrdenPagoRepository _repository;
        private readonly IHttpClientFactory _httpClientFactory;

        public OrdenPagoBatchJob(OrdenPagoRepository repository, IHttpClientFactory httpClientFactory)
        {
            _repository = repository;
            _httpClientFactory = httpClientFactory;
        }

        public async Task EnviarOrdenPagosBatchAsync()
        {
            var pagos = _repository.ObtenerPagos();
            Log.Information("🔄 Iniciando envío de {Cantidad} órdenes de pago en modo batch...", pagos.Count);

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.Add("moonflow-authorization", "QSC5JHOTYSYQJO7KHOK42K4W71XF1E");

            const int batchSize = 500;
            for (int i = 0; i < pagos.Count; i += batchSize)
            {
                var lote = pagos.Skip(i).Take(batchSize).ToList();
                var body = new
                {
                    sendemail = true,
                    data = lote
                };

                var json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync("https://api.moonflow.ai/api/paymentorder/batch", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                try
                {
                    var jsonDoc = JsonDocument.Parse(responseContent);

                    if (jsonDoc.RootElement.TryGetProperty("errors", out var errors) &&
                        errors.ValueKind == JsonValueKind.Array)
                    {
                        var errorList = errors.EnumerateArray().Select(e => e.GetString()).ToList();

                        foreach (var err in errorList)
                        {
                            var split = err.Split(';', 2); // asegúrate de usar el separador correcto
                            if (split.Length == 2 && int.TryParse(split[0], out int index))
                            {
                                var pago = lote.ElementAtOrDefault(index);
                                var mensaje = split[1];

                                if (pago != null)
                                {
                                    Log.Error("❌ [OrdenPagoBatch] Error en índice {Index} - Código: {Codigo} - Mensaje: {Mensaje}",
                                        index, pago.paymentCode, mensaje);
                                }
                                else
                                {
                                    Log.Error("❌ [OrdenPagoBatch] Error en índice desconocido {Index}: {Mensaje}", index, mensaje);
                                }
                            }
                            else
                            {
                                Log.Error("❌ [OrdenPagoBatch] Error inesperado: {RawError}", err);
                            }
                        }
                    }
                    else if (!response.IsSuccessStatusCode)
                    {
                        Log.Error("❌ Error desconocido en lote {Inicio}-{Fin}: {StatusCode} - {Raw}", i, i + batchSize - 1, response.StatusCode, responseContent);
                    }
                    else
                    {
                        Log.Information("✅ Lote enviado correctamente: órdenes {Inicio} a {Fin}", i, i + batchSize - 1);
                    }
                }
                catch (JsonException ex)
                {
                    Log.Error(ex, "❌ JSON inválido al procesar respuesta de lote {Inicio}-{Fin}: {StatusCode}", i, i + batchSize - 1, response.StatusCode);
                }
            }
        }
    }
}
