namespace Wydad_AC_Ticketing.Models
{
    public class Ticket
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int UserId { get; set; }
        public int MatchZonePriceId { get; set; }
        public string Reference { get; set; } // Unique reference code
        public DateTime ReservationDate { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Active";

        // Navigation
        public Booking Booking { get; set; }
    }
}
