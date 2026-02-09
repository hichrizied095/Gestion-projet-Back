using GestionProjet.Dto;
using GestionProjet.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GestionProjet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // GET: api/Users - Liste tous les utilisateurs
        // ==========================================
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
        {
            var users = await _context.Users
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    Role = u.Role,
                    IsApproved = u.IsApproved,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    ProfilePicture = u.ProfilePicture,
                    Department = u.Department,
                    JobTitle = u.JobTitle,
                    Bio = u.Bio,
                    CreatedAt = u.CreatedAt,
                    LastLoginDate = u.LastLoginDate,
                    TotalTasksCompleted = u.TotalTasksCompleted,
                    TotalProjectsCreated = u.TotalProjectsCreated,
                    PreferredLanguage = u.PreferredLanguage,
                    Theme = u.Theme,
                    EmailNotifications = u.EmailNotifications,
                    PushNotifications = u.PushNotifications,
                    IsActive = u.IsActive
                })
                .ToListAsync();

            return Ok(users);
        }

        // ==========================================
        // GET: api/Users/{id} - Profil utilisateur par ID
        // ==========================================
        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound(new { error = "Utilisateur introuvable" });

            var userDto = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role,
                IsApproved = user.IsApproved,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                ProfilePicture = user.ProfilePicture,
                Department = user.Department,
                JobTitle = user.JobTitle,
                Bio = user.Bio,
                CreatedAt = user.CreatedAt,
                LastLoginDate = user.LastLoginDate,
                TotalTasksCompleted = user.TotalTasksCompleted,
                TotalProjectsCreated = user.TotalProjectsCreated,
                PreferredLanguage = user.PreferredLanguage,
                Theme = user.Theme,
                EmailNotifications = user.EmailNotifications,
                PushNotifications = user.PushNotifications,
                IsActive = user.IsActive
            };

            return Ok(userDto);
        }

        // ==========================================
        // GET: api/Users/email/{email} - Recherche par email
        // ==========================================
        [HttpGet("email/{email}")]
        public async Task<ActionResult<UserDto>> GetUserByEmail(string email)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return NotFound(new { error = "Utilisateur introuvable" });

            var userDto = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role,
                IsApproved = user.IsApproved,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                ProfilePicture = user.ProfilePicture,
                Department = user.Department,
                JobTitle = user.JobTitle,
                Bio = user.Bio,
                CreatedAt = user.CreatedAt,
                LastLoginDate = user.LastLoginDate,
                TotalTasksCompleted = user.TotalTasksCompleted,
                TotalProjectsCreated = user.TotalProjectsCreated,
                PreferredLanguage = user.PreferredLanguage,
                Theme = user.Theme,
                EmailNotifications = user.EmailNotifications,
                PushNotifications = user.PushNotifications,
                IsActive = user.IsActive
            };

            return Ok(userDto);
        }

        // ==========================================
        // PUT: api/Users/{id}/profile - Mise à jour du profil
        // ==========================================
        [HttpPut("{id}/profile")]
        public async Task<IActionResult> UpdateProfile(int id, UpdateProfileDto dto)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound(new { error = "Utilisateur introuvable" });

                // Validation de l'email si fourni
                if (!string.IsNullOrEmpty(dto.Email))
                {
                    // Vérifier format email
                    if (!Regex.IsMatch(dto.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    {
                        return BadRequest(new { error = "Format d'email invalide" });
                    }

                    // Vérifier si l'email existe déjà (sauf pour l'utilisateur actuel)
                    var existingUser = await _context.Users
                        .FirstOrDefaultAsync(u => u.Email == dto.Email && u.Id != id);

                    if (existingUser != null)
                    {
                        return BadRequest(new { error = "Cet email est déjà utilisé par un autre utilisateur" });
                    }

                    user.Email = dto.Email;
                }

                // Validation du téléphone si fourni
                if (!string.IsNullOrEmpty(dto.PhoneNumber))
                {
                    if (!Regex.IsMatch(dto.PhoneNumber, @"^\+?\d{8,15}$"))
                    {
                        return BadRequest(new { error = "Numéro de téléphone invalide (8-15 chiffres)" });
                    }
                    user.PhoneNumber = dto.PhoneNumber;
                }

                // Mise à jour des autres champs
                if (dto.ProfilePicture != null) user.ProfilePicture = dto.ProfilePicture;
                if (dto.Department != null) user.Department = dto.Department;
                if (dto.JobTitle != null) user.JobTitle = dto.JobTitle;
                if (dto.Bio != null) user.Bio = dto.Bio;

                // Mise à jour des préférences
                if (dto.PreferredLanguage != null)
                {
                    if (dto.PreferredLanguage != "fr" && dto.PreferredLanguage != "en" && dto.PreferredLanguage != "ar")
                    {
                        return BadRequest(new { error = "Langue non supportée (fr, en, ar)" });
                    }
                    user.PreferredLanguage = dto.PreferredLanguage;
                }

                if (dto.Theme != null)
                {
                    if (dto.Theme != "light" && dto.Theme != "dark")
                    {
                        return BadRequest(new { error = "Thème non supporté (light, dark)" });
                    }
                    user.Theme = dto.Theme;
                }

                if (dto.EmailNotifications.HasValue) user.EmailNotifications = dto.EmailNotifications.Value;
                if (dto.PushNotifications.HasValue) user.PushNotifications = dto.PushNotifications.Value;

                // Mettre à jour la date de modification
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Profil mis à jour avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de la mise à jour du profil",
                    details = ex.Message
                });
            }
        }

        // ==========================================
        // GET: api/Users/{id}/stats - Statistiques utilisateur
        // ==========================================
        [HttpGet("{id}/stats")]
        public async Task<ActionResult<UserStatsDto>> GetUserStats(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { error = "Utilisateur introuvable" });

            var daysSinceCreation = (DateTime.UtcNow - user.CreatedAt).Days;
            if (daysSinceCreation == 0) daysSinceCreation = 1; // Éviter division par zéro

            var stats = new UserStatsDto
            {
                UserId = user.Id,
                Username = user.Username,
                TotalTasksCompleted = user.TotalTasksCompleted,
                TotalProjectsCreated = user.TotalProjectsCreated,
                LastLoginDate = user.LastLoginDate,
                CreatedAt = user.CreatedAt,
                DaysSinceCreation = daysSinceCreation,
                TasksPerDay = Math.Round((double)user.TotalTasksCompleted / daysSinceCreation, 2)
            };

            return Ok(stats);
        }

        // ==========================================
        // POST: api/Users/{id}/increment-tasks
        // ==========================================
        [HttpPost("{id}/increment-tasks")]
        public async Task<IActionResult> IncrementTasksCompleted(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { error = "Utilisateur introuvable" });

            user.TotalTasksCompleted++;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Compteur incrémenté", total = user.TotalTasksCompleted });
        }

        // ==========================================
        // POST: api/Users/{id}/increment-projects
        // ==========================================
        [HttpPost("{id}/increment-projects")]
        public async Task<IActionResult> IncrementProjectsCreated(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { error = "Utilisateur introuvable" });

            user.TotalProjectsCreated++;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Compteur incrémenté", total = user.TotalProjectsCreated });
        }

        // ==========================================
        // APPROUVER UN UTILISATEUR
        // ==========================================
        [HttpPut("approve/{id}")]
        public async Task<IActionResult> ApproveUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound("Utilisateur introuvable");

            user.IsApproved = true;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Utilisateur approuvé" });
        }

        // ==========================================
        // REJETER UN UTILISATEUR
        // ==========================================
        [HttpDelete("reject/{id}")]
        public async Task<IActionResult> RejectUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound("Utilisateur introuvable");

            if (user.IsApproved)
                return BadRequest("Impossible de rejeter un utilisateur déjà approuvé.");

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Utilisateur rejeté et supprimé" });
        }

        // ==========================================
        // PUT: Update user (Admin)
        // ==========================================
        [HttpPut("{id}")]
        public async Task<IActionResult> PutUser(int id, UserDto userDto)
        {
            if (id != userDto.Id)
                return BadRequest(new { error = "ID incohérent" });

            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound(new { error = "Utilisateur introuvable" });

            user.Username = userDto.Username;
            user.Role = userDto.Role;
            user.IsApproved = userDto.IsApproved;
            user.IsActive = userDto.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Utilisateur mis à jour" });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Users.Any(e => e.Id == id))
                    return NotFound();
                else throw;
            }
        }

        // ==========================================
        // PUT: api/Users/{id}/activate
        // ==========================================
        [HttpPut("{id}/activate")]
        public async Task<IActionResult> ActivateUser(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound(new { error = "Utilisateur introuvable" });

                user.IsActive = true;
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Compte activé avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de l'activation",
                    details = ex.Message
                });
            }
        }

        // ==========================================
        // PUT: api/Users/{id}/deactivate
        // ==========================================
        [HttpPut("{id}/deactivate")]
        public async Task<IActionResult> DeactivateUser(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound(new { error = "Utilisateur introuvable" });

                user.IsActive = false;
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Compte désactivé avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de la désactivation",
                    details = ex.Message
                });
            }
        }

        // ==========================================
        // DELETE: Supprimer utilisateur
        // ==========================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound(new { error = "Utilisateur introuvable" });

                var ownedProjects = await _context.Projects
                    .Where(p => p.OwnerId == id)
                    .ToListAsync();

                if (ownedProjects.Any())
                {
                    var firstAdmin = await _context.Users
                        .Where(u => u.Role == "Admin" && u.Id != id && u.IsApproved)
                        .FirstOrDefaultAsync();

                    if (firstAdmin != null)
                    {
                        foreach (var project in ownedProjects)
                        {
                            project.OwnerId = firstAdmin.Id;
                        }
                    }
                    else
                    {
                        return BadRequest(new
                        {
                            error = "Impossible de supprimer",
                            message = $"Utilisateur possède {ownedProjects.Count} projet(s)"
                        });
                    }
                }

                var assignedTasks = await _context.Tasks.Where(t => t.AssignedUserId == id).ToListAsync();
                foreach (var task in assignedTasks) { task.AssignedUserId = null; }

                var notifications = await _context.Notifications.Where(n => n.UserId == id).ToListAsync();
                if (notifications.Any()) _context.Notifications.RemoveRange(notifications);

                var meetingAttendees = await _context.MeetingAttendees.Where(ma => ma.UserId == id).ToListAsync();
                if (meetingAttendees.Any()) _context.MeetingAttendees.RemoveRange(meetingAttendees);

                var messages = await _context.Messages.Where(m => m.SenderId == id || m.ReceiverId == id).ToListAsync();
                if (messages.Any()) _context.Messages.RemoveRange(messages);

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Utilisateur supprimé" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur suppression", message = ex.Message });
            }
        }
    }
}