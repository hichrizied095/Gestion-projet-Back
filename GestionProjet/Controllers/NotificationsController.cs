using GestionProjet.Entities;
using GestionProjet.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GestionProjet.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationsController(ApplicationDbContext context, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // ✅ GET all notifications
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Notification>>> GetAll()
        {
            return await _context.Notifications
                .Include(n => n.TaskItem)
                .Include(n => n.Project)
                .Include(n => n.User)
                .ToListAsync();
        }

        // ✅ GET notification by Id
        [HttpGet("{id}")]
        public async Task<ActionResult<Notification>> GetById(int id)
        {
            var notification = await _context.Notifications
                .Include(n => n.TaskItem)
                .Include(n => n.Project)
                .Include(n => n.User)
                .FirstOrDefaultAsync(n => n.Id == id);

            if (notification == null)
                return NotFound();

            return notification;
        }

        // ✅ GET notifications by UserId (non lues en priorité)
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetByUserId(int userId)
        {
            return await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        // ✅ POST → Create + push via SignalR
        [HttpPost]
        public async Task<ActionResult<Notification>> Post(Notification notification)
        {
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // 🔔 Push en temps réel via SignalR
            await _hubContext.Clients
                .User(notification.UserId.ToString())
                .SendAsync("ReceiveNotification", new
                {
                    notification.Id,
                    notification.Message,
                    notification.Link,
                    notification.IsRead,
                    notification.CreatedAt
                });

            return CreatedAtAction(nameof(GetById), new { id = notification.Id }, notification);
        }

        // ✅ PUT → Marquer comme lu ou mise à jour complète
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, Notification updated)
        {
            if (id != updated.Id) return BadRequest();

            var notif = await _context.Notifications.FindAsync(id);
            if (notif == null) return NotFound();

            notif.Message = updated.Message;
            notif.Link = updated.Link;
            notif.IsRead = updated.IsRead;
            notif.ProjectId = updated.ProjectId;
            notif.TaskItemId = updated.TaskItemId;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ✅ PATCH → marquer comme lue
        [HttpPatch("{id}/mark-read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notif = await _context.Notifications.FindAsync(id);
            if (notif == null) return NotFound();

            notif.IsRead = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ✅ DELETE
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var notif = await _context.Notifications.FindAsync(id);
            if (notif == null) return NotFound();

            _context.Notifications.Remove(notif);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
