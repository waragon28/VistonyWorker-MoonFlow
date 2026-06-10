namespace MoonflowHangfire.Models
{
    public class OrdenPagoModel
    {
        public string documentNumber { get; set; }
        public int documentTypeId { get; set; }
        public string paymentCode { get; set; }
        public decimal amount { get; set; }
        public decimal balance { get; set; }
        public DateTime dueDate { get; set; }
        public int quota { get; set; }
        public string currency { get; set; }
        public DateTime issuedDate { get; set; }
        public string deleted { get; set; }
        public string description { get; set; }
        public string externalOrderId { get; set; }
    }
}
