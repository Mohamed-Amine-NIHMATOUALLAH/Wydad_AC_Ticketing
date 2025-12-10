namespace Wydad_AC_Ticketing.Models
{
    /// <summary>
    /// Classe pour stocker temporairement les détails d'une réservation
    /// avant la création du Booking final
    /// </summary>
    public class ReservationDetail
    {
        public int ZoneId { get; set; }
        public string ZoneName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal TotalPrice => Price * Quantity;
    }
}