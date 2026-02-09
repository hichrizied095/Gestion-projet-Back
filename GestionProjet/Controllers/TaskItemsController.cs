using GestionProjet.Dto;
using GestionProjet.Entities;
using GestionProjet.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;

namespace GestionProjet.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TaskItemsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IHubContext<NotificationHub> _hubContext;

        public TaskItemsController(ApplicationDbContext context, IWebHostEnvironment environment, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _environment = environment;
            _hubContext = hubContext;
        }

        // ==========================================
        // GET: TOUTES LES TÂCHES DE L'UTILISATEUR
        // ==========================================

        /// <summary>
        /// Récupère toutes les tâches accessibles par l'utilisateur connecté
        /// Admin: toutes les tâches | Autres: tâches assignées ou projets possédés
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasks()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                IQueryable<TaskItem> query = _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Include(t => t.Column);

                // Si Admin → toutes les tâches (mais il vaut mieux utiliser AdminController)
                // Sinon → seulement les tâches pertinentes
                if (role != "Admin")
                {
                    query = query.Where(t =>
                        t.AssignedUserId == userId ||
                        (t.Project != null && t.Project.OwnerId == userId)
                    );
                }

                var tasks = await query
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        Percentage = t.Percentage,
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

        // ==========================================
        // GET: TÂCHE PAR ID AVEC DÉTAILS COMPLETS
        // ==========================================

        /// <summary>
        /// Récupère une tâche spécifique avec tous ses détails (commentaires, pièces jointes, etc.)
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<TaskItem>> GetTaskItem(int id)
        {
            try
            {
                var task = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Include(t => t.Column)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (task == null)
                    return NotFound(new { error = "Tâche introuvable" });

                return Ok(task);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération de la tâche", details = ex.Message });
            }
        }

        /// <summary>
        /// Récupère les détails complets d'une tâche (commentaires, pièces jointes)
        /// </summary>
        [AllowAnonymous] 
        [HttpGet("{id}/details")]
        public async Task<ActionResult<TaskItemDetailsDto>> GetTaskDetails(int id)
        {
            var task = await _context.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.Column)
                .Include(t => t.Comments)
                    .ThenInclude(c => c.User)
                .Include(t => t.Attachments) // ✅ TRÈS IMPORTANT - C'était ça qui manquait !
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
                return NotFound(new { error = "Tâche introuvable" });

            var dto = new TaskItemDetailsDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                ColumnId = task.ColumnId,
                IsCompleted = task.IsCompleted,
                StartDate = task.StartDate,
                DueDate = task.DueDate,
                FilePath = task.FilePath,
                AssignedUserId = task.AssignedUserId,
                AssignedUsername = task.AssignedUser?.Username,
                DelayReason = task.DelayReason,

                // ✅ Mapper les commentaires
                Comments = task.Comments.Select(c => new CommentDto
                {
                    Id = c.Id,
                    Text = c.Text,
                    Username = c.User?.Username ?? "Utilisateur inconnu",
                    CreatedAt = c.CreatedAt,
                    TaskItemId = c.TaskItemId
                }).ToList(),

                // ✅ Mapper les attachments - C'ÉTAIT ÇA QUI MANQUAIT !
                Attachments = task.Attachments.Select(a => new TaskAttachmentDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Url = a.Url,
                    Size = null // Vous pouvez ajouter la taille du fichier si vous l'avez dans votre entité
                }).ToList()
            };

            return Ok(dto);
        }

        // ==========================================
        // GET: TÉLÉCHARGER UN FICHIER
        // ==========================================
        [AllowAnonymous]
        [HttpGet("download/{taskId}")]
        public async Task<IActionResult> DownloadFile(int taskId)
        {
            try
            {
                var task = await _context.Tasks
                    .Include(t => t.Attachments)
                    .FirstOrDefaultAsync(t => t.Id == taskId);

                if (task == null)
                    return NotFound(new { error = "Tâche introuvable" });

                var attachment = task.Attachments.FirstOrDefault();

                if (attachment == null)
                    return NotFound(new { error = "Aucun fichier attaché" });

                var filePath = Path.Combine(_environment.WebRootPath, attachment.FilePath.TrimStart('/'));

                if (!System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Fichier non trouvé" });

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var contentType = GetContentType(attachment.Name);

                return File(fileBytes, contentType, attachment.Name);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur téléchargement", details = ex.Message });
            }
        }

        // Méthode helper
        private string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".txt" => "text/plain",
                _ => "application/octet-stream"
            };
        }

        // ==========================================
        // GET: TÂCHES PAR COLONNE
        // ==========================================

        /// <summary>
        /// Récupère toutes les tâches d'une colonne spécifique (pour board Kanban)
        /// </summary>
        [HttpGet("by-column/{columnId}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksByColumn(int columnId)
        {
            try
            {
                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Where(t => t.ColumnId == columnId)
                    .OrderBy(t => t.CreatedAt)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        Percentage = t.Percentage,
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
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches par colonne", details = ex.Message });
            }
        }

        // ==========================================
        // GET: TÂCHES PAR PROJET
        // ==========================================

        /// <summary>
        /// Récupère toutes les tâches d'un projet spécifique
        /// </summary>
        [HttpGet("by-project/{projectId}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksByProject(int projectId)
        {
            try
            {
                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Where(t => t.ProjectId == projectId)
                    .OrderBy(t => t.DueDate)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        Percentage = t.Percentage,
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
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches par projet", details = ex.Message });
            }
        }

        // ==========================================
        // GET: TÂCHES PAR UTILISATEUR
        // ==========================================

        /// <summary>
        /// Récupère toutes les tâches assignées à un utilisateur spécifique
        /// </summary>
        [HttpGet("by-user/{username}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksByUser(string username)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                if (user == null)
                    return NotFound(new { error = "Utilisateur introuvable" });

                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Where(t => t.AssignedUserId == user.Id)
                    .OrderBy(t => t.DueDate)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        Percentage = t.Percentage,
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
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches par utilisateur", details = ex.Message });
            }
        }

        // ==========================================
        // GET: TÂCHES GROUPÉES PAR UTILISATEUR (PROJET)
        // ==========================================

        /// <summary>
        /// Récupère les tâches d'un projet groupées par utilisateur assigné
        /// </summary>
        [HttpGet("project/{projectId}/grouped-by-user")]
        public async Task<ActionResult<IEnumerable<object>>> GetTasksGroupedByUser(int projectId)
        {
            try
            {
                var project = await _context.Projects
                    .Include(p => p.Tasks)
                        .ThenInclude(t => t.AssignedUser)
                    .FirstOrDefaultAsync(p => p.Id == projectId);

                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                var groupedTasks = project.Tasks
                    .Where(t => t.AssignedUserId.HasValue)
                    .GroupBy(t => t.AssignedUser)
                    .Select(g => new
                    {
                        User = new
                        {
                            g.Key.Id,
                            g.Key.Username,
                            g.Key.Role
                        },
                        Tasks = g.Select(t => new TaskItemDto
                        {
                            Id = t.Id,
                            Title = t.Title,
                            Description = t.Description,
                            Percentage = t.Percentage,
                            ColumnId = t.ColumnId,
                            IsCompleted = t.IsCompleted,
                            StartDate = t.StartDate,
                            DueDate = t.DueDate,
                            ProjectId = t.ProjectId ?? 0,
                            ProjectTitle = project.Title,
                            AssignedUsername = g.Key.Username,
                            DelayReason = t.DelayReason
                        }).ToList()
                    })
                    .ToList();

                return Ok(groupedTasks);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors du regroupement des tâches", details = ex.Message });
            }
        }

        // ==========================================
        // GET: TÂCHES AVEC UTILISATEURS ASSIGNÉS
        // ==========================================

        /// <summary>
        /// Récupère toutes les tâches qui ont un utilisateur assigné
        /// </summary>
        [HttpGet("with-assigned-users")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksWithAssignedUsers()
        {
            try
            {
                var tasks = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Where(t => t.AssignedUserId.HasValue)
                    .OrderBy(t => t.DueDate)
                    .Select(t => new TaskItemDto
                    {
                        Id = t.Id,
                        Title = t.Title,
                        Description = t.Description,
                        Percentage = t.Percentage,
                        ColumnId = t.ColumnId,
                        IsCompleted = t.IsCompleted,
                        StartDate = t.StartDate,
                        DueDate = t.DueDate,
                        ProjectId = t.ProjectId ?? 0,
                        ProjectTitle = t.Project != null ? t.Project.Title : "Sans projet",
                        AssignedUsername = t.AssignedUser.Username,
                        DelayReason = t.DelayReason
                    })
                    .ToListAsync();

                return Ok(tasks);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des tâches assignées", details = ex.Message });
            }
        }

        // ==========================================
        // POST: CRÉER UNE NOUVELLE TÂCHE
        // ==========================================

        /// <summary>
        /// Crée une nouvelle tâche
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<TaskItem>> CreateTask(CreateTaskItemDto dto)
        {
            try
            {
                // === VALIDATION ===
                if (string.IsNullOrWhiteSpace(dto.Title))
                    return BadRequest(new { error = "Le titre est obligatoire" });

                if (dto.DueDate < dto.StartDate)
                    return BadRequest(new { error = "La date d'échéance doit être après la date de début" });

                // Vérifier que la colonne existe
                var column = await _context.Columns
                    .Include(c => c.Project)
                    .FirstOrDefaultAsync(c => c.Id == dto.ColumnId);

                if (column == null)
                    return NotFound(new { error = "Colonne introuvable" });

                // Vérifier que le projet existe (si fourni)
                if (dto.ProjectId.HasValue)
                {
                    var projectExists = await _context.Projects.AnyAsync(p => p.Id == dto.ProjectId.Value);
                    if (!projectExists)
                        return NotFound(new { error = "Projet introuvable" });
                }

                // Vérifier que l'utilisateur assigné existe (si fourni)
                User? assignedUser = null;
                if (dto.AssignedUserId.HasValue)
                {
                    assignedUser = await _context.Users.FindAsync(dto.AssignedUserId.Value);
                    if (assignedUser == null)
                        return NotFound(new { error = "Utilisateur assigné introuvable" });
                }

                // === CRÉER LA TÂCHE ===
                var task = new TaskItem
                {
                    Title = dto.Title,
                    Description = dto.Description,
                    Percentage = dto.Percentage,
                    ColumnId = dto.ColumnId,
                    StartDate = dto.StartDate,
                    DueDate = dto.DueDate,
                    AssignedUserId = dto.AssignedUserId,
                    ProjectId = dto.ProjectId ?? column.ProjectId,
                    IsCompleted = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Tasks.Add(task);
                await _context.SaveChangesAsync();

                // === CRÉER NOTIFICATION SI ASSIGNÉE ===
                var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var currentUsername = User.FindFirst(ClaimTypes.Name)?.Value ?? "Utilisateur";

                if (task.AssignedUserId.HasValue && task.AssignedUserId != currentUserId)
                {
                    // Récupérer le projet pour avoir son titre
                    var project = await _context.Projects.FindAsync(task.ProjectId);

                    var notification = new Notification
                    {
                        UserId = task.AssignedUserId.Value,
                        Message = $"{currentUsername} vous a assigné la tâche : {task.Title}",
                        Link = $"/tasks/{task.Id}",
                        ProjectId = task.ProjectId,
                        TaskItemId = task.Id,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Notifications.Add(notification);
                    await _context.SaveChangesAsync();

                    // === ENVOYER VIA SIGNALR ===
                    try
                    {
                        await _hubContext.Clients
                            .User(task.AssignedUserId.Value.ToString())
                            .SendAsync("ReceiveNotification", new
                            {
                                id = notification.Id,
                                message = notification.Message,
                                link = notification.Link,
                                isRead = false,
                                createdAt = notification.CreatedAt,
                                taskId = task.Id,
                                taskTitle = task.Title,
                                projectId = task.ProjectId,
                                projectTitle = project?.Title ?? "",
                                type = "task_assigned"
                            });

                        Console.WriteLine($"✅ Notification envoyée à l'utilisateur {task.AssignedUserId.Value}");
                    }
                    catch (Exception signalREx)
                    {
                        Console.WriteLine($"⚠️ Erreur SignalR (non bloquante): {signalREx.Message}");
                        // La notification est quand même sauvegardée en BDD
                    }
                }

                // Recharger la tâche avec ses relations pour la réponse
                var createdTask = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Include(t => t.Column)
                    .FirstOrDefaultAsync(t => t.Id == task.Id);

                return CreatedAtAction(nameof(GetTaskItem), new { id = task.Id }, createdTask);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de la création de la tâche",
                    details = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        // ==========================================
        // PUT: METTRE À JOUR UNE TÂCHE
        // ==========================================

        /// <summary>
        /// Met à jour une tâche existante
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, UpdateTaskItemDto dto)
        {
            try
            {
                // Charger la tâche avec ses relations
                var task = await _context.Tasks
                    .Include(t => t.Column)
                        .ThenInclude(c => c.Project)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (task == null)
                    return NotFound(new { error = "Tâche introuvable" });

                // Validation
                if (string.IsNullOrWhiteSpace(dto.Title))
                    return BadRequest(new { error = "Le titre est obligatoire" });

                if (dto.DueDate < dto.StartDate)
                    return BadRequest(new { error = "La date d'échéance doit être après la date de début" });

                // Vérifier que l'utilisateur assigné existe (si fourni)
                User? newAssignedUser = null;
                if (dto.AssignedUserId.HasValue)
                {
                    newAssignedUser = await _context.Users.FindAsync(dto.AssignedUserId.Value);
                    if (newAssignedUser == null)
                        return NotFound(new { error = "Utilisateur assigné introuvable" });
                }

                // === DÉTECTER SI L'ASSIGNATION A CHANGÉ ===
                var oldAssignedUserId = task.AssignedUserId;
                var assignmentChanged = oldAssignedUserId != dto.AssignedUserId;

                // Mise à jour des champs
                task.Title = dto.Title;
                task.Description = dto.Description;
                task.Percentage = dto.Percentage;
                task.IsCompleted = dto.IsCompleted;
                task.StartDate = dto.StartDate;
                task.DueDate = dto.DueDate;
                task.AssignedUserId = dto.AssignedUserId;
                task.DelayReason = dto.DelayReason;

                await _context.SaveChangesAsync();

                // === CRÉER NOTIFICATION SI RÉAFFECTÉE ===
                var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var currentUsername = User.FindFirst(ClaimTypes.Name)?.Value ?? "Utilisateur";

                if (assignmentChanged && dto.AssignedUserId.HasValue && dto.AssignedUserId != currentUserId)
                {
                    string notificationMessage;

                    if (oldAssignedUserId.HasValue)
                    {
                        // Réaffectation d'une personne à une autre
                        notificationMessage = $"{currentUsername} vous a réaffecté la tâche : {task.Title}";
                    }
                    else
                    {
                        // Première assignation
                        notificationMessage = $"{currentUsername} vous a assigné la tâche : {task.Title}";
                    }

                    var notification = new Notification
                    {
                        UserId = dto.AssignedUserId.Value,
                        Message = notificationMessage,
                        Link = $"/tasks/{task.Id}",
                        ProjectId = task.Column?.ProjectId,
                        TaskItemId = task.Id,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Notifications.Add(notification);
                    await _context.SaveChangesAsync();

                    // === ENVOYER VIA SIGNALR ===
                    try
                    {
                        await _hubContext.Clients
                            .User(dto.AssignedUserId.Value.ToString())
                            .SendAsync("ReceiveNotification", new
                            {
                                id = notification.Id,
                                message = notification.Message,
                                link = notification.Link,
                                isRead = false,
                                createdAt = notification.CreatedAt,
                                taskId = task.Id,
                                taskTitle = task.Title,
                                projectId = task.Column?.ProjectId,
                                projectTitle = task.Column?.Project?.Title ?? "",
                                type = oldAssignedUserId.HasValue ? "task_reassigned" : "task_assigned"
                            });

                        Console.WriteLine($"✅ Notification de réaffectation envoyée à l'utilisateur {dto.AssignedUserId.Value}");
                    }
                    catch (Exception signalREx)
                    {
                        Console.WriteLine($"⚠️ Erreur SignalR (non bloquante): {signalREx.Message}");
                        // La notification est quand même sauvegardée en BDD
                    }
                }

                // Recharger la tâche avec ses relations pour la réponse
                var updatedTask = await _context.Tasks
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Include(t => t.Column)
                    .FirstOrDefaultAsync(t => t.Id == id);

                return Ok(new
                {
                    message = "Tâche mise à jour avec succès",
                    task = updatedTask,
                    notificationSent = assignmentChanged && dto.AssignedUserId.HasValue
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erreur mise à jour tâche {id}: {ex.Message}");
                return StatusCode(500, new
                {
                    error = "Erreur lors de la mise à jour de la tâche",
                    details = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        // ==========================================
        // DELETE: SUPPRIMER UNE TÂCHE
        // ==========================================

        /// <summary>
        /// Supprime une tâche
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            // Utiliser une transaction pour garantir la cohérence
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var task = await _context.Tasks.FindAsync(id);
                if (task == null)
                    return NotFound(new { error = "Tâche introuvable" });

                // === SUPPRESSION MANUELLE DANS L'ORDRE CORRECT ===

                // 1. Supprimer les NOTIFICATIONS liées à cette tâche
                var notifications = await _context.Notifications
                    .Where(n => n.TaskItemId == id)
                    .ToListAsync();

                if (notifications.Any())
                {
                    _context.Notifications.RemoveRange(notifications);
                    Console.WriteLine($"🗑️ Suppression de {notifications.Count} notification(s)");
                }

                // 2. Supprimer les COMMENTAIRES
                var comments = await _context.Comments
                    .Where(c => c.TaskItemId == id)
                    .ToListAsync();

                if (comments.Any())
                {
                    _context.Comments.RemoveRange(comments);
                    Console.WriteLine($"🗑️ Suppression de {comments.Count} commentaire(s)");
                }

                // 3. Supprimer les ATTACHMENTS (fichiers joints)
                var attachments = await _context.Attachments
                    .Where(a => a.TaskItemId == id)
                    .ToListAsync();

                if (attachments.Any())
                {
                    // Supprimer les fichiers physiques du disque
                    foreach (var attachment in attachments)
                    {
                        if (!string.IsNullOrEmpty(attachment.FilePath))
                        {
                            var filePath = Path.Combine(_environment.WebRootPath, attachment.FilePath.TrimStart('/'));
                            if (System.IO.File.Exists(filePath))
                            {
                                try
                                {
                                    System.IO.File.Delete(filePath);
                                    Console.WriteLine($"🗑️ Fichier supprimé: {filePath}");
                                }
                                catch (Exception fileEx)
                                {
                                    Console.WriteLine($"⚠️ Erreur suppression fichier: {fileEx.Message}");
                                    // Continuer même si la suppression du fichier échoue
                                }
                            }
                        }
                    }

                    _context.Attachments.RemoveRange(attachments);
                    Console.WriteLine($"🗑️ Suppression de {attachments.Count} attachment(s)");
                }

                // 4. Supprimer les MEETING DECISIONS qui référencent cette tâche
                var meetingDecisions = await _context.MeetingDecisions
                    .Where(md => md.TaskItemId == id)
                    .ToListAsync();

                if (meetingDecisions.Any())
                {
                    _context.MeetingDecisions.RemoveRange(meetingDecisions);
                    Console.WriteLine($"🗑️ Suppression de {meetingDecisions.Count} décision(s) de réunion");
                }

                // 5. ENFIN, supprimer la TÂCHE elle-même
                _context.Tasks.Remove(task);

                // Sauvegarder tous les changements
                await _context.SaveChangesAsync();

                // Committer la transaction
                await transaction.CommitAsync();

                Console.WriteLine($"✅ Tâche {id} supprimée avec succès");

                return Ok(new
                {
                    message = "Tâche supprimée avec succès",
                    deletedTask = new
                    {
                        Id = id,
                        Title = task.Title
                    },
                    deletedItems = new
                    {
                        Notifications = notifications.Count,
                        Comments = comments.Count,
                        Attachments = attachments.Count,
                        MeetingDecisions = meetingDecisions.Count,
                        Total = notifications.Count + comments.Count + attachments.Count + meetingDecisions.Count
                    }
                });
            }
            catch (Exception ex)
            {
                // Rollback en cas d'erreur
                await transaction.RollbackAsync();

                Console.WriteLine($"❌ Erreur suppression tâche {id}: {ex.Message}");

                return StatusCode(500, new
                {
                    error = "Erreur lors de la suppression de la tâche",
                    details = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        [HttpDelete("attachment/{attachmentId}")]
        public async Task<IActionResult> DeleteAttachment(int attachmentId)
        {
            try
            {
                var attachment = await _context.Attachments.FindAsync(attachmentId);

                if (attachment == null)
                    return NotFound(new { error = "Fichier introuvable" });

                // Supprimer le fichier physique
                var webRootPath = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var filePath = Path.Combine(webRootPath, attachment.FilePath.TrimStart('/').Replace("/", "\\"));

                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                // Supprimer de la BDD
                _context.Attachments.Remove(attachment);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Fichier supprimé avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur suppression", details = ex.Message });
            }
        }

        // ==========================================
        // POST: RAISON DU RETARD
        // ==========================================

        /// <summary>
        /// Sauvegarde ou met à jour la raison du retard d'une tâche
        /// </summary>
        [HttpPost("{taskId}/delay-reason")]
        public async Task<IActionResult> SaveDelayReason(int taskId, [FromBody] DelayReasonDto dto)
        {
            try
            {
                var task = await _context.Tasks.FindAsync(taskId);
                if (task == null)
                    return NotFound(new { error = "Tâche introuvable" });

                task.DelayReason = dto.Reason;
                await _context.SaveChangesAsync();

                // ✅ CORRECTION: Retourner un objet au lieu de NoContent()
                return Ok(new
                {
                    id = task.Id,
                    delayReason = task.DelayReason,
                    message = "Raison du retard enregistrée avec succès"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de la sauvegarde de la raison du retard",
                    details = ex.Message
                });
            }
        }
        // ==========================================
        // POST: UPLOAD DE FICHIER
        // ==========================================

        /// <summary>
        /// Upload un fichier pour une tâche spécifique
        /// </summary>
        // ✅ VÉRIFIER/REMPLACER CETTE MÉTHODE DANS TaskItemsController.cs

        [HttpPost("{id}/upload")]
        public async Task<IActionResult> UploadFile(int id, IFormFile file)
        {
            try
            {
                var task = await _context.Tasks.FindAsync(id);
                if (task == null)
                    return NotFound(new { error = "Tâche introuvable" });

                if (file == null || file.Length == 0)
                    return BadRequest(new { error = "Aucun fichier fourni" });

                // Validation
                const long maxSize = 10 * 1024 * 1024; // 10MB
                if (file.Length > maxSize)
                    return BadRequest(new { error = "Fichier trop volumineux (max 10MB)" });

                // Générer un nom de fichier unique
                var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");

                // Créer le dossier s'il n'existe pas
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var filePath = Path.Combine(uploadsFolder, fileName);

                // Sauvegarder le fichier
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // ✅ IMPORTANT: Créer l'entité Attachment et l'ajouter à la base de données
                var attachment = new Attachment
                {
                    Name = file.FileName,
                    Url = $"/uploads/{fileName}",
                    FilePath = $"/uploads/{fileName}",
                    TaskItemId = id
                };

                _context.Attachments.Add(attachment);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Fichier uploadé avec succès",
                    filePath = $"/uploads/{fileName}",
                    fullUrl = $"{Request.Scheme}://{Request.Host}/uploads/{fileName}",
                    fileName = file.FileName,
                    attachmentId = attachment.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de l'upload", details = ex.Message });
            }
        }

        [HttpGet("calendar/{userId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetCalendarTasks(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return NotFound(new { error = "Utilisateur introuvable" });
                }

                IQueryable<TaskItem> tasksQuery;

                switch (user.Role)
                {
                    case "Admin":
                        // Admin voit TOUTES les tâches
                        tasksQuery = _context.Tasks;
                        Console.WriteLine($"👑 Admin {user.Username} - Toutes les tâches");
                        break;

                    case "Manager":
                        // Manager voit:
                        // 1. Tâches des projets qu'il a créés
                        // 2. Tâches assignées à lui
                        var managerProjectIds = await _context.Projects
                            .Where(p => p.OwnerId == userId)
                            .Select(p => p.Id)
                            .ToListAsync();

                        Console.WriteLine($"👔 Manager {user.Username} - Projets: [{string.Join(", ", managerProjectIds)}]");

                        // ✅ CORRECTION: Vérifier que ProjectId n'est pas null avant de comparer
                        tasksQuery = _context.Tasks
                            .Where(t =>
                                (t.ProjectId.HasValue && managerProjectIds.Contains(t.ProjectId.Value)) || // Projets qu'il gère
                                t.AssignedUserId == userId                                                  // Tâches assignées à lui
                            );
                        break;

                    case "Member":
                    default:
                        // Member voit uniquement ses tâches assignées
                        tasksQuery = _context.Tasks
                            .Where(t => t.AssignedUserId == userId);
                        Console.WriteLine($"👤 Member {user.Username} - Tâches assignées");
                        break;
                }

                var tasks = await tasksQuery
                    .Include(t => t.AssignedUser)
                    .Include(t => t.Project)
                    .Select(t => new
                    {
                        t.Id,
                        t.Title,
                        t.Description,
                        t.StartDate,
                        t.DueDate,
                        t.IsCompleted,
                        t.AssignedUserId,
                        AssignedUserName = t.AssignedUser != null ? t.AssignedUser.Username : null,
                        t.ProjectId,
                        ProjectTitle = t.Project != null ? t.Project.Title : null
                    })
                    .ToListAsync();

                Console.WriteLine($"✅ Calendrier - {tasks.Count} tâche(s) retournée(s) pour {user.Username}");

                // Debug: afficher les tâches
                foreach (var task in tasks)
                {
                    Console.WriteLine($"   - [{task.Id}] {task.Title} | Projet: {task.ProjectTitle} | Assigné à: {task.AssignedUserName}");
                }

                return Ok(tasks);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erreur GetCalendarTasks: {ex.Message}");
                Console.WriteLine($"   Stack: {ex.StackTrace}");
                return StatusCode(500, new { error = "Erreur serveur", details = ex.Message });
            }
        }

        // ==========================================
        // MÉTHODES UTILITAIRES PRIVÉES
        // ==========================================

        private bool TaskItemExists(int id)
        {
            return _context.Tasks.Any(e => e.Id == id);
        }
    }
}
