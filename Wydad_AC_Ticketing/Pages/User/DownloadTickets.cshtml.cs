using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data.SqlClient;
using System.Text;
using Wydad_AC_Ticketing.Models;
using QRCoder;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class DownloadTicketsModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<DownloadTicketsModel> _logger;
        private readonly string _connectionString;
        private readonly IWebHostEnvironment _env;

        public DownloadTicketsModel(IConfiguration config, ILogger<DownloadTicketsModel> logger, IWebHostEnvironment env)
        {
            _config = config;
            _logger = logger;
            _env = env;
            _connectionString = config.GetConnectionString("DefaultConnection") ?? throw new ArgumentNullException("Connection string not found");
        }

        public async Task<IActionResult> OnGetAsync(int bookingId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    TempData["Error"] = "Vous devez être connecté";
                    return RedirectToPage("/Account/Login");
                }

                var bookingData = await GetBookingDataForTicket(bookingId, userId.Value);

                if (bookingData == null)
                {
                    TempData["Error"] = "Réservation introuvable ou non payée";
                    return RedirectToPage("/User/MyBookings");
                }

                // Obtenir l'URL du logo WAC
                string wacLogoUrl = await GetWacLogoUrl();

                var htmlContent = GenerateTicketsHtml(bookingData, wacLogoUrl);
                string fileName = $"Billets_WAC_{bookingData.BookingReference}.html";

                // Retourner le fichier HTML pour téléchargement
                var bytes = Encoding.UTF8.GetBytes(htmlContent);
                return File(bytes, "text/html", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération des billets");
                TempData["Error"] = "Erreur lors de la génération des billets";
                return RedirectToPage("/User/MyBookings");
            }
        }

        private async Task<BookingTicketData?> GetBookingDataForTicket(int bookingId, int userId)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                var sql = @"
                    SELECT 
                        b.Id, b.BookingDate, b.TotalTickets, b.TotalPrice, b.Status,
                        m.MatchDateTime, m.MatchLocation,
                        th.Name AS HomeTeam, th.ShortName AS HomeTeamShort,
                        tv.Name AS VisitorTeam, tv.ShortName AS VisitorTeamShort,
                        c.name AS CompetitionName, c.logo AS CompetitionLogo,
                        u.Prenom, u.Nom, u.Email, u.CIN
                    FROM Booking b
                    INNER JOIN Match m ON b.MatchId = m.Id
                    INNER JOIN Teams th ON m.TeamHomeId = th.Id
                    INNER JOIN Teams tv ON m.TeamVisitorId = tv.Id
                    INNER JOIN Competition c ON m.CompetitionId = c.Id
                    INNER JOIN Users u ON b.UserId = u.Id
                    WHERE b.Id = @BookingId AND b.UserId = @UserId AND b.Status = 'Paid'";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@BookingId", bookingId);
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var booking = new BookingTicketData
                            {
                                BookingId = reader.GetInt32(0),
                                BookingDate = reader.GetDateTime(1),
                                TotalTickets = reader.GetInt32(2),
                                TotalPrice = reader.GetDecimal(3),
                                MatchDateTime = reader.GetDateTime(5),
                                MatchLocation = reader.GetString(6),
                                HomeTeam = reader.GetString(7),
                                HomeTeamShort = reader.GetString(8),
                                VisitorTeam = reader.GetString(9),
                                VisitorTeamShort = reader.GetString(10),
                                CompetitionName = reader.GetString(11),
                                CompetitionLogo = reader.IsDBNull(12) ? null : (byte[]?)reader[12],
                                UserFirstName = reader.GetString(13),
                                UserLastName = reader.GetString(14),
                                UserEmail = reader.GetString(15),
                                UserCIN = reader.GetString(16),
                                BookingReference = $"WAC-{reader.GetInt32(0):D6}"
                            };

                            reader.Close();
                            booking.Tickets = await GetTicketsForDisplay(conn, bookingId);
                            return booking;
                        }
                    }
                }
            }
            return null;
        }

        private async Task<List<TicketDisplayData>> GetTicketsForDisplay(SqlConnection conn, int bookingId)
        {
            var tickets = new List<TicketDisplayData>();

            var sql = @"
                SELECT t.Reference, z.Name AS ZoneName, z.type AS ZoneType, mzp.Price
                FROM Ticket t
                INNER JOIN MatchZonePrice mzp ON t.MatchZonePriceId = mzp.Id
                INNER JOIN ZoneStade z ON mzp.ZoneStadeId = z.Id
                WHERE t.BookingId = @BookingId AND t.Status = 'Active'
                ORDER BY z.Name";

            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@BookingId", bookingId);

                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tickets.Add(new TicketDisplayData
                        {
                            Reference = reader.GetString(0),
                            ZoneName = reader.GetString(1),
                            ZoneType = reader.GetString(2),
                            Price = reader.GetDecimal(3)
                        });
                    }
                }
            }

            return tickets;
        }

        private string GenerateQRCode(string data)
        {
            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
                using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
                {
                    byte[] qrCodeBytes = qrCode.GetGraphic(20);
                    return Convert.ToBase64String(qrCodeBytes);
                }
            }
        }

        private string GenerateBarcode(string data)
        {
            var svg = new StringBuilder();
            svg.Append("<svg width='35' height='100' viewBox='0 0 35 100'>");

            int y = 5;
            foreach (char c in data)
            {
                int height = (c % 3) + 2;
                svg.Append($"<rect x='8' y='{y}' width='18' height='{height}' fill='white'/>");
                y += height + 1;
            }

            svg.Append("</svg>");

            return svg.ToString();
        }

        private string GenerateTicketsHtml(BookingTicketData booking, string wacLogoUrl)
        {
            var html = new StringBuilder();

            string competitionLogoBase64 = booking.CompetitionLogo != null
                ? Convert.ToBase64String(booking.CompetitionLogo)
                : "";

            html.Append($@"
<!DOCTYPE html>
<html lang='fr'>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>Billets WYDAD AC</title>
    <style>
        * {{
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }}

        body {{
            font-family: 'Helvetica Neue', Arial, sans-serif;
            background: #f5f5f5;
            padding: 10px;
        }}

        @page {{
            size: 5.5in 2in;
            margin: 0.1in;
        }}

        .ticket-container {{
            width: 5.5in;
            height: 2in;
            margin: 0 auto 10px auto;
            page-break-after: always;
            background: white;
            border: 2px solid #ddd;
            display: flex;
            position: relative;
            overflow: hidden;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
        }}

        .ticket-sidebar {{
            background: #63212c;
            width: 0.7in;
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: flex-start;
            padding: 15px 0;
            color: white;
        }}

        .sidebar-top {{
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 10px;
        }}

        .wydad-logo {{
            width: 0.5in;
            height: 0.5in;
            display: flex;
            align-items: center;
            justify-content: center;
        }}

        .wydad-logo img {{
            width: 100%;
            height: 100%;
            object-fit: contain;
            filter: brightness(0) invert(1);
        }}

        .wydad-text {{
            display: none;
        }}

        .sidebar-barcode {{
            margin-top: 15px;
            writing-mode: vertical-lr;
            transform: rotate(180deg);
            display: flex;
            flex-direction: column;
            align-items: center;
        }}

        .sidebar-barcode svg {{
            width: 0.4in;
            height: auto;
            max-height: 1in;
        }}

        .ticket-main {{
            flex: 1;
            padding: 5px 8px;
            display: flex;
            flex-direction: column;
            height: 100%;
        }}

        .ticket-header {{
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 4px;
            padding-bottom: 4px;
            border-bottom: 1px solid rgba(99, 33, 44, 0.2);
        }}

        .competition-section {{
            display: flex;
            align-items: center;
            gap: 6px;
            flex: 1;
        }}

        .competition-badge {{
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 2px;
        }}

        .competition-logo {{
            width: 0.45in;
            height: 0.45in;
            border-radius: 50%;
            padding: 2px;
            object-fit: contain;
            background: white;
        }}

        .competition-logo.empty {{
            display: flex;
            align-items: center;
            justify-content: center;
            font-weight: bold;
            color: #c41e3a;
            font-size: 8px;
        }}

        .match-info {{
            text-align: center;
            flex: 1;
        }}

        .competition-title {{
            font-size: 7px;
            font-weight: bold;
            color: #666;
            text-transform: uppercase;
            letter-spacing: 1px;
            margin-bottom: 3px;
        }}

        .match-teams {{
            font-size: 16px;
            font-weight: 900;
            line-height: 1.1;
        }}

        .vs-text {{
            font-size: 11px;
            color: #c41e3a;
            font-weight: bold;
            margin: 0 5px;
        }}

        .qr-code {{
            display: flex;
            flex-direction: column;
            align-items: center;
        }}

        .qr-image {{
            width: 0.55in;
            height: 0.55in;
            border: 2px solid #63212c;
            background: white;
            padding: 2px;
        }}

        .qr-label {{
            font-size: 6px;
            font-weight: bold;
            color: #63212c;
            margin-top: 2px;
        }}

        .ticket-details {{
            display: grid;
            grid-template-columns: 50% 50%;
            gap: 8px;
            flex: 1;
            margin-bottom: 5px;
            min-height: 0;
        }}

        .details-left {{
            display: flex;
            flex-direction: column;
            gap: 0;
            min-height: 0;
        }}

        .match-details {{
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 4px;
            flex-shrink: 0;
        }}

        .detail-item {{
            background: #f8f8f8;
            padding: 3px 4px;
            border-radius: 3px;
            border: 1px solid #ddd;
        }}

        .detail-item.zone-item {{
            background: linear-gradient(135deg, #fff5e6 0%, #ffe8cc 100%);
            border: 2px solid #63212c;
        }}

        .detail-label {{
            font-size: 6px;
            font-weight: bold;
            color: #63212c;
            text-transform: uppercase;
            margin-bottom: 1px;
        }}

        .detail-value {{
            font-size: 9px;
            font-weight: bold;
            color: #333;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }}

        .detail-value.stade-value {{
            font-size: 8px;
            max-width: 70px;
        }}

        .detail-value.zone-value {{
            font-size: 10px;
            color: #63212c;
            line-height: 1.1;
        }}

        .zone-section {{
            display: none;
        }}

        .details-right {{
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            min-height: 0;
        }}

        .user-info {{
            background: #f9f9f9;
            padding: 5px 6px;
            border-radius: 4px;
            border: 1px solid #e0e0e0;
            flex-shrink: 0;
        }}

        .info-row {{
            font-size: 7px;
            color: #333;
            margin-bottom: 3px;
            line-height: 1.2;
        }}

        .info-row:last-child {{
            margin-bottom: 0;
        }}

        .info-label {{
            font-weight: bold;
            color: #63212c;
            display: inline-block;
            min-width: 35px;
        }}

        .barcode-section {{
            display: none;
        }}

        .ticket-footer {{
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding-top: 5px;
            border-top: 2px solid rgba(99, 33, 44, 0.2);
        }}

        .reference-section {{
            flex: 1;
        }}

        .reference-label {{
            font-size: 6px;
            color: #666;
            font-weight: bold;
            margin-bottom: 1px;
            text-transform: uppercase;
        }}

        .reference-value {{
            font-size: 8px;
            font-weight: bold;
            color: #63212c;
            font-family: 'Courier New', monospace;
        }}

        .price-badge {{
            background: #e8f5e9;
            border: 2px solid #4caf50;
            padding: 4px 8px;
            border-radius: 4px;
            text-align: center;
            min-width: 60px;
        }}

        .price-label {{
            font-size: 6px;
            color: #2e7d32;
            font-weight: bold;
            margin-bottom: 1px;
            text-transform: uppercase;
        }}

        .price-value {{
            font-size: 11px;
            font-weight: bold;
            color: #1b5e20;
        }}

        .legal-text {{
            font-size: 5px;
            color: #666;
            text-align: center;
            margin-top: 3px;
            font-style: italic;
            line-height: 1.1;
        }}

        @media print {{
            body {{
                background: white;
                padding: 0;
                margin: 0;
            }}
            
            .ticket-container {{
                page-break-after: always;
                box-shadow: none;
                border: 1px solid #ccc;
                margin-bottom: 0;
            }}
            
            .ticket-container:last-child {{
                page-break-after: auto;
            }}
        }}
    </style>
</head>
<body>");

            // Générer un billet pour chaque ticket
            for (int i = 0; i < booking.Tickets.Count; i++)
            {
                var ticket = booking.Tickets[i];
                string qrData = $"WAC-{booking.BookingReference}-{ticket.Reference}";
                string qrCodeBase64 = GenerateQRCode(qrData);
                string barcodeData = ticket.Reference.Length >= 8
                    ? ticket.Reference.Substring(ticket.Reference.Length - 8)
                    : ticket.Reference;
                string barcode = GenerateBarcode(barcodeData);

                // Formater le nom du stade
                string stadeDisplay = GetStadeDisplay(booking.MatchLocation);

                html.Append($@"
    <div class='ticket-container'>
        <div class='ticket-sidebar'>
            <div class='sidebar-top'>
                <div class='wydad-logo'>
                    <img src='{wacLogoUrl}' alt='WAC' />
                </div>
            </div>
            <div class='sidebar-barcode'>
                {barcode}
            </div>
        </div>

        <div class='ticket-main'>
            <div class='ticket-header'>
                <div class='competition-section'>
                    <div class='competition-badge'>
                        {(string.IsNullOrEmpty(competitionLogoBase64)
                            ? "<div class='competition-logo empty'></div>"
                            : $"<img src='data:image/png;base64,{competitionLogoBase64}' class='competition-logo' alt='Competition'/>")}
                    </div>
                    <div class='match-info'>
                        <div class='competition-title'>{booking.CompetitionName}</div>
                        <div class='match-teams'>
                            {booking.HomeTeamShort} <span class='vs-text'>VS</span> {booking.VisitorTeamShort}
                        </div>
                    </div>
                </div>

                <div class='qr-code'>
                    <img src='data:image/png;base64,{qrCodeBase64}' class='qr-image' alt='QR Code'/>
                </div>
            </div>

            <div class='ticket-details'>
                <div class='details-left'>
                    <div class='match-details'>
                        <div class='detail-item'>
                            <div class='detail-label'>Date</div>
                            <div class='detail-value'>{booking.MatchDateTime:dd/MM/yy}</div>
                        </div>
                        <div class='detail-item'>
                            <div class='detail-label'>Heure</div>
                            <div class='detail-value'>{booking.MatchDateTime:HH:mm}</div>
                        </div>
                        <div class='detail-item'>
                            <div class='detail-label'>Stade</div>
                            <div class='detail-value stade-value' title='{booking.MatchLocation}'>{stadeDisplay}</div>
                        </div>
                        <div class='detail-item zone-item'>
                            <div class='detail-label'>Zone</div>
                            <div class='detail-value zone-value'>{GetZoneDisplay(ticket.ZoneName, ticket.ZoneType)}</div>
                        </div>
                    </div>
                </div>

                <div class='details-right'>
                    <div class='user-info'>
                        <div class='info-row'>
                            <span class='info-label'>Nom:</span> {booking.UserFirstName} {booking.UserLastName}
                        </div>
                        <div class='info-row'>
                            <span class='info-label'>CIN:</span> {booking.UserCIN}
                        </div>
                        <div class='info-row'>
                            <span class='info-label'>Match:</span> {booking.HomeTeamShort} vs {booking.VisitorTeamShort}
                        </div>
                        <div class='info-row'>
                            <span class='info-label'>Émis:</span> {booking.BookingDate:dd/MM/yy HH:mm}
                        </div>
                        <div class='info-row'>
                            <span class='info-label'>Billet:</span> {i + 1}/{booking.TotalTickets}
                        </div>
                    </div>
                </div>
            </div>

            <div class='ticket-footer'>
                <div class='reference-section'>
                    <div class='reference-label'>Référence</div>
                    <div class='reference-value'>{ticket.Reference}</div>
                </div>

                <div class='price-badge'>
                    <div class='price-label'>Prix</div>
                    <div class='price-value'>{ticket.Price:F0} DH</div>
                </div>
            </div>

            <div class='legal-text'>
                Ce billet est personnel et non transférable | Pièce d'identité obligatoire | Non remboursable
            </div>
        </div>
    </div>");
            }

            html.Append(@"
</body>
</html>");

            return html.ToString();
        }

        private string GetStadeDisplay(string location)
        {
            // Supprimer "Stade " si présent
            string stadeName = location.StartsWith("Stade ")
                ? location.Substring(6)
                : location;

            // Si le nom est court, le garder tel quel
            if (stadeName.Length <= 12)
                return stadeName;

            // Trouver le premier espace après 8 caractères
            int spaceIndex = stadeName.IndexOf(' ', 8);

            if (spaceIndex > 0 && spaceIndex <= 12)
            {
                // Tronquer à l'espace
                return stadeName.Substring(0, spaceIndex) + "...";
            }
            else
            {
                // Tronquer à 10 caractères
                return stadeName.Substring(0, 10) + "...";
            }
        }

        private string GetZoneDisplay(string zoneName, string zoneType)
        {
            // Formater la zone pour qu'elle tienne dans l'espace
            string display = $"{zoneName} - {zoneType}";

            if (display.Length <= 18)
                return display;

            // Tronquer le nom de zone si nécessaire
            if (zoneName.Length > 10)
            {
                zoneName = zoneName.Substring(0, 8) + "..";
            }

            return $"{zoneName} - {zoneType}";
        }

        private async Task<string> GetWacLogoUrl()
        {
            try
            {
                // Chemin vers le logo WAC dans wwwroot/images
                string logoPath = Path.Combine(_env.WebRootPath, "images", "Logo_Wydad_AC.png");

                if (System.IO.File.Exists(logoPath))
                {
                    // Lire le fichier et convertir en base64
                    byte[] logoBytes = await System.IO.File.ReadAllBytesAsync(logoPath);
                    string base64String = Convert.ToBase64String(logoBytes);
                    return $"data:image/png;base64,{base64String}";
                }
                else
                {
                    _logger.LogWarning("Logo WAC introuvable à : {LogoPath}", logoPath);
                    // Fallback vers l'URL externe si le logo local n'existe pas
                    return "https://www.clubs.ma/assets/images/widad-athletic-club-wac/club/logo/ca236ac3354f867cabf2af6983f82554.jpg";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement du logo WAC");
                // Fallback vers l'URL externe en cas d'erreur
                return "https://www.clubs.ma/assets/images/widad-athletic-club-wac/club/logo/ca236ac3354f867cabf2af6983f82554.jpg";
            }
        }
    }

    // Classes de données
    public class BookingTicketData
    {
        public int BookingId { get; set; }
        public string BookingReference { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime MatchDateTime { get; set; }
        public string MatchLocation { get; set; } = string.Empty;
        public string HomeTeam { get; set; } = string.Empty;
        public string HomeTeamShort { get; set; } = string.Empty;
        public string VisitorTeam { get; set; } = string.Empty;
        public string VisitorTeamShort { get; set; } = string.Empty;
        public string CompetitionName { get; set; } = string.Empty;
        public byte[]? CompetitionLogo { get; set; }
        public string UserFirstName { get; set; } = string.Empty;
        public string UserLastName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserCIN { get; set; } = string.Empty;
        public List<TicketDisplayData> Tickets { get; set; } = new();
    }

    public class TicketDisplayData
    {
        public string Reference { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public string ZoneType { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}