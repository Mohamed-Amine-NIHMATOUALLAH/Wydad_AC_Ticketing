using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.DATA
{
    public class BookingDAO
    {
        private readonly string _connectionString;

        public BookingDAO(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
        }

        // ✅ NOUVELLE VERSION - Accepte une liste de ReservationDetail avec quantités
        public int CreateBooking(int userId, int matchId, List<ReservationDetail> reservationDetails, decimal totalPrice)
        {
            int bookingId;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Calculer le nombre total de tickets
                int totalTickets = reservationDetails.Sum(d => d.Quantity);

                // 1. Insert Booking
                string sqlBooking = "INSERT INTO Booking (UserId, MatchId, TotalTickets, TotalPrice) " +
                                    "OUTPUT INSERTED.Id VALUES (@UserId, @MatchId, @TotalTickets, @TotalPrice)";
                using (SqlCommand cmd = new SqlCommand(sqlBooking, conn))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@MatchId", matchId);
                    cmd.Parameters.AddWithValue("@TotalTickets", totalTickets);
                    cmd.Parameters.AddWithValue("@TotalPrice", totalPrice);

                    bookingId = (int)cmd.ExecuteScalar();
                }

                // 2. Insert Tickets - CRÉER UN TICKET PAR QUANTITÉ
                foreach (var detail in reservationDetails)
                {
                    // Pour chaque zone, créer autant de tickets que la quantité demandée
                    for (int i = 0; i < detail.Quantity; i++)
                    {
                        string reference = GenerateTicketReference(matchId, userId);
                        string sqlTicket = "INSERT INTO Ticket (BookingId, UserId, MatchZonePriceId, Reference) " +
                                           "VALUES (@BookingId, @UserId, @MZPId, @Reference)";
                        using (SqlCommand cmd = new SqlCommand(sqlTicket, conn))
                        {
                            cmd.Parameters.AddWithValue("@BookingId", bookingId);
                            cmd.Parameters.AddWithValue("@UserId", userId);
                            cmd.Parameters.AddWithValue("@MZPId", detail.ZoneId);
                            cmd.Parameters.AddWithValue("@Reference", reference);

                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }

            return bookingId;
        }

        // ⚠️ ANCIENNE VERSION - Gardée pour compatibilité avec l'ancien code
        [Obsolete("Utilisez CreateBooking(userId, matchId, reservationDetails, totalPrice) à la place")]
        public int CreateBooking(int userId, int matchId, List<int> matchZonePriceIds, decimal totalPrice)
        {
            int bookingId;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // 1. Insert Booking
                string sqlBooking = "INSERT INTO Booking (UserId, MatchId, TotalTickets, TotalPrice) " +
                                    "OUTPUT INSERTED.Id VALUES (@UserId, @MatchId, @TotalTickets, @TotalPrice)";
                using (SqlCommand cmd = new SqlCommand(sqlBooking, conn))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@MatchId", matchId);
                    cmd.Parameters.AddWithValue("@TotalTickets", matchZonePriceIds.Count);
                    cmd.Parameters.AddWithValue("@TotalPrice", totalPrice);

                    bookingId = (int)cmd.ExecuteScalar();
                }

                // 2. Insert Tickets
                foreach (var mzpId in matchZonePriceIds)
                {
                    string reference = GenerateTicketReference(matchId, userId);
                    string sqlTicket = "INSERT INTO Ticket (BookingId, UserId, MatchZonePriceId, Reference) " +
                                       "VALUES (@BookingId, @UserId, @MZPId, @Reference)";
                    using (SqlCommand cmd = new SqlCommand(sqlTicket, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@MZPId", mzpId);
                        cmd.Parameters.AddWithValue("@Reference", reference);

                        cmd.ExecuteNonQuery();
                    }
                }
            }

            return bookingId;
        }

        // Génération du code unique pour chaque ticket
        private string GenerateTicketReference(int matchId, int userId)
        {
            string date = DateTime.Now.ToString("yyMMdd");
            string unique = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            return $"WAC-M{matchId}-U{userId}-{date}-{unique}";
        }
    }
}