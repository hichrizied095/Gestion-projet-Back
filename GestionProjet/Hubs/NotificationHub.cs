using Microsoft.AspNetCore.SignalR;
using System;
using System.Threading.Tasks;

namespace GestionProjet.Hubs
{
    public class NotificationHub : Hub
    {
        public override Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            Console.WriteLine($"✅ NotificationHub connecté → {userId}");
            Console.WriteLine($"🔗 User connected: {Context.UserIdentifier} ({Context.ConnectionId})");
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.UserIdentifier;
            Console.WriteLine($"❌ NotificationHub déconnecté → {userId}");
            return base.OnDisconnectedAsync(exception);
        }

        // ❌ Plus de Clients.All ici
        public async Task SendNotificationToUser(string userId, string message)
        {
            await Clients.User(userId).SendAsync("ReceiveNotification", new
            {
                id = Guid.NewGuid(),
                message = message,
                createdAt = DateTime.UtcNow,
                isRead = false
            });
        }

        public async Task SendStructuredNotification(string userId, string message, string? link = null)
        {
            var payload = new
            {
                id = Guid.NewGuid(),
                message,
                link,
                createdAt = DateTime.UtcNow,
                isRead = false
            };
            await Clients.User(userId).SendAsync("ReceiveNotification", payload);
        }
    }
}
