using GestionProjet.Dto;
using GestionProjet.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GestionProjet.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        // ==========================================
        // POST: api/Auth/register - Inscription avec nouveaux champs
        // ==========================================
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            try
            {
                string username = dto.Username.ToLower().Trim();

                // Validation username
                if (string.IsNullOrWhiteSpace(username))
                    return BadRequest(new { error = "Le nom d'utilisateur est requis" });

                if (username.Length < 3)
                    return BadRequest(new { error = "Le nom d'utilisateur doit contenir au moins 3 caractères" });

                // Vérifier si le username existe déjà
                if (await _context.Users.AnyAsync(u => u.Username == username))
                    return BadRequest(new { error = "Nom d'utilisateur déjà utilisé" });

                // ✅ Validation email si fourni
                if (!string.IsNullOrEmpty(dto.Email))
                {
                    dto.Email = dto.Email.ToLower().Trim();

                    if (!Regex.IsMatch(dto.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    {
                        return BadRequest(new { error = "Format d'email invalide" });
                    }

                    // Vérifier si l'email existe déjà
                    if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                    {
                        return BadRequest(new { error = "Cet email est déjà utilisé" });
                    }
                }

                // ✅ Validation téléphone si fourni
                if (!string.IsNullOrEmpty(dto.PhoneNumber))
                {
                    if (!Regex.IsMatch(dto.PhoneNumber, @"^\+?\d{8,15}$"))
                    {
                        return BadRequest(new { error = "Numéro de téléphone invalide (8-15 chiffres)" });
                    }
                }

                // Validation password
                if (string.IsNullOrWhiteSpace(dto.Password))
                    return BadRequest(new { error = "Le mot de passe est requis" });

                if (dto.Password.Length < 6)
                    return BadRequest(new { error = "Le mot de passe doit contenir au moins 6 caractères" });

                // Validation rôle
                if (string.IsNullOrEmpty(dto.Role))
                    dto.Role = "Member";

                if (dto.Role != "Admin" && dto.Role != "Manager" && dto.Role != "Member")
                    return BadRequest(new { error = "Rôle invalide (Admin, Manager, Member)" });

                // Hachage du mot de passe
                CreatePasswordHash(dto.Password, out byte[] hash, out byte[] salt);

                // ✅ Création de l'utilisateur avec TOUS les nouveaux champs
                var user = new User
                {
                    Username = username,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    Role = dto.Role,
                    IsApproved = false,  // En attente d'approbation
                    ProfilePicture = dto.ProfilePicture,
                    // ✅ NOUVEAUX CHAMPS
                    Email = dto.Email,
                    PhoneNumber = dto.PhoneNumber,
                    Department = dto.Department,
                    JobTitle = dto.JobTitle,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    PreferredLanguage = "fr",
                    Theme = "light",
                    EmailNotifications = true,
                    PushNotifications = true,
                    TotalTasksCompleted = 0,
                    TotalProjectsCreated = 0
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Inscription réussie. En attente d'approbation par l'administrateur.",
                    userId = user.Id,
                    username = user.Username,
                    email = user.Email,
                    role = user.Role
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de l'inscription",
                    details = ex.Message
                });
            }
        }

        // ==========================================
        // POST: api/Auth/login - Connexion par EMAIL OU USERNAME
        // ==========================================
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.Username))
                    return BadRequest(new { error = "Email ou nom d'utilisateur requis" });

                if (string.IsNullOrWhiteSpace(dto.Password))
                    return BadRequest(new { error = "Mot de passe requis" });

                string input = dto.Username.ToLower().Trim();

                // ✅ RECHERCHE PAR EMAIL OU USERNAME
                User? user = null;

                // Vérifier si c'est un email (contient @)
                if (input.Contains("@"))
                {
                    user = await _context.Users.FirstOrDefaultAsync(u => u.Email == input);
                }
                else
                {
                    user = await _context.Users.FirstOrDefaultAsync(u => u.Username == input);
                }

                if (user == null)
                    return Unauthorized(new { error = "Email/nom d'utilisateur ou mot de passe invalide" });

                // Vérifier le mot de passe
                if (!VerifyPasswordHash(dto.Password, user.PasswordHash, user.PasswordSalt))
                    return Unauthorized(new { error = "Email/nom d'utilisateur ou mot de passe invalide" });

                // ✅ Vérifier si le compte est actif
                if (!user.IsActive)
                    return Unauthorized(new { error = "Votre compte a été désactivé. Contactez l'administrateur." });

                // Vérifier si le compte est approuvé
                if (!user.IsApproved)
                    return Unauthorized(new { error = "Votre compte n'est pas encore approuvé par l'administrateur." });

                // ✅ Mettre à jour LastLoginDate
                user.LastLoginDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                // Générer le token JWT
                string token = CreateToken(user);

                return Ok(new
                {
                    token = token,
                    userId = user.Id,
                    username = user.Username,
                    role = user.Role,
                    email = user.Email,
                    //ProfilePicture = dto.ProfilePicture,
                    profilePicture = user.ProfilePicture,
                    theme = user.Theme,
                    preferredLanguage = user.PreferredLanguage,
                    department = user.Department,
                    jobTitle = user.JobTitle
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Erreur lors de la connexion",
                    details = ex.Message
                });
            }
        }

        // ==========================================
        // POST: api/Auth/change-password - Changement de mot de passe
        // ==========================================
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            try
            {
                var user = await _context.Users.FindAsync(dto.UserId);
                if (user == null)
                    return NotFound(new { error = "Utilisateur introuvable" });

                // Vérifier le mot de passe actuel
                if (!VerifyPasswordHash(dto.CurrentPassword, user.PasswordHash, user.PasswordSalt))
                    return BadRequest(new { error = "Mot de passe actuel incorrect" });

                // Validation du nouveau mot de passe
                if (string.IsNullOrWhiteSpace(dto.NewPassword))
                    return BadRequest(new { error = "Le nouveau mot de passe est requis" });

                if (dto.NewPassword.Length < 6)
                    return BadRequest(new { error = "Le nouveau mot de passe doit contenir au moins 6 caractères" });

                if (dto.NewPassword == dto.CurrentPassword)
                    return BadRequest(new { error = "Le nouveau mot de passe doit être différent de l'ancien" });

                // Créer le nouveau hash
                CreatePasswordHash(dto.NewPassword, out byte[] passwordHash, out byte[] passwordSalt);
                user.PasswordHash = passwordHash;
                user.PasswordSalt = passwordSalt;
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Mot de passe changé avec succès" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Erreur lors du changement de mot de passe", details = ex.Message });
            }
        }

        // ==========================================
        // MÉTHODES PRIVÉES
        // ==========================================

        private void CreatePasswordHash(string password, out byte[] hash, out byte[] salt)
        {
            using var hmac = new HMACSHA512();
            salt = hmac.Key;
            hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        }

        private bool VerifyPasswordHash(string password, byte[] hash, byte[] storedSalt)
        {
            if (hash == null || storedSalt == null)
                return false;

            using var hmac = new HMACSHA512(storedSalt);
            var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            return computedHash.SequenceEqual(hash);
        }

        private string CreateToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };

            // ✅ Ajouter l'email dans le token si disponible
            if (!string.IsNullOrEmpty(user.Email))
            {
                claims.Add(new Claim(ClaimTypes.Email, user.Email));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddDays(double.Parse(_config["Jwt:ExpireDays"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}