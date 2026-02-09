using GestionProjet.Dto;
using GestionProjet.Entities;
using GestionProjet.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GestionProjet.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MeetingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public MeetingsController(ApplicationDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // ==========================================
        // POST: CRÉER UNE RÉUNION
        // ==========================================

        /// <summary>
        /// Crée une nouvelle réunion avec participants et tâches associées
        /// Envoie automatiquement des notifications à tous les participants
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create(MeetingCreateDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                // ==========================================
                // VALIDATIONS
                // ==========================================

                // Validation de l'heure et durée
                if (dto.EndTime <= dto.StartTime)
                    return BadRequest(new { error = "L'heure de fin doit être après l'heure de début" });

                if (dto.DurationMinutes <= 0)
                    return BadRequest(new { error = "La durée doit être positive" });

                // Validation de la date
                if (dto.MeetingDate.Date < DateTime.Today)
                    return BadRequest(new { error = "La date de réunion ne peut pas être dans le passé" });

                // Calcul automatique de la durée si non fournie
                if (dto.DurationMinutes == 0)
                {
                    dto.DurationMinutes = (int)(dto.EndTime - dto.StartTime).TotalMinutes;
                }

                // Vérifier le projet
                var project = await _context.Projects
                    .Include(p => p.Owner)
                    .FirstOrDefaultAsync(p => p.Id == dto.ProjectId);

                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                // Vérification permission : Admin ou propriétaire du projet
                if (role != "Admin" && project.OwnerId != userId)
                    return Unauthorized(new { error = "Vous n'avez pas la permission de créer une réunion dans ce projet" });

                // Vérifier que tous les participants existent
                if (dto.AttendeesIds != null && dto.AttendeesIds.Any())
                {
                    var existingUserIds = await _context.Users
                        .Where(u => dto.AttendeesIds.Contains(u.Id))
                        .Select(u => u.Id)
                        .ToListAsync();

                    var missingIds = dto.AttendeesIds.Except(existingUserIds).ToList();
                    if (missingIds.Any())
                        return BadRequest(new { error = $"Utilisateurs introuvables : {string.Join(", ", missingIds)}" });
                }

                // Vérifier que toutes les tâches existent
                if (dto.TaskItemIds != null && dto.TaskItemIds.Any())
                {
                    var existingTaskIds = await _context.Tasks
                        .Where(t => dto.TaskItemIds.Contains(t.Id))
                        .Select(t => t.Id)
                        .ToListAsync();

                    var missingIds = dto.TaskItemIds.Except(existingTaskIds).ToList();
                    if (missingIds.Any())
                        return BadRequest(new { error = $"Tâches introuvables : {string.Join(", ", missingIds)}" });
                }

                // ==========================================
                // CRÉATION DE LA RÉUNION
                // ==========================================

                var meeting = new Meeting
                {
                    ProjectId = dto.ProjectId,
                    MeetingDate = dto.MeetingDate,
                    StartTime = dto.StartTime,
                    EndTime = dto.EndTime,
                    DurationMinutes = dto.DurationMinutes
                };

                _context.Meetings.Add(meeting);
                await _context.SaveChangesAsync();

                // ==========================================
                // AJOUT DES PARTICIPANTS
                // ==========================================

                var usersToNotify = new HashSet<int>();

                if (dto.AttendeesIds != null)
                {
                    foreach (var attendeeId in dto.AttendeesIds)
                    {
                        _context.MeetingAttendees.Add(new MeetingAttendee
                        {
                            MeetingId = meeting.Id,
                            UserId = attendeeId
                        });

                        // Ajouter à la liste des notifications (sauf créateur)
                        if (attendeeId != userId)
                            usersToNotify.Add(attendeeId);
                    }
                }

                // ==========================================
                // AJOUT DES DÉCISIONS/TÂCHES
                // ==========================================

                if (dto.TaskItemIds != null)
                {
                    foreach (var taskId in dto.TaskItemIds)
                    {
                        var task = await _context.Tasks
                            .Include(t => t.AssignedUser)
                            .FirstOrDefaultAsync(t => t.Id == taskId);

                        if (task != null)
                        {
                            _context.MeetingDecisions.Add(new MeetingDecision
                            {
                                MeetingId = meeting.Id,
                                TaskItemId = taskId
                            });

                            // Notifier l'utilisateur assigné à la tâche
                            if (task.AssignedUserId.HasValue && task.AssignedUserId.Value != userId)
                            {
                                usersToNotify.Add(task.AssignedUserId.Value);

                                // Créer une notification pour l'assigné
                                var notification = new Notification
                                {
                                    UserId = task.AssignedUserId.Value,
                                    Message = $"Une réunion a été créée pour discuter de votre tâche '{task.Title}' le {dto.MeetingDate:dd/MM/yyyy}",
                                    CreatedAt = DateTime.UtcNow,
                                    IsRead = false,
                                    ProjectId = dto.ProjectId,
                                    TaskItemId = taskId,
                                    MeetingId = meeting.Id,
                                    Link = $"/meetings/{meeting.Id}"
                                };

                                _context.Notifications.Add(notification);
                            }
                        }
                    }
                }

                // ==========================================
                // NOTIFICATIONS POUR TOUS LES PARTICIPANTS
                // ==========================================

                foreach (var uid in usersToNotify)
                {
                    var notification = new Notification
                    {
                        UserId = uid,
                        Message = $"Vous êtes invité à une réunion pour le projet '{project.Title}' le {dto.MeetingDate:dd/MM/yyyy} de {dto.StartTime:hh\\:mm} à {dto.EndTime:hh\\:mm}",
                        CreatedAt = DateTime.UtcNow,
                        IsRead = false,
                        ProjectId = dto.ProjectId,
                        MeetingId = meeting.Id,
                        Link = $"/meetings/{meeting.Id}"
                    };

                    _context.Notifications.Add(notification);
                }

                await _context.SaveChangesAsync();

                // ==========================================
                // ENVOI DES NOTIFICATIONS EN TEMPS RÉEL (SignalR)
                // ==========================================

                if (_hubContext != null)
                {
                    foreach (var uid in usersToNotify)
                    {
                        var notificationMessage = $"Vous êtes invité à une réunion pour le projet '{project.Title}'";

                        await _hubContext.Clients.User(uid.ToString())
                            .SendAsync("ReceiveNotification", new
                            {
                                Message = notificationMessage,
                                Link = $"/meetings/{meeting.Id}",
                                ProjectId = dto.ProjectId,
                                MeetingId = meeting.Id,
                                CreatedAt = DateTime.UtcNow
                            });
                    }
                }

                return Ok(new
                {
                    message = "Réunion créée et notifications envoyées",
                    meetingId = meeting.Id,
                    notifiedUsers = usersToNotify.Count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la création de la réunion", details = ex.Message });
            }
        }

        // ==========================================
        // GET: LISTE DES RÉUNIONS À VENIR
        // ==========================================

        /// <summary>
        /// Récupère les réunions à venir accessibles par l'utilisateur
        /// Admin: toutes les réunions | Autres: réunions où ils sont impliqués
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MeetingDto>>> GetMeetings()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                var today = DateTime.Today;

                // Construction de la requête de base
                IQueryable<Meeting> query = _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees).ThenInclude(a => a.User)
                    .Include(m => m.Decisions).ThenInclude(d => d.TaskItem).ThenInclude(t => t.AssignedUser);

                // Filtrage selon le rôle
                if (role == "Admin")
                {
                    // Admin voit toutes les réunions à venir
                    query = query.Where(m => m.MeetingDate >= today);
                }
                else
                {
                    // Autres utilisateurs voient seulement les réunions pertinentes
                    query = query.Where(m =>
                        m.MeetingDate >= today &&
                        (m.Project.OwnerId == userId ||                              // Chef du projet
                         m.Attendees.Any(a => a.UserId == userId) ||                // Participant
                         m.Decisions.Any(d => d.TaskItem.AssignedUserId == userId)) // Assigné à une tâche
                    );
                }

                var meetings = await query
                    .OrderBy(m => m.MeetingDate)
                    .ThenBy(m => m.StartTime)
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
        // GET: LISTE DES RÉUNIONS PASSÉES
        // ==========================================

        /// <summary>
        /// Récupère les réunions passées accessibles par l'utilisateur
        /// </summary>
        [HttpGet("past")]
        public async Task<ActionResult<IEnumerable<MeetingDto>>> GetPastMeetings()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                var today = DateTime.Today;

                IQueryable<Meeting> query = _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees).ThenInclude(a => a.User)
                    .Include(m => m.Decisions).ThenInclude(d => d.TaskItem).ThenInclude(t => t.AssignedUser);

                // Filtrage selon le rôle
                if (role == "Admin")
                {
                    query = query.Where(m => m.MeetingDate < today);
                }
                else
                {
                    query = query.Where(m =>
                        m.MeetingDate < today &&
                        (m.Project.OwnerId == userId ||
                         m.Attendees.Any(a => a.UserId == userId) ||
                         m.Decisions.Any(d => d.TaskItem.AssignedUserId == userId))
                    );
                }

                var meetings = await query
                    .OrderByDescending(m => m.MeetingDate)
                    .ThenByDescending(m => m.StartTime)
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
                return StatusCode(500, new { error = "Erreur lors de la récupération des réunions passées", details = ex.Message });
            }
        }

        // ==========================================
        // GET: RÉUNION PAR ID
        // ==========================================

        /// <summary>
        /// Récupère une réunion spécifique avec tous ses détails
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<MeetingDto>> GetById(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                var meeting = await _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees)
                        .ThenInclude(a => a.User)
                    .Include(m => m.Decisions)
                        .ThenInclude(d => d.TaskItem)
                            .ThenInclude(t => t.AssignedUser)  // ✅ IMPORTANT: Include pour avoir assignedUsername
                    .Include(m => m.Decisions)
                        .ThenInclude(d => d.TaskItem)
                            .ThenInclude(t => t.Column)  // ✅ IMPORTANT: Include pour avoir le statut
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (meeting == null)
                    return NotFound(new { error = "Réunion introuvable" });

                // Vérification permission
                if (role != "Admin" &&
                    meeting.Project.OwnerId != userId &&
                    !meeting.Attendees.Any(a => a.UserId == userId))
                {
                    return Unauthorized(new { error = "Vous n'avez pas accès à cette réunion" });
                }

                // ✅ CORRECTION: Retourner des objets de décisions complets
                var dto = new MeetingDto
                {
                    Id = meeting.Id,
                    MeetingDate = meeting.MeetingDate,
                    StartTime = meeting.StartTime,
                    EndTime = meeting.EndTime,
                    DurationMinutes = meeting.DurationMinutes,
                    ProjectId = meeting.ProjectId,
                    ProjectTitle = meeting.Project.Title,
                    ProjectOwnerId = meeting.Project.OwnerId,

                    Attendees = meeting.Attendees
                        .Select(a => a.User.Username)
                        .ToList(),

                    AttendeesIds = meeting.Attendees
                        .Select(a => a.UserId)
                        .ToList(),

                    // ✅ NOUVEAU: Retourner des objets MeetingDecisionDto au lieu de strings
                    DecisionsDetails = meeting.Decisions
                        .Select(d => new MeetingDecisionDto
                        {
                            TaskId = d.TaskItemId,
                            TaskTitle = d.TaskItem.Title,
                            Owner = d.TaskItem.AssignedUser?.Username ?? "Non assigné",
                            DueDate = d.TaskItem.DueDate,
                            Percentage = d.TaskItem.Percentage,  // ✅ Poids de la tâche
                            IsCompleted = d.TaskItem.IsCompleted,  // ✅ Statut
                            ColumnId = d.TaskItem.ColumnId,  // ✅ ID de la colonne
                            Description = d.TaskItem.Description,
                            AssignedUserId = d.TaskItem.AssignedUserId
                        })
                        .ToList(),

                    // Garder l'ancien champ pour compatibilité
                    Decisions = meeting.Decisions
                        .Select(d => d.TaskItem.Title)
                        .ToList()
                };

                return Ok(dto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération de la réunion", details = ex.Message });
            }
        }

        // ==========================================
        // GET: RÉUNIONS PAR PROJET
        // ==========================================

        /// <summary>
        /// Récupère toutes les réunions d'un projet spécifique
        /// </summary>
        [HttpGet("by-project/{projectId}")]
        public async Task<ActionResult<IEnumerable<MeetingDto>>> GetMeetingsByProject(int projectId)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                // Vérifier que le projet existe
                var project = await _context.Projects.FindAsync(projectId);
                if (project == null)
                    return NotFound(new { error = "Projet introuvable" });

                // Vérifier les permissions (sauf Admin)
                if (role != "Admin" && project.OwnerId != userId)
                {
                    // Vérifier si l'utilisateur est participant ou assigné à une tâche
                    var hasAccess = await _context.Meetings
                        .Where(m => m.ProjectId == projectId)
                        .AnyAsync(m => m.Attendees.Any(a => a.UserId == userId) ||
                                      m.Decisions.Any(d => d.TaskItem.AssignedUserId == userId));

                    if (!hasAccess)
                        return Forbid();
                }

                var meetings = await _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees).ThenInclude(a => a.User)
                    .Include(m => m.Decisions).ThenInclude(d => d.TaskItem).ThenInclude(t => t.AssignedUser)
                    .Where(m => m.ProjectId == projectId)
                    .OrderBy(m => m.MeetingDate)
                    .ThenBy(m => m.StartTime)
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
                return StatusCode(500, new { error = "Erreur lors de la récupération des réunions du projet", details = ex.Message });
            }
        }

        // ==========================================
        // PUT: METTRE À JOUR UNE RÉUNION
        // ==========================================

        /// <summary>
        /// Met à jour une réunion existante
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, MeetingCreateDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                var meeting = await _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees)
                    .Include(m => m.Decisions)
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (meeting == null)
                    return NotFound(new { error = "Réunion introuvable" });

                // Vérification permission
                if (role != "Admin" && meeting.Project.OwnerId != userId)
                    return Unauthorized(new { error = "Vous n'avez pas la permission de modifier cette réunion" });

                // Validations
                if (dto.EndTime <= dto.StartTime)
                    return BadRequest(new { error = "L'heure de fin doit être après l'heure de début" });

                if (dto.DurationMinutes <= 0)
                    return BadRequest(new { error = "La durée doit être positive" });

                // Mise à jour des informations de base
                meeting.MeetingDate = dto.MeetingDate;
                meeting.StartTime = dto.StartTime;
                meeting.EndTime = dto.EndTime;
                meeting.DurationMinutes = dto.DurationMinutes;

                // Mise à jour des participants
                _context.MeetingAttendees.RemoveRange(meeting.Attendees);

                if (dto.AttendeesIds != null)
                {
                    foreach (var attendeeId in dto.AttendeesIds)
                    {
                        _context.MeetingAttendees.Add(new MeetingAttendee
                        {
                            MeetingId = meeting.Id,
                            UserId = attendeeId
                        });
                    }
                }

                // Mise à jour des décisions/tâches
                _context.MeetingDecisions.RemoveRange(meeting.Decisions);

                if (dto.TaskItemIds != null)
                {
                    foreach (var taskId in dto.TaskItemIds)
                    {
                        _context.MeetingDecisions.Add(new MeetingDecision
                        {
                            MeetingId = meeting.Id,
                            TaskItemId = taskId
                        });
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new { message = "Réunion mise à jour avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la mise à jour de la réunion", details = ex.Message });
            }
        }

        // ==========================================
        // DELETE: SUPPRIMER UNE RÉUNION
        // ==========================================

        /// <summary>
        /// Supprime une réunion
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                var meeting = await _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees)      // ✅ AJOUTÉ
                    .Include(m => m.Decisions)      // ✅ AJOUTÉ
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (meeting == null)
                    return NotFound(new { error = "Réunion introuvable" });

                // Vérification permission
                if (role != "Admin" && meeting.Project.OwnerId != userId)
                    return Unauthorized(new { error = "Vous n'avez pas la permission de supprimer cette réunion" });

                // ✅ SUPPRIMER LES DÉPENDANCES D'ABORD
                // Supprimer les participants
                if (meeting.Attendees != null && meeting.Attendees.Any())
                {
                    _context.MeetingAttendees.RemoveRange(meeting.Attendees);
                }

                // Supprimer les décisions
                if (meeting.Decisions != null && meeting.Decisions.Any())
                {
                    _context.MeetingDecisions.RemoveRange(meeting.Decisions);
                }

                // Supprimer les notifications liées
                var notifications = await _context.Notifications
                    .Where(n => n.MeetingId == id)
                    .ToListAsync();

                if (notifications.Any())
                {
                    _context.Notifications.RemoveRange(notifications);
                }

                // Supprimer la réunion
                _context.Meetings.Remove(meeting);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Réunion supprimée avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la suppression de la réunion", details = ex.Message });
            }
        }

        // ==========================================
        // GET: STATISTIQUES DES RÉUNIONS
        // ==========================================

        /// <summary>
        /// Récupère des statistiques sur les réunions
        /// </summary>
        [HttpGet("statistics")]
        public async Task<ActionResult<object>> GetStatistics()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                var today = DateTime.Today;

                IQueryable<Meeting> query = _context.Meetings
                    .Include(m => m.Project)
                    .Include(m => m.Attendees);

                // Filtrage selon le rôle
                if (role != "Admin")
                {
                    query = query.Where(m =>
                        m.Project.OwnerId == userId ||
                        m.Attendees.Any(a => a.UserId == userId)
                    );
                }

                var totalMeetings = await query.CountAsync();
                var upcomingMeetings = await query.CountAsync(m => m.MeetingDate >= today);
                var pastMeetings = await query.CountAsync(m => m.MeetingDate < today);
                var todayMeetings = await query.CountAsync(m => m.MeetingDate.Date == today);

                return Ok(new
                {
                    totalMeetings,
                    upcomingMeetings,
                    pastMeetings,
                    todayMeetings
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors de la récupération des statistiques", details = ex.Message });
            }
        }
    }
}