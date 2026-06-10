using System.Net;
using System.Net.Http.Json;
using MoonflowHangfire.Models;

namespace MoonflowHangfire.Services
{
    public class InteraccionesPullService
    {
        private readonly IHttpClientFactory _http;
        private readonly IConfiguration _cfg;

        public InteraccionesPullService(IHttpClientFactory http, IConfiguration cfg)
        {
            _http = http; _cfg = cfg;
        }

        public async IAsyncEnumerable<IReadOnlyList<InteraccionModel>> GetPagedAsync(
            DateTime sinceUtc, DateTime untilUtc, string? actionType = null)
        {
            var client = _http.CreateClient("moonflow-interactions");
            var endpoint = _cfg["ApiPullInteractions:Endpoint"] ?? "/api/interaction/list";

            // >>> Zona horaria para convertir de UTC a fecha local (Perú por defecto)
            var tzId = _cfg["ApiPullInteractions:TimeZoneId"] ?? "SA Pacific Standard Time";
            TimeZoneInfo tz;
            try { tz = TimeZoneInfo.FindSystemTimeZoneById(tzId); }
            catch { tz = TimeZoneInfo.Utc; } // fallback seguro
            // <<<

            var page = 0;

            while (true)
            {
                // Fechas locales (solo fecha, sin hora) para la query
                var sinceLocalDate = TimeZoneInfo.ConvertTimeFromUtc(sinceUtc, tz).Date;
                var untilLocalDate = TimeZoneInfo.ConvertTimeFromUtc(untilUtc, tz).Date;

                var url = $"{endpoint}?since={sinceLocalDate:yyyy-MM-dd}&page={page}";

                //var url = $"{endpoint}?since={sinceLocalDate:yyyy-MM-dd}&until={untilLocalDate:yyyy-MM-dd}&page={page}";
                if (!string.IsNullOrWhiteSpace(actionType))
                    url += $"&actionType={Uri.EscapeDataString(actionType)}";

                HttpResponseMessage resp;
                var attempt = 0;
                while (true)
                {
                    attempt++;
                    resp = await client.GetAsync(url);
                    if (resp.IsSuccessStatusCode) break;

                    if ((int)resp.StatusCode >= 500 || resp.StatusCode == (HttpStatusCode)429)
                    {
                        var ra = resp.Headers.RetryAfter?.Delta ?? TimeSpan.Zero;
                        var backoff = ra > TimeSpan.Zero ? ra : TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, attempt)));
                        await Task.Delay(backoff);
                        continue;
                    }
                    resp.EnsureSuccessStatusCode();
                }

                var data = await resp.Content.ReadFromJsonAsync<InteractionListResponse>() ?? new InteractionListResponse();
                var items = data.content ?? new List<InteraccionModel>();
                if (items.Count == 0) yield break;

                yield return items;
                page++;
            }
        }

        private class InteractionListResponse
        {
            public List<InteraccionModel>? content { get; set; }
        }
    }
}
