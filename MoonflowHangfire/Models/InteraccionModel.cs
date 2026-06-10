using System.Globalization;
using System.Text.Json.Serialization;

namespace MoonflowHangfire.Models
{
    public class InteraccionModel
    {
        [JsonPropertyName("sendDate")] public string? SendDate { get; set; }           // "dd/MM/yyyy"
        [JsonPropertyName("documentTypeId")] public int? DocumentTypeId { get; set; }
        [JsonPropertyName("documentNumber")] public string? DocumentNumber { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("lastName")] public string? LastName { get; set; }
        [JsonPropertyName("businessLegalName")] public string? BusinessLegalName { get; set; }
        [JsonPropertyName("businessTradeName")] public string? BusinessTradeName { get; set; }
        [JsonPropertyName("originName")] public string? OriginName { get; set; }
        [JsonPropertyName("template")] public string? Template { get; set; }
        [JsonPropertyName("channel")] public string? Channel { get; set; }
        [JsonPropertyName("currency")] public string? Currency { get; set; }
        [JsonPropertyName("paymentMethod")] public string? PaymentMethod { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("notes")] public string? Notes { get; set; }
        [JsonPropertyName("eventDate")] public string? EventDate { get; set; }
        [JsonPropertyName("userProjectCode")] public int? UserProjectCode { get; set; }
        [JsonPropertyName("userProjectName")] public string? UserProjectName { get; set; }
        [JsonPropertyName("adviserBoUserId")] public string? AdviserBoUserId { get; set; }
        [JsonPropertyName("interactionId")] public string? InteractionId { get; set; }      // PK natural
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("externalClientId")] public string? ExternalClientId { get; set; }
        [JsonPropertyName("sentTime")] public string? SentTime { get; set; }           // "HH:mm"

        [JsonIgnore]
        public DateTime UpdatedAtUtc
        {
            get
            {
                // parsea "15/09/2025" + "13:03" (local) -> UTC
                var culture = CultureInfo.InvariantCulture;
                DateTime date;
                var okDate = DateTime.TryParseExact(SendDate ?? "", "dd/MM/yyyy", culture,
                    DateTimeStyles.None, out date);
                TimeSpan time;
                var okTime = TimeSpan.TryParse(SentTime ?? "", out time);

                var local = okDate ? (okTime ? date.Date.Add(time) : date.Date) : DateTime.UtcNow;
                // si conoces la zona local (e.g., America/Lima sin DST), puedes tratarlo como UTC directamente:
                return DateTime.SpecifyKind(local, DateTimeKind.Utc);
            }
        }

    }
}
