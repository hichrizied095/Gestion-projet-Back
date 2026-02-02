using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

public class CustomUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        // ✅ Récupère uniquement depuis le token JWT
        return connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
