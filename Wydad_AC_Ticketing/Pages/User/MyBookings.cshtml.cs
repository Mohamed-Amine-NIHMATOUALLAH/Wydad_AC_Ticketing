using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data.SqlClient;
using Wydad_AC_Ticketing.Models;
using Wydad_AC_Ticketing.DATA;
using System.Text;
using iTextSharpText = iTextSharp.text;
using iTextSharpPdf = iTextSharp.text.pdf;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class MyBookingsModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<MyBookingsModel> _logger;
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly string _connectionString;

        public List<BookingViewModel> Bookings { get; set; } = new List<BookingViewModel>();
        public List<SubscriptionViewModel> Subscriptions { get; set; } = new List<SubscriptionViewModel>();
        public Models.User? CurrentUser { get; set; }

        public MyBookingsModel(
            IConfiguration config,
            ILogger<MyBookingsModel> logger,
            SubscriptionDAO subscriptionDAO)
        {
            _config = config;
            _logger = logger;
            _subscriptionDAO = subscriptionDAO;
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    _logger.LogWarning("Tentative d'accès à MyBookings sans session active");
                    return RedirectToPage("/Login");
                }

                CurrentUser = await GetUserByIdAsync(userId.Value);
                if (CurrentUser == null)
                {
                    _logger.LogError($"Utilisateur {userId} introuvable en base");
                    HttpContext.Session.Clear();
                    return RedirectToPage("/Login");
                }

                // Charger les données en parallèle
                var bookingsTask = GetUserBookingsAsync(userId.Value);
                var subscriptionsTask = GetUserSubscriptionsAsync(userId.Value);

                await Task.WhenAll(bookingsTask, subscriptionsTask);

                Bookings = await bookingsTask;
                Subscriptions = await subscriptionsTask;

                _logger.LogInformation($"Données chargées pour utilisateur {userId}: {Bookings.Count} réservations, {Subscriptions.Count} abonnements");
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans MyBookings OnGetAsync");
                TempData["Error"] = "Une erreur est survenue lors du chargement de vos données";
                return Page();
            }
        }

        private async Task<Models.User?> GetUserByIdAsync(int userId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = @"SELECT Id, Prenom, Nom, Email, Telephone, CIN, Date_Naissance, 
                                Password, Adresse, Photo_Profile, Is_Admin 
                                FROM Users WHERE Id = @UserId";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                return new Models.User
                                {
                                    Id = reader.GetInt32(0),
                                    Prenom = reader.GetString(1),
                                    Nom = reader.GetString(2),
                                    Email = reader.GetString(3),
                                    Telephone = reader.GetString(4),
                                    CIN = reader.GetString(5),
                                    Date_Naissance = reader.GetDateTime(6),
                                    Password = reader.GetString(7),
                                    Adresse = reader.IsDBNull(8) ? null : reader.GetString(8),
                                    Photo_Profile = reader.IsDBNull(9) ? null : (byte[])reader[9],
                                    Is_Admin = reader.GetBoolean(10)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors du chargement de l'utilisateur {userId}");
            }
            return null;
        }

        private async Task<List<BookingViewModel>> GetUserBookingsAsync(int userId)
        {
            var bookings = new List<BookingViewModel>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = @"
                        SELECT 
                            b.Id, b.BookingDate, b.TotalTickets, b.TotalPrice, b.Status,
                            m.Id AS MatchId, m.MatchDateTime, m.MatchLocation,
                            th.ShortName AS HomeTeam, th.Logo AS HomeLogo,
                            tv.ShortName AS VisitorTeam, tv.Logo AS VisitorLogo,
                            c.name AS CompetitionName
                        FROM Booking b
                        INNER JOIN Match m ON b.MatchId = m.Id
                        INNER JOIN Teams th ON m.TeamHomeId = th.Id
                        INNER JOIN Teams tv ON m.TeamVisitorId = tv.Id
                        INNER JOIN Competition c ON m.CompetitionId = c.Id
                        WHERE b.UserId = @UserId
                        ORDER BY b.BookingDate DESC";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                bookings.Add(new BookingViewModel
                                {
                                    BookingId = reader.GetInt32(0),
                                    BookingDate = reader.GetDateTime(1),
                                    TotalTickets = reader.GetInt32(2),
                                    TotalPrice = reader.GetDecimal(3),
                                    Status = reader.GetString(4),
                                    MatchId = reader.GetInt32(5),
                                    MatchDateTime = reader.GetDateTime(6),
                                    MatchLocation = reader.GetString(7),
                                    HomeTeam = reader.GetString(8),
                                    VisitorTeam = reader.GetString(10),
                                    CompetitionName = reader.GetString(12),
                                    BookingReference = $"WAC-B{reader.GetInt32(0):D6}"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors du chargement des réservations pour utilisateur {userId}");
            }
            return bookings;
        }

        private async Task<List<SubscriptionViewModel>> GetUserSubscriptionsAsync(int userId)
        {
            var subscriptions = new List<SubscriptionViewModel>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = @"
                        SELECT 
                            us.Id, us.PurchaseDate, us.Price, us.Status, us.CardNumber, 
                            us.ExpiryDate, us.CreatedAt,
                            st.Name as TypeName, st.Category,
                            s.Name as SeasonName
                        FROM UserSubscription us
                        JOIN SubscriptionType st ON us.SubscriptionTypeId = st.Id
                        JOIN SubscriptionSeason s ON us.SeasonId = s.Id
                        WHERE us.UserId = @UserId
                        ORDER BY us.CreatedAt DESC";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var subscriptionId = reader.GetInt32(0);
                                subscriptions.Add(new SubscriptionViewModel
                                {
                                    SubscriptionId = subscriptionId,
                                    PurchaseDate = reader.GetDateTime(1),
                                    Price = reader.GetDecimal(2),
                                    Status = reader.GetString(3),
                                    CardNumber = reader.GetString(4),
                                    ExpiryDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                                    CreatedAt = reader.GetDateTime(6),
                                    TypeName = reader.GetString(7),
                                    Category = reader.GetString(8),
                                    SeasonName = reader.GetString(9),
                                    SubscriptionReference = $"WAC-S{subscriptionId:D6}"  // Utiliser la même logique que le modèle
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors du chargement des abonnements pour utilisateur {userId}");
            }
            return subscriptions;
        }

        // ✅ SÉCURITÉ: Vérifier que l'utilisateur possède bien cette réservation
        public async Task<IActionResult> OnPostCancelBookingAsync(int bookingId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Login");
                }

                // Vérifier que la réservation appartient à l'utilisateur
                bool isOwner = await IsBookingOwnerAsync(bookingId, userId.Value);
                if (!isOwner)
                {
                    _logger.LogWarning($"Utilisateur {userId} a tenté d'annuler une réservation qui ne lui appartient pas (BookingId: {bookingId})");
                    TempData["Error"] = "Cette réservation ne vous appartient pas";
                    return RedirectToPage();
                }

                // Vérifier que la réservation peut être annulée
                bool canCancel = await CanCancelBookingAsync(bookingId);
                if (!canCancel)
                {
                    TempData["Error"] = "Cette réservation ne peut plus être annulée";
                    return RedirectToPage();
                }

                await CancelBookingAsync(bookingId, userId.Value);
                TempData["Success"] = "Réservation annulée avec succès";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de l'annulation de la réservation {bookingId}");
                TempData["Error"] = "Erreur lors de l'annulation";
                return RedirectToPage();
            }
        }

        public async Task<IActionResult> OnPostCancelSubscriptionAsync(int subscriptionId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Login");
                }

                // Vérifier que l'abonnement appartient à l'utilisateur
                bool isOwner = await IsSubscriptionOwnerAsync(subscriptionId, userId.Value);
                if (!isOwner)
                {
                    _logger.LogWarning($"Utilisateur {userId} a tenté d'annuler un abonnement qui ne lui appartient pas (SubscriptionId: {subscriptionId})");
                    TempData["Error"] = "Cet abonnement ne vous appartient pas";
                    return RedirectToPage();
                }

                bool success = _subscriptionDAO.CancelSubscription(subscriptionId);
                if (success)
                {
                    TempData["Success"] = "Abonnement annulé avec succès";
                    _logger.LogInformation($"Abonnement {subscriptionId} annulé par utilisateur {userId}");
                }
                else
                {
                    TempData["Error"] = "Erreur lors de l'annulation de l'abonnement";
                }

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de l'annulation de l'abonnement {subscriptionId}");
                TempData["Error"] = "Erreur lors de l'annulation";
                return RedirectToPage();
            }
        }

        public IActionResult OnPostPaySubscription(int subscriptionId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Login");
                }

                _logger.LogInformation($"🔄 Redirection vers paiement abonnement {subscriptionId}");

                // Rediriger directement vers la page de checkout Stripe pour abonnement
                return RedirectToPage("/Payment/SubscriptionCheckout", new { subscriptionId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de la redirection vers le paiement");
                TempData["Error"] = "Erreur lors du paiement";
                return RedirectToPage();
            }
        }

        public IActionResult OnGetDownloadGuichetFile(int subscriptionId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Login");
                }

                // Récupérer l'abonnement
                var subscription = _subscriptionDAO.GetSubscriptionById(subscriptionId);
                if (subscription == null || subscription.UserId != userId.Value)
                {
                    TempData["Error"] = "Abonnement non trouvé ou non autorisé";
                    return RedirectToPage();
                }

                if (subscription.Status != "Active")
                {
                    TempData["Error"] = "L'abonnement doit être actif pour télécharger la fiche guichet";
                    return RedirectToPage();
                }

                // Générer le PDF
                var pdfBytes = GenerateGuichetPDF(subscription);

                return File(pdfBytes, "application/pdf",
                    $"Fiche-Guichet-{subscription.SubscriptionReference}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du téléchargement de la fiche guichet");
                TempData["Error"] = "Erreur lors du téléchargement du fichier";
                return RedirectToPage();
            }
        }

        private byte[] GenerateGuichetPDF(UserSubscription subscription)
        {
            using (var memoryStream = new MemoryStream())
            {
                // Créer le document PDF avec alias
                var document = new iTextSharpText.Document(iTextSharpText.PageSize.A4, 20, 20, 30, 30);
                var writer = iTextSharpPdf.PdfWriter.GetInstance(document, memoryStream);

                document.Open();

                // Polices avec alias
                var titleFont = iTextSharpText.FontFactory.GetFont("Arial", 18, iTextSharpText.Font.BOLD, new iTextSharpText.BaseColor(210, 10, 10));
                var headerFont = iTextSharpText.FontFactory.GetFont("Arial", 14, iTextSharpText.Font.BOLD);
                var normalFont = iTextSharpText.FontFactory.GetFont("Arial", 12);
                var smallFont = iTextSharpText.FontFactory.GetFont("Arial", 10);

                // En-tête
                var header = new iTextSharpText.Paragraph("WYDAD ATHLETIC CLUB", titleFont);
                header.Alignment = iTextSharpText.Element.ALIGN_CENTER;
                header.SpacingAfter = 10f;
                document.Add(header);

                var subHeader = new iTextSharpText.Paragraph("FICHE DE RÉCUPÉRATION DE CARTE", headerFont);
                subHeader.Alignment = iTextSharpText.Element.ALIGN_CENTER;
                subHeader.SpacingAfter = 30f;
                document.Add(subHeader);

                // Ligne séparatrice
                var line = new iTextSharpText.pdf.draw.LineSeparator();
                document.Add(line);
                document.Add(new iTextSharpText.Paragraph(" "));

                // Informations de l'abonnement
                var sectionTitle = new iTextSharpText.Paragraph("INFORMATIONS DE L'ABONNEMENT", headerFont);
                sectionTitle.SpacingAfter = 15f;
                document.Add(sectionTitle);

                // Tableau des informations
                var table = new iTextSharpPdf.PdfPTable(2);
                table.WidthPercentage = 100;
                table.SetWidths(new float[] { 40, 60 });

                table.AddCell(new iTextSharpText.Phrase("Référence:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.SubscriptionReference ?? "N/A", normalFont));

                table.AddCell(new iTextSharpText.Phrase("Numéro de carte:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.CardNumber ?? "N/A", normalFont));

                table.AddCell(new iTextSharpText.Phrase("Type d'abonnement:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.SubscriptionType?.Name ?? "N/A", normalFont));

                table.AddCell(new iTextSharpText.Phrase("Catégorie:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.SubscriptionType?.Category ?? "N/A", normalFont));

                table.AddCell(new iTextSharpText.Phrase("Saison:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.Season?.Name ?? "N/A", normalFont));

                table.AddCell(new iTextSharpText.Phrase("Date d'activation:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.PurchaseDate.ToString("dd/MM/yyyy HH:mm"), normalFont));

                table.AddCell(new iTextSharpText.Phrase("Date d'expiration:", normalFont));
                table.AddCell(new iTextSharpText.Phrase(subscription.ExpiryDate?.ToString("dd/MM/yyyy") ?? "N/A", normalFont));

                document.Add(table);

                // Espacement
                document.Add(new iTextSharpText.Paragraph(" "));

                // Code de validation section
                var qrTitle = new iTextSharpText.Paragraph("CODE DE VALIDATION", headerFont);
                qrTitle.SpacingAfter = 10f;
                document.Add(qrTitle);

                var qrText = new iTextSharpText.Paragraph($"Code: {subscription.CardNumber}", normalFont);
                qrText.Alignment = iTextSharpText.Element.ALIGN_CENTER;
                qrText.SpacingAfter = 15f;
                document.Add(qrText);

                var instructionNote = new iTextSharpText.Paragraph("(Présentez ce code au guichet pour récupérer votre carte physique)", smallFont);
                instructionNote.Alignment = iTextSharpText.Element.ALIGN_CENTER;
                instructionNote.SpacingAfter = 20f;
                document.Add(instructionNote);

                // Instructions
                var instructionsTitle = new iTextSharpText.Paragraph("INSTRUCTIONS POUR LE GUICHET", headerFont);
                instructionsTitle.SpacingAfter = 10f;
                document.Add(instructionsTitle);

                var instructions = new iTextSharpText.Paragraph();
                instructions.Add(new iTextSharpText.Chunk("1. ", normalFont));
                instructions.Add(new iTextSharpText.Chunk("Présentez ce document au guichet des abonnements (Porte X, Stade Mohamed V)\n", normalFont));
                instructions.Add(new iTextSharpText.Chunk("2. ", normalFont));
                instructions.Add(new iTextSharpText.Chunk("Montrez votre pièce d'identité originale (CIN/Passeport)\n", normalFont));
                instructions.Add(new iTextSharpText.Chunk("3. ", normalFont));
                instructions.Add(new iTextSharpText.Chunk("Le code sera validé par le personnel\n", normalFont));
                instructions.Add(new iTextSharpText.Chunk("4. ", normalFont));
                instructions.Add(new iTextSharpText.Chunk("Signez le registre de réception\n", normalFont));
                instructions.Add(new iTextSharpText.Chunk("5. ", normalFont));
                instructions.Add(new iTextSharpText.Chunk("Récupérez votre carte physique d'abonné\n", normalFont));
                instructions.Add(new iTextSharpText.Chunk("6. ", normalFont));
                instructions.Add(new iTextSharpText.Chunk("Vérifiez que les informations sur la carte sont correctes", normalFont));

                document.Add(instructions);

                // Notes importantes
                document.Add(new iTextSharpText.Paragraph(" "));
                var notesTitle = new iTextSharpText.Paragraph("NOTES IMPORTANTES", headerFont);
                notesTitle.SpacingAfter = 10f;
                document.Add(notesTitle);

                var notes = new iTextSharpText.Paragraph();
                notes.Add(new iTextSharpText.Chunk("• ", normalFont));
                notes.Add(new iTextSharpText.Chunk("Cette carte est strictement personnelle et non transférable\n", normalFont));
                notes.Add(new iTextSharpText.Chunk("• ", normalFont));
                notes.Add(new iTextSharpText.Chunk("Présentez toujours votre carte à l'entrée du stade\n", normalFont));
                notes.Add(new iTextSharpText.Chunk("• ", normalFont));
                notes.Add(new iTextSharpText.Chunk("En cas de perte, contactez immédiatement le service abonnements\n", normalFont));
                notes.Add(new iTextSharpText.Chunk("• ", normalFont));
                notes.Add(new iTextSharpText.Chunk("La carte est valable uniquement pour la saison en cours\n", normalFont));
                notes.Add(new iTextSharpText.Chunk("• ", normalFont));
                notes.Add(new iTextSharpText.Chunk("Conservez ce document jusqu'à réception de la carte physique", normalFont));

                document.Add(notes);

                // Pied de page
                document.Add(new iTextSharpText.Paragraph(" "));
                var footer = new iTextSharpText.Paragraph(
                    "Stade Mohamed V, Casablanca | Tél: 0522 25 25 25 | Email: abonnements@wydad.ma\n" +
                    $"Document généré le {DateTime.Now:dd/MM/yyyy à HH:mm}",
                    smallFont
                );
                footer.Alignment = iTextSharpText.Element.ALIGN_CENTER;
                document.Add(footer);

                document.Close();

                return memoryStream.ToArray();
            }
        }


        private async Task<bool> IsBookingOwnerAsync(int bookingId, int userId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT COUNT(1) FROM Booking WHERE Id = @BookingId AND UserId = @UserId";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        return (int)await cmd.ExecuteScalarAsync() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans IsBookingOwnerAsync");
                return false;
            }
        }

        private async Task<bool> IsSubscriptionOwnerAsync(int subscriptionId, int userId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT COUNT(1) FROM UserSubscription WHERE Id = @SubscriptionId AND UserId = @UserId";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        return (int)await cmd.ExecuteScalarAsync() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans IsSubscriptionOwnerAsync");
                return false;
            }
        }

        private async Task<bool> CanCancelBookingAsync(int bookingId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = @"
                        SELECT b.Status, m.MatchDateTime
                        FROM Booking b
                        INNER JOIN Match m ON b.MatchId = m.Id
                        WHERE b.Id = @BookingId";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                string status = reader.GetString(0);
                                DateTime matchDateTime = reader.GetDateTime(1);

                                // Peut annuler si status = Pending ET match dans le futur
                                return status == "Pending" && matchDateTime > DateTime.Now;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans CanCancelBookingAsync");
            }
            return false;
        }

        private async Task CancelBookingAsync(int bookingId, int userId)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                // ✅ Utiliser une transaction pour garantir la cohérence
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Mettre à jour le statut de la réservation
                        var sql = @"
                            UPDATE Booking 
                            SET Status = 'Cancelled' 
                            WHERE Id = @BookingId AND UserId = @UserId";

                        using (var cmd = new SqlCommand(sql, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@BookingId", bookingId);
                            cmd.Parameters.AddWithValue("@UserId", userId);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        // Mettre à jour le statut des tickets associés
                        var sqlTickets = @"
                            UPDATE Ticket 
                            SET Status = 'Cancelled' 
                            WHERE BookingId = @BookingId";

                        using (var cmd = new SqlCommand(sqlTickets, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@BookingId", bookingId);
                            await cmd.ExecuteNonQueryAsync();
                        }

                        transaction.Commit();
                        _logger.LogInformation($"Réservation {bookingId} annulée avec succès pour utilisateur {userId}");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        _logger.LogError(ex, $"Erreur lors de l'annulation de la réservation {bookingId}");
                        throw;
                    }
                }
            }
        }
    }

    public class BookingViewModel
    {
        public int BookingId { get; set; }
        public string BookingReference { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public int MatchId { get; set; }
        public DateTime MatchDateTime { get; set; }
        public string MatchLocation { get; set; } = string.Empty;
        public string HomeTeam { get; set; } = string.Empty;
        public string VisitorTeam { get; set; } = string.Empty;
        public string CompetitionName { get; set; } = string.Empty;

        public string StatusBadgeClass => Status switch
        {
            "Active" => "badge-success",
            "Paid" => "badge-success",
            "Pending" => "badge-warning",
            "Cancelled" => "badge-danger",
            _ => "badge-secondary"
        };

        public string StatusText => Status switch
        {
            "Active" => "Actif",
            "Paid" => "Payé",
            "Pending" => "En attente",
            "Cancelled" => "Annulé",
            _ => Status
        };

        public bool CanCancel => Status == "Pending" && MatchDateTime > DateTime.Now;
        public bool CanDownload => Status == "Paid";
        public bool IsExpired => Status == "Pending" && DateTime.Now > BookingDate.AddHours(48);
    }

    public class SubscriptionViewModel
    {
        public int SubscriptionId { get; set; }
        public string SubscriptionReference { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = string.Empty;
        public string CardNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDate { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string SeasonName { get; set; } = string.Empty;

        public string StatusBadgeClass => Status switch
        {
            "Active" => "badge-success",
            "Pending" => "badge-warning",
            "Cancelled" => "badge-danger",
            "Expired" => "badge-secondary",
            _ => "badge-secondary"
        };

        public string StatusText => Status switch
        {
            "Active" => "Actif",
            "Pending" => "En attente de paiement",
            "Cancelled" => "Annulé",
            "Expired" => "Expiré",
            _ => Status
        };

        public bool CanPay => Status == "Pending";
        public bool CanCancel => Status == "Pending";
        public bool CanDownload => Status == "Active";
        public bool IsExpired => Status == "Pending" && DateTime.Now > CreatedAt.AddHours(48);
    }
}

