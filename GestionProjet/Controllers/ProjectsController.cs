using GestionProjet.Dto;
using GestionProjet.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GestionProjet.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ProjectsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProjectsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // GET: LISTE DES PROJETS DE L'UTILISATEUR
        // ==========================================

        /// <summary>
        /// Récupère tous les projets accessibles par l'utilisateur connecté
        /// Admin: tous les projets | Autres: projets dont ils sont propriétaires
        /// Note: Pour l'admin, utilisez plutôt AdminController.GetAllProjects()
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> GetProjects()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                IQueryable<Project> query = _context.Projects
                    .Include(p => p.Owner)
                    .Include(p => p.Tasks);

                // Si Admin → tous les projets (mais il vaut mieux utiliser AdminController)
                // Sinon → seulement les projets de l'utilisateur
                if (role != "Admin")
                {
                    query = query.Where(p => p.OwnerId == userId);
                }

                var projects = await query
                    .Select(p => new ProjectDto
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Description = p.Description
                    })
                    .OrderByDescending(p => p.Id)
                    .ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des projets", details = ex.Message });
            }
        }

        // ==========================================
        // GET: PROJET PAR ID
        // ==========================================

        /// <summary>
        /// Récupère un projet spécifique par son ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<Project>> GetProject(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                var project = await _context.Projects
                    .Include(p => p.Owner)
                    .Include(p => p.Tasks)
                    .Include(p => p.Columns)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                // Vérification des permissions (sauf pour Admin)
                if (role != "Admin" && project.OwnerId != userId)
                    return Forbid();

                return Ok(project);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération du projet", details = ex.Message });
            }
        }

        // ==========================================
        // GET: PROJET AVEC STATISTIQUES
        // ==========================================

        /// <summary>
        /// Récupère un projet avec ses statistiques détaillées
        /// </summary>
        [HttpGet("{id}/with-stats")]
        public async Task<ActionResult<object>> GetProjectWithStats(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                var project = await _context.Projects
                    .Include(p => p.Owner)
                    .Include(p => p.Tasks)
                    .Include(p => p.Columns)
                    .Include(p => p.Meetings)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                // Vérification des permissions
                if (role != "Admin" && project.OwnerId != userId)
                    return Forbid();

                var totalTasks = project.Tasks.Count;
                var completedTasks = project.Tasks.Count(t => t.IsCompleted);
                var inProgressTasks = project.Tasks.Count(t => !t.IsCompleted && t.DueDate >= DateTime.Today);
                var overdueTasks = project.Tasks.Count(t => !t.IsCompleted && t.DueDate < DateTime.Today);
                var progress = totalTasks > 0 ? (int)((double)completedTasks / totalTasks * 100) : 0;

                return Ok(new
                {
                    Id = project.Id,
                    Title = project.Title,
                    Description = project.Description,
                    CreatedAt = project.CreatedAt,
                    OwnerId = project.OwnerId,
                    OwnerName = project.Owner.Username,
                    Statistics = new
                    {
                        TotalTasks = totalTasks,
                        CompletedTasks = completedTasks,
                        InProgressTasks = inProgressTasks,
                        OverdueTasks = overdueTasks,
                        Progress = progress,
                        TotalColumns = project.Columns.Count,
                        TotalMeetings = project.Meetings.Count
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques", details = ex.Message });
            }
        }

        // ==========================================
        // GET: PROJETS PAR UTILISATEUR
        // ==========================================

        /// <summary>
        /// Récupère tous les projets d'un utilisateur spécifique (Admin uniquement)
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpGet("by-user/{userId}")]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> GetProjectsByUser(int userId)
        {
            try
            {
                var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
                if (!userExists)
                    return NotFound(new { error = "Utilisateur introuvable" });

                var projects = await _context.Projects
                    .Where(p => p.OwnerId == userId)
                    .Select(p => new ProjectDto
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Description = p.Description
                    })
                    .OrderByDescending(p => p.Id)
                    .ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des projets", details = ex.Message });
            }
        }

        // ==========================================
        // POST: CRÉER UN PROJET
        // ==========================================

        /// <summary>
        /// Crée un nouveau projet
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<Project>> PostProject(CreateProjectDto dto)
        {
            try
            {
                // Validation
                if (string.IsNullOrWhiteSpace(dto.Title))
                    return BadRequest(new { error = "Le titre du projet est obligatoire" });

                if (dto.Title.Length > 200)
                    return BadRequest(new { error = "Le titre ne peut pas dépasser 200 caractères" });

                var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

                var project = new Project
                {
                    Title = dto.Title,
                    Description = dto.Description ?? string.Empty,
                    OwnerId = ownerId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Projects.Add(project);
                await _context.SaveChangesAsync();

                // Créer les colonnes par défaut (To Do, In Progress, Done)
                var defaultColumns = new[]
                {
                    new BoardColumn { Name = "À faire", ProjectId = project.Id },
                    new BoardColumn { Name = "En cours", ProjectId = project.Id },
                    new BoardColumn { Name = "Terminé", ProjectId = project.Id }
                };

                _context.Columns.AddRange(defaultColumns);
                await _context.SaveChangesAsync();

                // Recharger le projet avec ses relations
                var createdProject = await _context.Projects
                    .Include(p => p.Owner)
                    .Include(p => p.Columns)
                    .FirstOrDefaultAsync(p => p.Id == project.Id);

                return CreatedAtAction(nameof(GetProject), new { id = project.Id }, createdProject);
            }
            catch (DbUpdateException ex)
            {
                var inner = ex.InnerException?.Message ?? ex.Message;
                Console.WriteLine("Erreur EF Core : " + inner);
                return StatusCode(500, new { error = "Erreur lors de la création du projet", details = inner });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la création du projet", details = ex.Message });
            }
        }

        // ==========================================
        // PUT: METTRE À JOUR UN PROJET
        // ==========================================

        /// <summary>
        /// Met à jour un projet existant
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> PutProject(int id, CreateProjectDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                // Validation
                if (string.IsNullOrWhiteSpace(dto.Title))
                    return BadRequest(new { error = "Le titre du projet est obligatoire" });

                if (dto.Title.Length > 200)
                    return BadRequest(new { error = "Le titre ne peut pas dépasser 200 caractères" });

                var project = await _context.Projects.FindAsync(id);

                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                // Vérification des permissions
                if (role != "Admin" && project.OwnerId != userId)
                    return Unauthorized(new { error = "Vous n'avez pas la permission de modifier ce projet" });

                // Mise à jour
                project.Title = dto.Title;
                project.Description = dto.Description ?? string.Empty;

                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProjectExists(id))
                    return NotFound(new { error = "Projet introuvable" });
                else
                    throw;
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la mise à jour du projet", details = ex.Message });
            }
        }

        // ==========================================
        // DELETE: SUPPRIMER UN PROJET
        // ==========================================

        /// <summary>
        /// Supprime un projet et toutes ses données associées (colonnes, tâches, etc.)
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProject(int id)
        {
            // Utiliser une transaction pour garantir la cohérence
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                // Charger le projet sans relations
                var project = await _context.Projects
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                // Vérification des permissions
                if (role != "Admin" && project.OwnerId != userId)
                    return Unauthorized(new { error = "Vous n'avez pas la permission de supprimer ce projet" });

                // === SUPPRESSION MANUELLE DANS L'ORDRE CORRECT ===

                // 1. Récupérer les IDs des tâches du projet
                var taskIds = await _context.Tasks
                    .Where(t => t.Column.ProjectId == id)
                    .Select(t => t.Id)
                    .ToListAsync();

                // 2. Supprimer les NOTIFICATIONS liées aux TÂCHES ⚠️ CRITIQUE
                if (taskIds.Any())
                {
                    var taskNotifications = await _context.Notifications
                        .Where(n => n.TaskItemId != null && taskIds.Contains(n.TaskItemId.Value))
                        .ToListAsync();
                    _context.Notifications.RemoveRange(taskNotifications);
                }

                // 3. Supprimer les MeetingDecisions liées aux réunions du projet
                var meetingIds = await _context.Meetings
                    .Where(m => m.ProjectId == id)
                    .Select(m => m.Id)
                    .ToListAsync();

                if (meetingIds.Any())
                {
                    var decisions = await _context.MeetingDecisions
                        .Where(md => meetingIds.Contains(md.MeetingId))
                        .ToListAsync();
                    _context.MeetingDecisions.RemoveRange(decisions);

                    // 4. Supprimer les MeetingAttendees
                    var attendees = await _context.MeetingAttendees
                        .Where(ma => meetingIds.Contains(ma.MeetingId))
                        .ToListAsync();
                    _context.MeetingAttendees.RemoveRange(attendees);

                    // 5. Supprimer les Meetings
                    var meetings = await _context.Meetings
                        .Where(m => m.ProjectId == id)
                        .ToListAsync();
                    _context.Meetings.RemoveRange(meetings);
                }

                // 6. Supprimer les commentaires des tâches
                if (taskIds.Any())
                {
                    var comments = await _context.Comments
                        .Where(c => taskIds.Contains(c.TaskItemId))
                        .ToListAsync();
                    _context.Comments.RemoveRange(comments);

                    // 7. Supprimer les attachments des tâches (si vous avez cette entité)
                    var attachments = await _context.Attachments
                        .Where(a => taskIds.Contains(a.TaskItemId))
                        .ToListAsync();
                    _context.Attachments.RemoveRange(attachments);

                    // 8. Supprimer les tâches
                    var tasks = await _context.Tasks
                        .Where(t => t.Column.ProjectId == id)
                        .ToListAsync();
                    _context.Tasks.RemoveRange(tasks);
                }

                // 9. Supprimer les colonnes
                var columns = await _context.Columns
                    .Where(c => c.ProjectId == id)
                    .ToListAsync();
                _context.Columns.RemoveRange(columns);

                // 10. Supprimer les notifications liées au PROJET
                var projectNotifications = await _context.Notifications
                    .Where(n => n.ProjectId == id)
                    .ToListAsync();
                _context.Notifications.RemoveRange(projectNotifications);

                // 11. ENFIN, supprimer le projet
                _context.Projects.Remove(project);

                // Sauvegarder tous les changements
                await _context.SaveChangesAsync();

                // Committer la transaction
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Projet supprimé avec succès",
                    deletedProject = new
                    {
                        Id = id,
                        Title = project.Title
                    },
                    deletedItems = new
                    {
                        Meetings = meetingIds.Count,
                        Tasks = taskIds.Count,
                        Columns = columns.Count,
                        Notifications = projectNotifications.Count,
                        Total = meetingIds.Count + taskIds.Count + columns.Count + projectNotifications.Count
                    }
                });
            }
            catch (Exception ex)
            {
                // Rollback en cas d'erreur
                await transaction.RollbackAsync();

                return StatusCode(500, new
                {
                    error = "Erreur lors de la suppression du projet",
                    details = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        // ==========================================
        // GET: PROJETS RÉCENTS
        // ==========================================

        /// <summary>
        /// Récupère les projets récents de l'utilisateur
        /// </summary>
        [HttpGet("recent")]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> GetRecentProjects([FromQuery] int limit = 5)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                IQueryable<Project> query = _context.Projects;

                if (role != "Admin")
                {
                    query = query.Where(p => p.OwnerId == userId);
                }

                var projects = await query
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(limit)
                    .Select(p => new ProjectDto
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Description = p.Description
                    })
                    .ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des projets récents", details = ex.Message });
            }
        }

        // ==========================================
        // GET: RECHERCHE DE PROJETS
        // ==========================================

        /// <summary>
        /// Recherche des projets par titre ou description
        /// </summary>
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> SearchProjects([FromQuery] string query)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(query))
                    return BadRequest(new { error = "Le terme de recherche est requis" });

                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                IQueryable<Project> projectsQuery = _context.Projects;

                if (role != "Admin")
                {
                    projectsQuery = projectsQuery.Where(p => p.OwnerId == userId);
                }

                var searchTerm = query.ToLower();
                var projects = await projectsQuery
                    .Where(p => p.Title.ToLower().Contains(searchTerm) ||
                               (p.Description != null && p.Description.ToLower().Contains(searchTerm)))
                    .Select(p => new ProjectDto
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Description = p.Description
                    })
                    .ToListAsync();

                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la recherche", details = ex.Message });
            }
        }

        // ==========================================
        // GET: STATISTIQUES DES PROJETS
        // ==========================================

        /// <summary>
        /// Récupère les statistiques globales des projets de l'utilisateur
        /// </summary>
        [HttpGet("statistics")]
        public async Task<ActionResult<object>> GetStatistics()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                IQueryable<Project> query = _context.Projects.Include(p => p.Tasks);

                if (role != "Admin")
                {
                    query = query.Where(p => p.OwnerId == userId);
                }

                var projects = await query.ToListAsync();

                var totalProjects = projects.Count;
                var totalTasks = projects.Sum(p => p.Tasks.Count);
                var completedTasks = projects.Sum(p => p.Tasks.Count(t => t.IsCompleted));
                var activeProjects = projects.Count(p => p.Tasks.Any(t => !t.IsCompleted));

                return Ok(new
                {
                    TotalProjects = totalProjects,
                    ActiveProjects = activeProjects,
                    CompletedProjects = totalProjects - activeProjects,
                    TotalTasks = totalTasks,
                    CompletedTasks = completedTasks,
                    CompletionRate = totalTasks > 0 ? Math.Round((double)completedTasks / totalTasks * 100, 1) : 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques", details = ex.Message });
            }
        }

        // ==========================================
        // GET: TEST ENDPOINT
        // ==========================================

        /// <summary>
        /// Endpoint de test (sans authentification)
        /// </summary>
        [AllowAnonymous]
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new
            {
                status = "API OK",
                timestamp = DateTime.UtcNow,
                version = "1.0.0"
            });
        }

        // ==========================================
        // MÉTHODES UTILITAIRES PRIVÉES
        // ==========================================

        private bool ProjectExists(int id)
        {
            return _context.Projects.Any(e => e.Id == id);
        }
    }
}