using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace GestionProjet.Hubs
{
    public class NotificationHub : Hub
    {
        public override Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            Console.WriteLine($"✅ SignalR : utilisateur connecté → {userId}");
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.UserIdentifier;
            Console.WriteLine($"❌ SignalR : utilisateur déconnecté → {userId}");
            return base.OnDisconnectedAsync(exception);
        }

        public async Task SendNotification(string message)
        {
            await Clients.All.SendAsync("ReceiveNotification", message);
        }

        public async Task SendNotificationToUser(string userId, string message)
        {
            await Clients.User(userId).SendAsync("ReceiveNotification", message);
        }
        public async Task SendStructuredNotification(string userId, string message, string? link = null)
        {
            var payload = new
            {
                Message = message,
                Link = link,
                CreatedAt = DateTime.UtcNow
            };

            await Clients.User(userId).SendAsync("ReceiveNotification", payload);
        }

    }
}
