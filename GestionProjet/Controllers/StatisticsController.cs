using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionProjet.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace GestionProjet.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    [ApiController]
    public class StatisticsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StatisticsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // VUE D'ENSEMBLE GLOBALE
        // ==========================================

        [HttpGet("overview")]
        public async Task<ActionResult<object>> GetOverview()
        {
            try
            {
                var totalProjects = await _context.Projects.CountAsync();
                var totalTasks = await _context.Tasks.CountAsync();
                var totalUsers = await _context.Users.CountAsync();
                var totalMeetings = await _context.Meetings.CountAsync();

                var completedTasks = await _context.Tasks.CountAsync(t => t.IsCompleted);
                var ongoingTasks = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.DueDate >= DateTime.UtcNow);
                var delayedTasks = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.DueDate < DateTime.UtcNow);
                var plannedTasks = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.StartDate > DateTime.UtcNow);

                var completionRate = totalTasks > 0 ? (completedTasks * 100.0 / totalTasks) : 0;
                var pendingUsers = await _context.Users.CountAsync(u => !u.IsApproved);
                var tasksWithDelayReason = await _context.Tasks.CountAsync(t => !string.IsNullOrEmpty(t.DelayReason));

                return Ok(new
                {
                    totalProjects,
                    totalTasks,
                    totalUsers,
                    totalMeetings,
                    completedTasks,
                    ongoingTasks,
                    delayedTasks,
                    plannedTasks,
                    completionRate = Math.Round(completionRate, 2),
                    pendingUsers,
                    tasksWithDelayReason
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques globales", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES PAR PROJET
        // ==========================================

        [HttpGet("projects")]
        public async Task<ActionResult<object>> GetProjectStats()
        {
            try
            {
                var projects = await _context.Projects
                    .Select(p => new
                    {
                        projectId = p.Id,
                        projectTitle = p.Title,
                        ownerName = p.Owner.Username,
                        taskCount = p.Tasks.Count,
                        completedTasks = p.Tasks.Count(t => t.IsCompleted),
                        delayedTasks = p.Tasks.Count(t => !t.IsCompleted && t.DueDate < DateTime.UtcNow),
                        completionRate = p.Tasks.Count > 0
                            ? Math.Round((p.Tasks.Count(t => t.IsCompleted) * 100.0 / p.Tasks.Count), 2)
                            : 0,
                        averageWeight = p.Tasks.Count > 0
                            ? Math.Round(p.Tasks.Average(t => t.Percentage), 2)
                            : 0,
                        createdAt = p.CreatedAt
                    })
                    .OrderByDescending(p => p.taskCount)
                    .ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques par projet", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES PAR UTILISATEUR
        // ==========================================

        [HttpGet("users")]
        public async Task<ActionResult<object>> GetUserStats()
        {
            try
            {
                var users = await _context.Users
                    .Where(u => u.IsApproved)
                    .Select(u => new
                    {
                        userId = u.Id,
                        username = u.Username,
                        role = u.Role,
                        assignedTasks = u.AssignedTasks.Count,
                        completedTasks = u.AssignedTasks.Count(t => t.IsCompleted),
                        delayedTasks = u.AssignedTasks.Count(t => !t.IsCompleted && t.DueDate < DateTime.UtcNow),
                        completionRate = u.AssignedTasks.Count > 0
                            ? Math.Round((u.AssignedTasks.Count(t => t.IsCompleted) * 100.0 / u.AssignedTasks.Count), 2)
                            : 0,
                        projectsOwned = u.Projects.Count
                    })
                    .OrderByDescending(u => u.assignedTasks)
                    .ToListAsync();

                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques par utilisateur", details = ex.Message });
            }
        }

        // ==========================================
        // RÉPARTITION DES TÂCHES PAR STATUT
        // ==========================================

        [HttpGet("tasks-by-status")]
        public async Task<ActionResult<object>> GetTasksByStatus()
        {
            try
            {
                var now = DateTime.UtcNow;

                var completed = await _context.Tasks.CountAsync(t => t.IsCompleted);
                var ongoing = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.StartDate <= now && t.DueDate >= now);
                var delayed = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.DueDate < now);
                var planned = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.StartDate > now);

                return Ok(new[]
                {
                    new { status = "Terminée", count = completed, color = "#28a745" },
                    new { status = "En cours", count = ongoing, color = "#ffc107" },
                    new { status = "En retard", count = delayed, color = "#dc3545" },
                    new { status = "Planifiée", count = planned, color = "#17a2b8" }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches par statut", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES TEMPORELLES
        // ==========================================

        [HttpGet("monthly")]
        public async Task<ActionResult<object>> GetMonthlyStats()
        {
            try
            {
                var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);

                var monthlyData = await _context.Tasks
                    .Where(t => t.CreatedAt >= sixMonthsAgo)
                    .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month })
                    .Select(g => new
                    {
                        year = g.Key.Year,
                        month = g.Key.Month,
                        monthLabel = $"{GetMonthName(g.Key.Month)} {g.Key.Year}",
                        created = g.Count(),
                        completed = g.Count(t => t.IsCompleted)
                    })
                    .OrderBy(m => m.year)
                    .ThenBy(m => m.month)
                    .ToListAsync();

                return Ok(monthlyData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques mensuelles", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES PAR COLONNE KANBAN
        // ==========================================

        [HttpGet("columns")]
        public async Task<ActionResult<object>> GetColumnStats()
        {
            try
            {
                var columnStats = await _context.Columns
                    .Select(c => new
                    {
                        columnId = c.Id,
                        columnName = c.Name,
                        projectTitle = c.Project.Title,
                        taskCount = c.Tasks.Count,
                        completedTasks = c.Tasks.Count(t => t.IsCompleted),
                        totalWeight = c.Tasks.Sum(t => t.Percentage)
                    })
                    .Where(c => c.taskCount > 0)
                    .OrderByDescending(c => c.taskCount)
                    .ToListAsync();

                return Ok(columnStats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques par colonne", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES AVANCÉES (SIMPLIFIÉE)
        // ==========================================

        [HttpGet("advanced")]
        public async Task<ActionResult<object>> GetAdvancedStats()
        {
            try
            {
                var totalTasks = await _context.Tasks.CountAsync();

                // Taux de respect des délais
                var tasksOnTime = await _context.Tasks
                    .CountAsync(t => t.IsCompleted && t.DueDate >= DateTime.UtcNow);
                var onTimeRate = totalTasks > 0
                    ? Math.Round((tasksOnTime * 100.0 / totalTasks), 2)
                    : 0;

                // Pourcentage de tâches avec description
                var tasksWithDescription = await _context.Tasks
                    .CountAsync(t => !string.IsNullOrEmpty(t.Description));
                var descriptionRate = totalTasks > 0
                    ? Math.Round((tasksWithDescription * 100.0 / totalTasks), 2)
                    : 0;

                // Moyenne du poids des tâches
                var averageWeight = await _context.Tasks.AverageAsync(t => (double?)t.Percentage) ?? 0;

                // ✅ SUPPRIMÉ: longestProjects (nécessitait StartDate/EndDate)
                // À la place, on retourne les projets avec le plus de tâches
                var topProjects = await _context.Projects
                    .Select(p => new
                    {
                        title = p.Title,
                        taskCount = p.Tasks.Count,
                        completionRate = p.Tasks.Count > 0
                            ? Math.Round((p.Tasks.Count(t => t.IsCompleted) * 100.0 / p.Tasks.Count), 2)
                            : 0
                    })
                    .OrderByDescending(p => p.taskCount)
                    .Take(5)
                    .ToListAsync();

                return Ok(new
                {
                    onTimeRate,
                    descriptionRate,
                    averageWeight = Math.Round(averageWeight, 2),
                    topProjects // ✅ Remplacé longestProjects par topProjects
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques avancées", details = ex.Message });
            }
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        private static string GetMonthName(int month)
        {
            return month switch
            {
                1 => "Janvier",
                2 => "Février",
                3 => "Mars",
                4 => "Avril",
                5 => "Mai",
                6 => "Juin",
                7 => "Juillet",
                8 => "Août",
                9 => "Septembre",
                10 => "Octobre",
                11 => "Novembre",
                12 => "Décembre",
                _ => "Inconnu"
            };
        }
    }
}