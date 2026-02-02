using Microsoft.AspNetCore.SignalR;
using GestionProjet.Entities;
using System.Threading.Tasks;

namespace GestionProjet.Hubs
{
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _notificationHub;

        public ChatHub(ApplicationDbContext context, IHubContext<NotificationHub> notificationHub)
        {
            _context = context;
            _notificationHub = notificationHub;
        }

        public async Task SendMessage(int senderId, int receiverId, string message)
        {
            var sender = await _context.Users.FindAsync(senderId);
            if (sender == null) return;

            var chatMessage = new ChatMessage
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                Content = message,
                SentAt = DateTime.UtcNow
            };

            _context.ChatMessages.Add(chatMessage);
            await _context.SaveChangesAsync();

            var payload = new
            {
                chatMessage.Id,
                chatMessage.SenderId,
                chatMessage.ReceiverId,
                chatMessage.Content,
                chatMessage.SentAt,
                senderName = sender.Username
            };

            // ✅ Envoi uniquement aux deux concernés
            await Clients.User(receiverId.ToString()).SendAsync("ReceiveMessage", payload);
            await Clients.User(senderId.ToString()).SendAsync("ReceiveMessage", payload);

            // ✅ Envoi d'une notification uniquement au destinataire
            await _notificationHub.Clients.User(receiverId.ToString()).SendAsync("ReceiveNotification", new
            {
                id = Guid.NewGuid(),
                senderName = sender.Username,
                message = $"💬 Nouveau message de {sender.Username}",
                link = "/chat",
                createdAt = DateTime.UtcNow,
                isRead = false
            });
        }
    }
}
