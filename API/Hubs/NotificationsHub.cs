using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// Hub for managing notifications to connected clients.
    /// </summary>  
    public class NotificationsHub : Hub
    {
        /// <summary>
        /// Handles a new client connection to the hub.
        /// </summary>
        /// <returns></returns>
        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"Cliente ligado: {Context.ConnectionId}");
            await base.OnConnectedAsync();
        }

        /// <summary>
        /// Handles a client disconnection from the hub.
        /// </summary>
        /// <param name="exception"></param>
        /// <returns></returns>
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"Cliente desligado: {Context.ConnectionId}");
            await base.OnDisconnectedAsync(exception);
        }
    }
}
