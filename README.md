# Wydad AC Ticketing System

Un système de gestion de billetterie professionnel pour le Wydad Athletic Club.

## Configuration

### Configuration locale

1. Créez un fichier `appsettings.Development.json` dans le dossier `Wydad_AC_Ticketing/` :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER\\SQLEXPRESS;Database=Wydad_AC_Ticketing;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Wydad_AC_Ticketing": "Debug"
    }
  },
  "Stripe": {
    "PublishableKey": "pk_test_YOUR_PUBLISHABLE_KEY_HERE",
    "SecretKey": "sk_test_YOUR_SECRET_KEY_HERE",
    "WebhookSecret": "whsec_YOUR_WEBHOOK_SECRET_HERE"
  },
  "AllowedHosts": "*"
}
```

2. Remplacez les valeurs par vos clés Stripe réelles :
   - Obtenez vos clés depuis le tableau de bord Stripe
   - **N'ajoutez JAMAIS ces fichiers de configuration à Git**

### Variables d'environnement (Alternative recommandée)

Pour la production, utilisez les variables d'environnement :

```powershell
$env:ConnectionStrings__DefaultConnection = "Your connection string"
$env:Stripe__PublishableKey = "pk_test_..."
$env:Stripe__SecretKey = "sk_test_..."
$env:Stripe__WebhookSecret = "whsec_..."
```

## Installation

1. Clonez le repository :
```bash
git clone https://github.com/Mohamed-Amine-NIHMATOUALLAH/Wydad_AC_Ticketing.git
cd Wydad_AC_Ticketing
```

2. Restaurez les packages NuGet :
```bash
dotnet restore
```

3. Appliquez les migrations de base de données :
```bash
dotnet ef database update
```

4. Lancez l'application :
```bash
dotnet run
```

## Sécurité

?? **IMPORTANT** : 

- Les fichiers de configuration contenant des secrets (`appsettings.json`, `appsettings.Development.json`) sont ignorés par Git
- Utilisez `appsettings.example.json` comme modèle
- **Ne commitez JAMAIS vos clés API, tokens ou secrets**
- Utilisez les variables d'environnement pour les données sensibles

## Architecture

- **Framework** : ASP.NET Core 6
- **Frontend** : Razor Pages
- **Base de données** : SQL Server
- **Paiements** : Stripe

## Fonctionnalités principales

- Gestion des abonnements
- Réservation de tickets
- Gestion des matchs et compétitions
- Tableau de bord administrateur
- Paiements sécurisés via Stripe

## Licence

Propriétaire - Wydad Athletic Club
