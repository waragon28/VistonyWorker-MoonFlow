using MoonflowHangfire.Data;
using MoonflowHangfire.Models;
using Serilog;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MoonflowHangfire.Jobs
{
    public class ClienteJob
    {
        private readonly ClienteRepository _repository;
        private readonly IHttpClientFactory _httpClientFactory;

        public ClienteJob(ClienteRepository repository, IHttpClientFactory httpClientFactory)
        {
            _repository = repository;
            _httpClientFactory = httpClientFactory;
        }

        public async Task EnviarClientesAsync()
        {
            var clientes = _repository.ObtenerClientes();
            Log.Information("🔄 Iniciando envío de {Cantidad} clientes...", clientes.Count);

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.Add("moonflow-authorization", "QSC5JHOTYSYQJO7KHOK42K4W71XF1E");

            foreach (var cliente in clientes)
            {
                var json = JsonSerializer.Serialize(cliente);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync("https://api.moonflow.ai/api/client", content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    try
                    {
                        var errorJson = JsonDocument.Parse(errorContent);

                        if (errorJson.RootElement.TryGetProperty("errors", out var errors))
                        {
                            var errorMessages = errors.EnumerateArray().Select(e => e.GetString()).ToList();
                            var fullError = string.Join(" | ", errorMessages);

                            Log.Error("❌ Error al enviar cliente {Documento}: {StatusCode} - {Detalles}", cliente.documentNumber, response.StatusCode, fullError);
                            continue; // evita throw
                        }

                        Log.Error("❌ Error desconocido al enviar cliente {Documento}: {StatusCode} - {Raw}", cliente.documentNumber, response.StatusCode, errorContent);
                    }
                    catch (JsonException ex)
                    {
                        Log.Error(ex, "❌ JSON inválido al enviar cliente {Documento}: {StatusCode}", cliente.documentNumber, response.StatusCode);
                    }
                }
                else
                {
                    Log.Information("✅ Cliente enviado correctamente: {Documento}", cliente.documentNumber);
                }
            }
        }
    }
}

