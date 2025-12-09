using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using System.Text.Json;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class ReservationModel : PageModel
    {
        private readonly MatchDAO _matchDAO;
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly UserDAO _userDAO;
        private readonly TicketDAO _ticketDAO;
        private readonly ILogger<ReservationModel> _logger;

        public Match? Match { get; set; }
        public List<MatchZonePrice> AvailableZones { get; set; } = new List<MatchZonePrice>();
        public Models.User? CurrentUser { get; set; }

        // ?? Propriétés pour les statistiques de capacité
        public int TotalCapacity { get; set; }
        public int TotalReserved { get; set; }
        public int TotalAvailable { get; set; }
        public double OccupancyPercent { get; set; }
        public Dictionary<int, int> RemainingCapacityByZone { get; set; } = new Dictionary<int, int>();

        [BindProperty]
        public int MatchId { get; set; }

        [BindProperty]
        public int UserId { get; set; }

        [BindProperty]
        public Dictionary<int, int> ZoneQuantities { get; set; } = new Dictionary<int, int>();

        public ReservationModel(IConfiguration config, ILogger<ReservationModel> logger)
        {
            _matchDAO = new MatchDAO(config, null);
            _matchZonePriceDAO = new MatchZonePriceDAO(config, null);
            _userDAO = new UserDAO(config, null);
            _ticketDAO = new TicketDAO(config, null); // ??
            _logger = logger;
        }

        public IActionResult OnGet(int matchId, int userId)
        {
            try
            {
                var sessionUserId = HttpContext.Session.GetInt32("UserId");
                if (!sessionUserId.HasValue || sessionUserId.Value != userId)
                {
                    _logger.LogWarning($"Accès non autorisé. Session: {sessionUserId}, Demandé: {userId}");
                    return RedirectToPage("/Account/Login");
                }

                MatchId = matchId;
                UserId = userId;

                Match = _matchDAO.GetMatchById(matchId);
                if (Match == null)
                {
                    _logger.LogError($"Match introuvable avec ID: {matchId}");
                    TempData["Error"] = "Match introuvable";
                    return RedirectToPage("/User/UserListeMatch");
                }

                AvailableZones = _matchZonePriceDAO.GetAllForMatch(matchId)
                    .Where(z => z.Status == "Available")
                    .ToList();

                _logger.LogInformation($"Zones disponibles: {AvailableZones.Count}");

                if (!AvailableZones.Any())
                {
                    TempData["Error"] = "Aucune zone disponible pour ce match";
                    return RedirectToPage("/User/UserListeMatch");
                }

                // ?? CALCUL DES CAPACITÉS RÉELLES
                CalculateCapacities(matchId);

                CurrentUser = _userDAO.GetUserById(userId);
                if (CurrentUser == null)
                {
                    _logger.LogError($"Utilisateur introuvable: {userId}");
                    return RedirectToPage("/Account/Login");
                }

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans OnGet");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/UserListeMatch");
            }
        }

        /// <summary>
        /// ?? Calcule les capacités totales et disponibles
        /// </summary>
        private void CalculateCapacities(int matchId)
        {
            // Capacité totale de toutes les zones
            TotalCapacity = AvailableZones.Sum(z => z.ZoneStade?.Capacity ?? 0);

            // Nombre total de tickets déjà réservés
            TotalReserved = _ticketDAO.GetTotalReservedTickets(matchId);

            // Capacité restante
            TotalAvailable = TotalCapacity - TotalReserved;

            // Pourcentage d'occupation
            OccupancyPercent = TotalCapacity > 0
                ? (TotalReserved * 100.0 / TotalCapacity)
                : 0;

            // Capacité restante par zone (pour limiter les sélections)
            RemainingCapacityByZone = _ticketDAO.GetRemainingCapacityByZone(matchId);

            _logger.LogInformation(
                $"Match {matchId}: Capacité totale={TotalCapacity}, " +
                $"Réservé={TotalReserved}, Disponible={TotalAvailable}, " +
                $"Occupation={OccupancyPercent:F1}%"
            );
        }

        public IActionResult OnPost()
        {
            try
            {
                var sessionUserId = HttpContext.Session.GetInt32("UserId");
                if (!sessionUserId.HasValue || sessionUserId.Value != UserId)
                {
                    return RedirectToPage("/Account/Login");
                }

                var selectedZones = ZoneQuantities.Where(kvp => kvp.Value > 0).ToList();

                if (!selectedZones.Any())
                {
                    TempData["Error"] = "Veuillez sélectionner au moins une zone";
                    return OnGet(MatchId, UserId);
                }

                // ?? VÉRIFIER LA DISPONIBILITÉ AVANT DE VALIDER
                var remainingCapacity = _ticketDAO.GetRemainingCapacityByZone(MatchId);

                foreach (var zone in selectedZones)
                {
                    var zonePrice = _matchZonePriceDAO.GetById(zone.Key);
                    if (zonePrice == null || zonePrice.Status != "Available")
                    {
                        TempData["Error"] = "Une zone sélectionnée n'est plus disponible";
                        return OnGet(MatchId, UserId);
                    }

                    // Vérifier si la quantité demandée est disponible
                    int available = remainingCapacity.GetValueOrDefault(zonePrice.ZoneStadeId, 0);
                    if (zone.Value > available)
                    {
                        TempData["Error"] = $"Seulement {available} place(s) disponible(s) pour la zone {zonePrice.ZoneStade?.Name}";
                        return OnGet(MatchId, UserId);
                    }
                }

                decimal totalAmount = 0;
                var reservationDetails = new List<ReservationDetail>();

                foreach (var zone in selectedZones)
                {
                    var zonePrice = _matchZonePriceDAO.GetById(zone.Key);
                    if (zonePrice != null && zonePrice.Status == "Available")
                    {
                        var zoneName = zonePrice.ZoneStade?.Name ?? "Zone";
                        totalAmount += zonePrice.Price * zone.Value;

                        reservationDetails.Add(new ReservationDetail
                        {
                            ZoneId = zone.Key,
                            ZoneName = zoneName,
                            Quantity = zone.Value,
                            Price = zonePrice.Price
                        });

                        _logger.LogInformation($"Zone ajoutée: {zoneName} x{zone.Value} = {zonePrice.Price * zone.Value} DH");
                    }
                }

                // Stocker dans la session
                HttpContext.Session.SetInt32("ReservationMatchId", MatchId);
                HttpContext.Session.SetString("ReservationDetails",
                    JsonSerializer.Serialize(reservationDetails));
                HttpContext.Session.SetString("ReservationTotal", totalAmount.ToString("F2"));

                var totalTickets = reservationDetails.Sum(r => r.Quantity);
                _logger.LogInformation($"Réservation: Match {MatchId}, {totalTickets} tickets, {totalAmount:F2} DH");

                return RedirectToPage("/User/Invoice", new { matchId = MatchId, userId = UserId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans OnPost");
                TempData["Error"] = "Une erreur est survenue lors de la réservation";
                return OnGet(MatchId, UserId);
            }
        }
    }
}