using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    public class NotificationsHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"✅ Cliente ligado: {Context.ConnectionId}");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"❌ Cliente desligado: {Context.ConnectionId}");
            await base.OnDisconnectedAsync(exception);
        }
    }
}
