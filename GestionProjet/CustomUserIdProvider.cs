namespace GestionProjet;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

public class CustomUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        // Utilise le claim "nameid" du JWT → c’est ton User.Id
        return connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}

