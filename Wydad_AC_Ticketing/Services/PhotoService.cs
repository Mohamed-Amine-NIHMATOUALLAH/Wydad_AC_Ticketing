using Microsoft.AspNetCore.Http;

namespace Wydad_AC_Ticketing.Services
{
    public static class PhotoService
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif" };
        private static readonly string[] AllowedMimeTypes = { "image/jpeg", "image/png", "image/gif" };
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB

        public static async Task<byte[]> ProcessProfilePhotoAsync(IFormFile photoFile)
        {
            if (photoFile == null || photoFile.Length == 0)
                return null;

            // Validation de la taille
            if (photoFile.Length > MaxFileSize)
                throw new InvalidOperationException($"La photo ne peut pas dépasser {MaxFileSize / 1024 / 1024}MB");

            // Validation de l'extension
            var extension = Path.GetExtension(photoFile.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
                throw new InvalidOperationException("Seuls les fichiers JPG, PNG et GIF sont autorisés");

            // Validation basique du type MIME
            var contentType = photoFile.ContentType.ToLowerInvariant();
            if (!AllowedMimeTypes.Contains(contentType))
                throw new InvalidOperationException("Type de fichier non autorisé");

            // Lecture du fichier
            using var memoryStream = new MemoryStream();
            await photoFile.CopyToAsync(memoryStream);

            // Validation basique du header du fichier
            if (!IsValidImageHeader(memoryStream.ToArray()))
                throw new InvalidOperationException("Le fichier n'est pas une image valide");

            // Retourner les bytes (sans redimensionnement pour compatibilité)
            return memoryStream.ToArray();
        }

        private static bool IsValidImageHeader(byte[] bytes)
        {
            if (bytes.Length < 8) return false;

            // JPEG
            if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                return true;

            // PNG
            if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                return true;

            // GIF
            if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46)
                return true;

            return false;
        }

        public static string GetImageMimeType(byte[] imageData)
        {
            if (imageData == null || imageData.Length < 8)
                return "application/octet-stream";

            // JPEG
            if (imageData[0] == 0xFF && imageData[1] == 0xD8 && imageData[2] == 0xFF)
                return "image/jpeg";

            // PNG
            if (imageData[0] == 0x89 && imageData[1] == 0x50 && imageData[2] == 0x4E && imageData[3] == 0x47)
                return "image/png";

            // GIF
            if (imageData[0] == 0x47 && imageData[1] == 0x49 && imageData[2] == 0x46)
                return "image/gif";

            return "application/octet-stream";
        }
    }
}