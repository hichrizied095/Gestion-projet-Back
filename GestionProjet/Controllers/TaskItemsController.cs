using GestionProjet.Dto;
using GestionProjet.Entities;
using GestionProjet.Hubs;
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
    [Route("api/[controller]")]
    [ApiController]
    public class TaskItemsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;


        public TaskItemsController(ApplicationDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;

        }

        // GET: api/TaskItems
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskItem>>> GetTasks()
        {
            return await _context.Tasks.ToListAsync();
        }

        // GET: api/TaskItems/5
        [HttpGet("{id}")]
        public async Task<ActionResult<TaskItem>> GetTaskItem(int id)
        {
            var taskItem = await _context.Tasks.FindAsync(id);

            if (taskItem == null)
            {
                return NotFound();
            }

            return taskItem;
        }
        [HttpGet("participants/project/{projectId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetParticipantsInProject(int projectId)
        {
            var users = await _context.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.Column)
                .Where(t => t.AssignedUserId != null && t.Column.ProjectId == projectId)
                .Select(t => new
                {
                    t.AssignedUserId,
                    Username = t.AssignedUser.Username
                })
                .Distinct()
                .ToListAsync();

            return Ok(users);
        }
        [HttpGet("project/{projectId}/grouped-by-user")]
        public async Task<ActionResult> GetTasksGroupedByUserInProject(int projectId)
        {
            var tasks = await _context.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.Column)
                .Where(t => t.AssignedUserId != null && t.Column.ProjectId == projectId)
                .ToListAsync();

            var result = tasks
                .GroupBy(t => t.AssignedUserId)
                .Select(g => new
                {
                    user = new
                    {
                        id = g.First().AssignedUserId,
                        username = g.First().AssignedUser.Username
                    },
                    tasks = g.Select(t => new {
                        t.Id,
                        t.Title,
                        t.Description,
                        t.StartDate,
                        t.DueDate,
                        t.IsCompleted,
                        t.ColumnId,
                        t.AssignedUserId
                    })
                });

            return Ok(result);
        }


        // GET: api/TaskItems/by-column/{columnId}
        [HttpGet("by-column/{columnId}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksByColumn(int columnId)
        {
            var tasks = await _context.Tasks
                .Where(t => t.ColumnId == columnId)
                .Select(t => new TaskItemDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    ColumnId = t.ColumnId,
                    IsCompleted = t.IsCompleted,
                    StartDate = t.StartDate,
                    DueDate = t.DueDate
                })
                .ToListAsync();

            return Ok(tasks);
        }
        [HttpGet("assigned-to/{userId}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksAssignedToUser(int userId)
        {
            var tasks = await _context.Tasks
                .Where(t => t.AssignedUserId == userId)
                .Select(t => new TaskItemDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    ColumnId = t.ColumnId,
                    IsCompleted = t.IsCompleted,
                    StartDate = t.StartDate,
                    DueDate = t.DueDate
                })
                .ToListAsync();

            return Ok(tasks);
        }
        [HttpGet("assigned-to/{userId}/project/{projectId}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksForUserInProject(int userId, int projectId)
        {
            var tasks = await _context.Tasks
                .Include(t => t.Column)
                .Where(t => t.AssignedUserId == userId && t.Column.ProjectId == projectId)
                .Select(t => new TaskItemDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    ColumnId = t.ColumnId,
                    IsCompleted = t.IsCompleted,
                    StartDate = t.StartDate,
                    DueDate = t.DueDate
                })
                .ToListAsync();

            return Ok(tasks);
        }

        // GET: api/TaskItems/by-user/{username}
        [HttpGet("by-user/{username}")]
        public async Task<ActionResult<IEnumerable<TaskItemDto>>> GetTasksByUsername(string username)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return NotFound("Utilisateur non trouvé");

            var tasks = await _context.Tasks
                .Where(t => t.AssignedUserId == user.Id)
                .Select(t => new TaskItemDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    ColumnId = t.ColumnId,
                    IsCompleted = t.IsCompleted,
                    StartDate = t.StartDate,
                    DueDate = t.DueDate
                })
                .ToListAsync();

            return Ok(tasks);
        }

        [HttpGet("{id}/details")]
        public async Task<ActionResult<TaskItemDetailsDto>> GetTaskWithDetails(int id)
        {
            var task = await _context.Tasks
                .Include(t => t.Attachments)
                .Include(t => t.Comments)
                .ThenInclude(c => c.User)  // ⬅️ Important
                .Include(t => t.AssignedUser)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
                return NotFound();

            var result = new TaskItemDetailsDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                IsCompleted = task.IsCompleted,
                StartDate = task.StartDate,
                DueDate = task.DueDate,
                ColumnId = task.ColumnId,
                FilePath = task.FilePath,
                AssignedUserId = task.AssignedUserId,
                AssignedUsername = task.AssignedUser != null ? task.AssignedUser.Username : null,
                DelayReason = task.DelayReason,
                Attachments = task.Attachments?.Select(a => new TaskAttachmentDto
                {
                    Name = a.Name,
                    Url = a.Url
                }).ToList() ?? new(),
                Comments = task.Comments?.Select(c => new CommentDto
                {
                    Id = c.Id,
                    Text = c.Text,
                    Username = c.User.Username, // ⬅️ Affiché dans Angular
                    CreatedAt = c.CreatedAt
                }).ToList() ?? new()
            };

            return Ok(result);
        }





        // PUT: api/TaskItems/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutTaskItem(int id, UpdateTaskItemDto dto)
        {
            var taskItem = await _context.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.Column)
                    .ThenInclude(c => c.Project)
                    .ThenInclude(p => p.Owner)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (taskItem == null)
            {
                return NotFound();
            }

            bool wasOverdueBefore = taskItem.DueDate < DateTime.Now && !taskItem.IsCompleted;

            // ✅ Mise à jour des champs
            taskItem.Title = dto.Title;
            taskItem.Description = dto.Description;
            taskItem.IsCompleted = dto.IsCompleted;
            taskItem.StartDate = dto.StartDate;
            taskItem.DueDate = dto.DueDate;
            taskItem.AssignedUserId = dto.AssignedUserId;
            taskItem.DelayReason = dto.DelayReason;

            await _context.SaveChangesAsync();

            // ✅ Notification si réassignée
            if (dto.AssignedUserId.HasValue)
            {
                var notif = new Notification
                {
                    UserId = dto.AssignedUserId.Value,
                    TaskItemId = taskItem.Id,
                    ProjectId = taskItem.Column.ProjectId,
                    Message = $"Vous avez été réassigné à la tâche « {taskItem.Title} » par {taskItem.Column.Project.Owner.Username}",
                    Link = $"/projects/{taskItem.Column.ProjectId}/columns"
                };

                _context.Notifications.Add(notif);
                await _context.SaveChangesAsync();

                // ✅ Envoi via SignalR (objet complet)
                await _hubContext.Clients
                    .User(dto.AssignedUserId.Value.ToString())
                    .SendAsync("ReceiveNotification", new
                    {
                        notif.Id,
                        notif.Message,
                        notif.Link,
                        notif.CreatedAt,
                        TaskId = taskItem.Id,
                        ProjectId = taskItem.Column.ProjectId
                    });
            }

            // ✅ Notification si la tâche devient en retard
            if (taskItem.DueDate < DateTime.Now && !taskItem.IsCompleted && !wasOverdueBefore)
            {
                if (taskItem.AssignedUserId.HasValue)
                {
                    var overdueNotif = new Notification
                    {
                        UserId = taskItem.AssignedUserId.Value,
                        TaskItemId = taskItem.Id,
                        ProjectId = taskItem.Column.ProjectId,
                        Message = $"⚠️ La tâche « {taskItem.Title} » est en retard !",
                        Link = $"/projects/{taskItem.Column.ProjectId}/columns"
                    };

                    _context.Notifications.Add(overdueNotif);
                    await _context.SaveChangesAsync();

                    await _hubContext.Clients
                        .User(taskItem.AssignedUserId.Value.ToString())
                        .SendAsync("ReceiveNotification", new
                        {
                            overdueNotif.Id,
                            overdueNotif.Message,
                            overdueNotif.Link,
                            overdueNotif.CreatedAt,
                            TaskId = taskItem.Id,
                            ProjectId = taskItem.Column.ProjectId
                        });
                }
            }

            return NoContent();
        }

        [HttpGet("test-notif/{userId}")]
        public async Task<IActionResult> TestNotif(int userId)
        {
            await _hubContext.Clients
                .User(userId.ToString())
                .SendAsync("ReceiveNotification", $"🔔 Ceci est un test de notification pour User {userId}");

            return Ok(new { message = "Notification envoyée" });
        }



        // POST: api/TaskItems
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<TaskItem>> PostTaskItem(CreateTaskItemDto dto)
        {
            try
            {
                Console.WriteLine("📩 DTO reçu : " + System.Text.Json.JsonSerializer.Serialize(dto));

                var column = await _context.Columns
                    .Include(c => c.Project)
                        .ThenInclude(p => p.Owner)
                    .FirstOrDefaultAsync(c => c.Id == dto.ColumnId);

                if (column == null) return NotFound("Colonne introuvable");
                if (column.Project == null) return BadRequest("Projet introuvable");

                var task = new TaskItem
                {
                    Title = dto.Title,
                    Description = dto.Description,
                    ColumnId = dto.ColumnId,
                    StartDate = dto.StartDate,
                    DueDate = dto.DueDate,
                    AssignedUserId = dto.AssignedUserId,
                    ProjectId = dto.ProjectId
                };

                _context.Tasks.Add(task);
                await _context.SaveChangesAsync();

                // Création notification
                if (dto.AssignedUserId.HasValue)
                {
                    var notif = new Notification
                    {
                        UserId = dto.AssignedUserId.Value,
                        TaskItemId = task.Id,
                        ProjectId = dto.ProjectId,
                        Message = $"Vous avez été assigné à la tâche « {task.Title} » par {column.Project.Owner.Username}",
                        Link = $"/projects/{dto.ProjectId}/columns"
                    };
                    _context.Notifications.Add(notif);
                    await _context.SaveChangesAsync();

                    // 🔔 Envoi SignalR
                    await _hubContext.Clients
                        .User(dto.AssignedUserId.Value.ToString())
                        .SendAsync("ReceiveNotification", new
                        {
                            notif.Id,
                            notif.Message,
                            notif.Link,
                            notif.CreatedAt,
                            TaskId = task.Id,
                            ProjectId = dto.ProjectId
                        });
                }

                return Ok(task);
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Erreur serveur : " + ex.Message);
                Console.WriteLine("🔍 StackTrace : " + ex.StackTrace);
                return StatusCode(500, new { error = ex.Message, stack = ex.StackTrace });
            }
        }

        [HttpPost("{id}/delay-reason")]
        public async Task<IActionResult> SaveDelayReason(int id, [FromBody] DelayReasonDto dto)
        {
            var task = await _context.Tasks
                .Include(t => t.Column)
                .ThenInclude(c => c.Project)
                .ThenInclude(p => p.Owner)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null) return NotFound();

            task.DelayReason = dto.Reason;
            await _context.SaveChangesAsync();

            // 🔔 Notifier le créateur/assignant
            if (task.Column?.Project?.Owner != null)
            {
                var ownerId = task.Column.Project.Owner.Id;

                var notif = new Notification
                {
                    UserId = ownerId,
                    TaskItemId = task.Id,
                    ProjectId = task.ProjectId,
                    Message = $"⚠️ L’utilisateur {task.AssignedUser?.Username} a signalé un retard sur la tâche « {task.Title} » : {dto.Reason}",
                    Link = $"/projects/{task.ProjectId}/columns"
                };

                _context.Notifications.Add(notif);
                await _context.SaveChangesAsync();

                await _hubContext.Clients.User(ownerId.ToString())
                    .SendAsync("ReceiveNotification", notif.Message);
            }

            return Ok(new { message = "Cause du retard sauvegardée" });
        }









        [HttpPost("{id}/upload")]
        public async Task<IActionResult> UploadFile(int id, IFormFile file)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();

            if (file != null && file.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                task.FilePath = $"uploads/{fileName}";
                await _context.SaveChangesAsync();
            }

            return Ok(new { task.FilePath });
        }
        // POST: api/TaskItems/assign-task
        [HttpPost("assign-task")]
        public async Task<IActionResult> AssignTask(int taskId, int userId)
        {
            var task = _context.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task == null) return NotFound();

            task.AssignedUserId = userId;
            _context.SaveChanges();

            // 🔔 Notifier l’utilisateur assigné
            await _hubContext.Clients
                .User(userId.ToString())
                .SendAsync("ReceiveNotification", $"Vous avez une nouvelle tâche : {task.Title}");

            return Ok();
        }



        // DELETE: api/TaskItems/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTaskItem(int id)
        {
            var taskItem = await _context.Tasks
                .Include(t => t.Comments)
                .Include(t => t.Attachments)
                .Include(t => t.Notifications)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (taskItem == null)
                return NotFound();

            // Supprimer enfants
            _context.Comments.RemoveRange(taskItem.Comments);
            _context.Attachments.RemoveRange(taskItem.Attachments);
            _context.Notifications.RemoveRange(taskItem.Notifications);

            _context.Tasks.Remove(taskItem);
            await _context.SaveChangesAsync();

            return NoContent();
        }

    }
}
