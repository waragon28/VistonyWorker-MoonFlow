using MoonflowHangfire.Data;
using MoonflowHangfire.Models;
using Serilog;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MoonflowHangfire.Jobs
{
    public class ClienteBatchJob
    {
        private readonly ClienteRepository _repository;
        private readonly IHttpClientFactory _httpClientFactory;

        public ClienteBatchJob(ClienteRepository repository, IHttpClientFactory httpClientFactory)
        {
            _repository = repository;
            _httpClientFactory = httpClientFactory;
        }

        public async Task EnviarClientesBatchAsync()
        {
            var clientes = _repository.ObtenerClientes();
            Log.Information("🔄 Iniciando envío de {Cantidad} clientes en modo batch...", clientes.Count);

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.Add("moonflow-authorization", "QSC5JHOTYSYQJO7KHOK42K4W71XF1E");

            const int batchSize = 500;
            for (int i = 0; i < clientes.Count; i += batchSize)
            {
                var lote = clientes.Skip(i).Take(batchSize).ToList();
                var body = new
                {
                    sendemail = true,
                    data = lote
                };

                var json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync("https://api.moonflow.ai/api/client/batch", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                try
                {
                    var errorJson = JsonDocument.Parse(responseContent);

                    if (errorJson.RootElement.TryGetProperty("errors", out var errors))
                    {
                        var errorList = errors.EnumerateArray().Select(e => e.GetString()).ToList();

                        foreach (var err in errorList)
                        {
                            var split = err.Split(';', 2);
                            if (split.Length == 2 && int.TryParse(split[0], out int index))
                            {
                                var cliente = lote.ElementAtOrDefault(index);
                                var mensaje = split[1];

                                if (cliente != null)
                                {
                                    Log.Error("❌ Error en cliente índice {Index} ({Documento}): {Mensaje}", index, cliente.documentNumber, mensaje);
                                }
                                else
                                {
                                    Log.Error("❌ Error en índice desconocido {Index}: {Mensaje}", index, mensaje);
                                }
                            }
                            else
                            {
                                Log.Error("❌ Error inesperado: {RawError}", err);
                            }
                        }
                    }
                    else if (!response.IsSuccessStatusCode)
                    {
                        Log.Error("❌ Error desconocido en lote {Inicio}-{Fin}: {StatusCode} - {Raw}", i, i + batchSize - 1, response.StatusCode, responseContent);
                    }
                    else
                    {
                        Log.Information("✅ Lote enviado correctamente: clientes {Inicio} a {Fin}", i, i + batchSize - 1);
                    }
                }
                catch (JsonException ex)
                {
                    Log.Error(ex, "❌ JSON inválido al enviar lote {Inicio}-{Fin}: {StatusCode}. Contenido: {Raw}", i, i + batchSize - 1, response.StatusCode, responseContent);
                }
            }
        }
    }
}
