using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Services;

namespace Wydad_AC_Ticketing
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Register IHttpContextAccessor
            builder.Services.AddHttpContextAccessor();

            // Add services to the container.
            builder.Services.AddRazorPages();

            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // Configuration du logging
            builder.Services.AddLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddConsole();
                logging.AddDebug();
                logging.SetMinimumLevel(LogLevel.Information);
            });

            // HttpClient
            builder.Services.AddHttpClient();

            // ✅ REGISTER DAOs avec Factory Methods pour éviter l'ambiguïté

            // DBConnection - pas d'ambiguïté
            builder.Services.AddScoped<DBConnection>();

            // CompetitionDAO - utiliser le constructeur avec IConfiguration
            builder.Services.AddScoped<CompetitionDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                return new CompetitionDAO(config);
            });

            // TeamDAO - utiliser le constructeur avec IConfiguration et ILogger<TeamDAO>
            builder.Services.AddScoped<TeamDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                var logger = provider.GetRequiredService<ILogger<TeamDAO>>();
                return new TeamDAO(config, logger);
            });

            // MatchDAO - pas d'ambiguïté
            builder.Services.AddScoped<MatchDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                var logger = provider.GetRequiredService<ILogger<MatchDAO>>();
                return new MatchDAO(config, logger);
            });

            // ZoneStadeDAO - pas d'ambiguïté
            builder.Services.AddScoped<ZoneStadeDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                var logger = provider.GetRequiredService<ILogger<ZoneStadeDAO>>();
                return new ZoneStadeDAO(config, logger);
            });

            // MatchZonePriceDAO - pas d'ambiguïté
            builder.Services.AddScoped<MatchZonePriceDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                var logger = provider.GetRequiredService<ILogger<MatchZonePriceDAO>>();
                return new MatchZonePriceDAO(config, logger);
            });

            // BookingDAO - pas d'ambiguïté
            builder.Services.AddScoped<BookingDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                return new BookingDAO(config);
            });

            // UserDAO - ajouter si nécessaire
            builder.Services.AddScoped<UserDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                var logger = provider.GetService<ILogger<UserDAO>>();
                return new UserDAO(config, logger);
            });

            // ✅ NOUVEAU : SubscriptionDAO pour la gestion des abonnements
            builder.Services.AddScoped<SubscriptionDAO>(provider =>
            {
                var config = provider.GetRequiredService<IConfiguration>();
                var logger = provider.GetRequiredService<ILogger<SubscriptionDAO>>();
                return new SubscriptionDAO(config, logger);
            });

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
            }
            else
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseSession();
            app.UseAuthorization();
            app.MapRazorPages();
            app.MapGet("/", () => Results.Redirect("/Accueil"));

            app.Run();
        }
    }
}