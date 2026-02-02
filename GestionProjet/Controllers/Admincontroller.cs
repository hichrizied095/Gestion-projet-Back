using GestionProjet.Dto;
using GestionProjet.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GestionProjet.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // STATISTIQUES GLOBALES DU DASHBOARD
        // ==========================================

        /// <summary>
        /// Récupère toutes les statistiques pour le dashboard admin
        /// </summary>
        [HttpGet("dashboard/stats")]
        public async Task<ActionResult<object>> GetDashboardStats()
        {
            try
            {
                var now = DateTime.UtcNow;
                var today = DateTime.Today;

                // Statistiques utilisateurs
                var totalUsers = await _context.Users.CountAsync();
                var approvedUsers = await _context.Users.CountAsync(u => u.IsApproved);
                var pendingUsers = await _context.Users.CountAsync(u => !u.IsApproved);

                // Répartition des rôles
                var roleStats = await _context.Users
                    .Where(u => u.IsApproved)
                    .GroupBy(u => u.Role)
                    .Select(g => new { Role = g.Key, Count = g.Count() })
                    .ToListAsync();

                // Statistiques projets
                var totalProjects = await _context.Projects.CountAsync();
                var activeProjects = await _context.Projects
                    .Include(p => p.Tasks)
                    .Where(p => p.Tasks.Any(t => !t.IsCompleted))
                    .CountAsync();

                // Statistiques tâches
                var totalTasks = await _context.Tasks.CountAsync();
                var completedTasks = await _context.Tasks.CountAsync(t => t.IsCompleted);
                var inProgressTasks = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.DueDate >= today);
                var overdueTasks = await _context.Tasks.CountAsync(t => !t.IsCompleted && t.DueDate < today);
                var todayTasks = await _context.Tasks.CountAsync(t => t.DueDate.Date == today);

                // Statistiques réunions
                var upcomingMeetings = await _context.Meetings.CountAsync(m => m.MeetingDate >= today);
                var todayMeetings = await _context.Meetings.CountAsync(m => m.MeetingDate.Date == today);

                // Progression globale
                var overallProgress = totalTasks > 0 ? (int)((double)completedTasks / totalTasks * 100) : 0;

                return Ok(new
                {
                    // Utilisateurs
                    totalUsers,
                    approvedUsers,
                    pendingUsers,
                    roleStats = roleStats.ToDictionary(r => r.Role, r => r.Count),

                    // Projets
                    totalProjects,
                    activeProjects,

                    // Tâches
                    totalTasks,
                    completedTasks,
                    inProgressTasks,
                    overdueTasks,
                    todayTasks,

                    // Réunions
                    upcomingMeetings = upcomingMeetings,
                    todayMeetings,

                    // Progression
                    overallProgress,
                    completionRate = totalTasks > 0 ? Math.Round((double)completedTasks / totalTasks * 100, 1) : 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques", details = ex.Message });
            }
        }

        // ==========================================
        // TOUS LES PROJETS (ADMIN)
        // ==========================================

        /// <summary>
        /// Récupère TOUS les projets de l'application (pas de filtrage par userId)
        /// </summary>
        [HttpGet("projects/all")]
        public async Task<ActionResult<IEnumerable<object>>> GetAllProjects()
        {
            try
            {
                var projects = await _context.Projects
                    .Include(p => p.Owner)
                    .Include(p => p.Tasks)
                    .Select(p => new
                    {
                        p.Id,
                        p.Title,
                        p.Description,
                        p.CreatedAt,
                        p.OwnerId,
                        OwnerName = p.Owner.Username,
                        TotalTasks = p.Tasks.Count,
                        CompletedTasks = p.Tasks.Count(t => t.IsCompleted),
                        Progress = p.Tasks.Any() ? (int)((double)p.Tasks.Count(t => t.IsCompleted) / p.Tasks.Count * 100) : 0
                    })
                    .OrderByDescending(p => p.CreatedAt)
                    .ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des projets", details = ex.Message });
            }
        }

        // ==========================================
        // TOUTES LES TÂCHES (ADMIN)
        // ==========================================

        /// <summary>
        /// Récupère TOUTES les tâches de l'application
        /// </summary>
        [HttpGet("tasks/all")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetAllTasks()
        {
            try
            {
                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Include(t => t.Column)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        ColumnId = t.ColumnId,
                        IsCompleted = t.IsCompleted,
                        StartDate = t.StartDate,
                        DueDate = t.DueDate,
                        ProjectId = t.ProjectId ?? 0,
                        ProjectTitle = t.Project != null ? t.Project.Title : "Sans projet",
                        AssignedUsername = t.AssignedUser != null ? t.AssignedUser.Username : null,
                        DelayReason = t.DelayReason
                    })
                    .OrderByDescending(t => t.DueDate)
                    .ToListAsync();

                return Ok(tasks);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches", details = ex.Message });
            }
        }

        /// <summary>
        /// Récupère les tâches en retard (toutes)
        /// </summary>
        [HttpGet("tasks/overdue")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetOverdueTasks()
        {
            try
            {
                var today = DateTime.Today;
                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Where(t => !t.IsCompleted && t.DueDate < today)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        ColumnId = t.ColumnId,
                        IsCompleted = t.IsCompleted,
                        StartDate = t.StartDate,
                        DueDate = t.DueDate,
                        ProjectId = t.ProjectId ?? 0,
                        ProjectTitle = t.Project != null ? t.Project.Title : "Sans projet",
                        AssignedUsername = t.AssignedUser != null ? t.AssignedUser.Username : null,
                        DelayReason = t.DelayReason
                    })
                    .OrderBy(t => t.DueDate)
                    .ToListAsync();

                return Ok(tasks);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches en retard", details = ex.Message });
            }
        }

        /// <summary>
        /// Récupère les dernières tâches créées (pour activités récentes)
        /// </summary>
        [HttpGet("tasks/recent")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetRecentTasks([FromQuery] int limit = 10)
        {
            try
            {
                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(limit)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        ColumnId = t.ColumnId,
                        IsCompleted = t.IsCompleted,
                        StartDate = t.StartDate,
                        DueDate = t.DueDate,
                        ProjectId = t.ProjectId ?? 0,
                        ProjectTitle = t.Project != null ? t.Project.Title : "Sans projet",
                        AssignedUsername = t.AssignedUser != null ? t.AssignedUser.Username : null,
                        DelayReason = t.DelayReason
                    })
                    .ToListAsync();

                return Ok(tasks);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches récentes", details = ex.Message });
            }
        }

        // ==========================================
        // TOUTES LES RÉUNIONS (ADMIN)
        // ==========================================

        /// <summary>
        /// Récupère TOUTES les réunions (supprime le filtrage userId)
        /// </summary>
        [HttpGet("meetings/all")]
        public async Task<ActionResult<IEnumerable<MeetingDto>>> GetAllMeetings()
        {
            try
            {
                var today = DateTime.Today;

                var meetings = await _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees).ThenInclude(a => a.User)
                    .Include(m => m.Decisions).ThenInclude(d => d.TaskItem).ThenInclude(t => t.AssignedUser)
                    .Where(m => m.MeetingDate >= today)
                    .OrderBy(m => m.MeetingDate)
                    .Select(m => new MeetingDto
                    {
                        Id = m.Id,
                        MeetingDate = m.MeetingDate,
                        StartTime = m.StartTime,
                        EndTime = m.EndTime,
                        DurationMinutes = m.DurationMinutes,
                        ProjectId = m.ProjectId,
                        ProjectTitle = m.Project.Title,
                        ProjectOwnerId = m.Project.OwnerId,
                        Attendees = m.Attendees.Select(a => a.User.Username).ToList(),
                        AttendeesIds = m.Attendees.Select(a => a.UserId).ToList(),
                        Decisions = m.Decisions.Select(d => d.TaskItem.Title).ToList(),
                        TaskAssignedUserIds = m.Decisions
                            .Select(d => d.TaskItem.AssignedUserId ?? 0)
                            .Where(id => id > 0)
                            .ToList()
                    })
                    .ToListAsync();

                return Ok(meetings);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des réunions", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES PAR PROJET
        // ==========================================

        /// <summary>
        /// Récupère les statistiques détaillées par projet (top 5 ou tous)
        /// </summary>
        [HttpGet("projects/stats")]
        public async Task<ActionResult<IEnumerable<object>>> GetProjectStats([FromQuery] int? limit = null)
        {
            try
            {
                var query = _context.Projects
                    .Include(p => p.Owner)
                    .Include(p => p.Tasks)
                    .Select(p => new
                    {
                        ProjectId = p.Id,
                        ProjectName = p.Title,
                        OwnerName = p.Owner.Username,
                        TotalTasks = p.Tasks.Count,
                        CompletedTasks = p.Tasks.Count(t => t.IsCompleted),
                        InProgressTasks = p.Tasks.Count(t => !t.IsCompleted && t.DueDate >= DateTime.Today),
                        OverdueTasks = p.Tasks.Count(t => !t.IsCompleted && t.DueDate < DateTime.Today),
                        Progress = p.Tasks.Any() ? (int)((double)p.Tasks.Count(t => t.IsCompleted) / p.Tasks.Count * 100) : 0,
                        CreatedAt = p.CreatedAt
                    })
                    .OrderByDescending(p => p.TotalTasks);

                var projects = limit.HasValue
                    ? await query.Take(limit.Value).ToListAsync()
                    : await query.ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques projets", details = ex.Message });
            }
        }

        // ==========================================
        // ACTIVITÉS RÉCENTES
        // ==========================================

        /// <summary>
        /// Récupère les activités récentes de tous les utilisateurs
        /// </summary>
        [HttpGet("activities/recent")]
        public async Task<ActionResult<IEnumerable<object>>> GetRecentActivities([FromQuery] int limit = 20)
        {
            try
            {
                var activities = new List<object>();

                // Derniers projets créés
                var recentProjects = await _context.Projects
                    .Include(p => p.Owner)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(5)
                    .Select(p => new
                    {
                        Type = "project_created",
                        Title = "Nouveau projet créé",
                        Description = $"{p.Owner.Username} a créé le projet \"{p.Title}\"",
                        Date = p.CreatedAt,
                        Status = "success",
                        Icon = "folder-plus",
                        UserId = p.OwnerId,
                        UserName = p.Owner.Username
                    })
                    .ToListAsync();

                activities.AddRange(recentProjects);

                // Dernières tâches créées
                var recentTasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(5)
                    .Select(t => new
                    {
                        Type = "task_created",
                        Title = "Nouvelle tâche créée",
                        Description = $"Tâche \"{t.Title}\" créée dans {(t.Project != null ? t.Project.Title : "un projet")}",
                        Date = t.CreatedAt,
                        Status = t.IsCompleted ? "completed" : "pending",
                        Icon = "card-checklist",
                        UserId = t.AssignedUserId,
                        UserName = t.AssignedUser != null ? t.AssignedUser.Username : "Non assigné"
                    })
                    .ToListAsync();

                activities.AddRange(recentTasks);

                // Dernières réunions créées
                var recentMeetings = await _context.Meetings
                    .Include(m => m.Project)
                    .OrderByDescending(m => m.MeetingDate)
                    .Take(5)
                    .Select(m => new
                    {
                        Type = "meeting_scheduled",
                        Title = "Réunion planifiée",
                        Description = $"Réunion pour le projet \"{m.Project.Title}\" prévue le {m.MeetingDate:dd/MM/yyyy}",
                        Date = m.MeetingDate,
                        Status = m.MeetingDate >= DateTime.Today ? "upcoming" : "past",
                        Icon = "calendar-event",
                        UserId = m.Project.OwnerId,
                        UserName = m.Project.Owner.Username
                    })
                    .ToListAsync();

                activities.AddRange(recentMeetings);

                // Derniers commentaires
                var recentComments = await _context.Comments
                    .Include(c => c.User)
                    .Include(c => c.TaskItem)
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(5)
                    .Select(c => new
                    {
                        Type = "comment_added",
                        Title = "Commentaire ajouté",
                        Description = $"{c.User.Username} a commenté sur \"{c.TaskItem.Title}\"",
                        Date = c.CreatedAt,
                        Status = "info",
                        Icon = "chat-left-text",
                        UserId = c.UserId,
                        UserName = c.User.Username
                    })
                    .ToListAsync();

                activities.AddRange(recentComments);

                // Trier toutes les activités par date et limiter
                var sortedActivities = activities
                    .OrderByDescending(a => (DateTime)a.GetType().GetProperty("Date")!.GetValue(a)!)
                    .Take(limit)
                    .ToList();

                return Ok(sortedActivities);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des activités", details = ex.Message });
            }
        }

        // ==========================================
        // STATISTIQUES MENSUELLES
        // ==========================================

        /// <summary>
        /// Récupère les statistiques mensuelles des tâches (créées vs terminées)
        /// </summary>
        [HttpGet("tasks/monthly-stats")]
        public async Task<ActionResult<object>> GetMonthlyTaskStats([FromQuery] int months = 6)
        {
            try
            {
                var startDate = DateTime.Today.AddMonths(-months);

                var tasks = await _context.Tasks
                    .Where(t => t.CreatedAt >= startDate)
                    .Select(t => new { t.CreatedAt, t.IsCompleted, t.DueDate })
                    .ToListAsync();

                var monthlyStats = Enumerable.Range(0, months + 1)
                    .Select(i =>
                    {
                        var month = DateTime.Today.AddMonths(-months + i);
                        var monthStart = new DateTime(month.Year, month.Month, 1);
                        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                        return new
                        {
                            Month = monthStart.ToString("MMM yyyy"),
                            Created = tasks.Count(t => t.CreatedAt.Date >= monthStart && t.CreatedAt.Date <= monthEnd),
                            Completed = tasks.Count(t => t.IsCompleted && t.DueDate.Date >= monthStart && t.DueDate.Date <= monthEnd)
                        };
                    })
                    .ToList();

                return Ok(monthlyStats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques mensuelles", details = ex.Message });
            }
        }

        // ==========================================
        // UTILISATEURS EN ATTENTE
        // ==========================================

        /// <summary>
        /// Récupère les utilisateurs en attente d'approbation
        /// </summary>
        [HttpGet("users/pending")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetPendingUsers()
        {
            try
            {
                var pendingUsers = await _context.Users
                    .Where(u => !u.IsApproved)
                    .Select(u => new UserDto
                    {
                        Id = u.Id,
                        Username = u.Username,
                        Role = u.Role,
                        IsApproved = u.IsApproved
                    })
                    .ToListAsync();

                return Ok(pendingUsers);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des utilisateurs en attente", details = ex.Message });
            }
        }
    }
}