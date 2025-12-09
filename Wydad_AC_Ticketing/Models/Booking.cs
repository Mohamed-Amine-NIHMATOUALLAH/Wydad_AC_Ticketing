namespace Wydad_AC_Ticketing.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int MatchId { get; set; }
        public DateTime BookingDate { get; set; } = DateTime.Now;
        public int TotalTickets { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = "Pending";

        // Navigation
        public List<Ticket> Tickets { get; set; }
    }
}
