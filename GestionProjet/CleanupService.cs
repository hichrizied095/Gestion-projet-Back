// FILE: CleanupService.cs (nouveau fichier)
using GestionProjet.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GestionProjet.Services
{
    public class CleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<CleanupService> _logger;

        public CleanupService(IServiceProvider serviceProvider, ILogger<CleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service de nettoyage des réunions démarré.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromHours(24), stoppingToken); // Exécuté chaque jour

                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                        // Date d'il y a 30 jours (vous pouvez ajuster)
                        var cutoffDate = DateTime.Today.AddDays(-30);

                        var oldMeetings = await context.Meetings
                            .Where(m => m.MeetingDate < cutoffDate)
                            .ToListAsync(stoppingToken);

                        if (oldMeetings.Any())
                        {
                            context.Meetings.RemoveRange(oldMeetings);
                            await context.SaveChangesAsync(stoppingToken);

                            _logger.LogInformation($"Supprimé {oldMeetings.Count} réunion(s) passée(s).");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors du nettoyage des réunions.");
                }
            }
        }
    }
}