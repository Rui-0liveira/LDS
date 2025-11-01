using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    // Minimal no-op implementations to allow creating a hub context in tests or simple constructions
    internal class NoopClientProxy : IClientProxy
    {
        public Task SendAsync(string method, object? arg1)
        {
            return Task.CompletedTask;
        }

        public Task SendAsync(string method, object?[] args)
        {
            return Task.CompletedTask;
        }

        public Task SendCoreAsync(string method, object?[] args, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    internal class NoopHubClients : IHubClients
    {
        private readonly IClientProxy _proxy = new NoopClientProxy();
        public IClientProxy All => _proxy;
        public IClientProxy AllExcept(System.Collections.Generic.IReadOnlyList<string> excludedConnectionIds) => _proxy;
        public IClientProxy Client(string connectionId) => _proxy;
        public IClientProxy Clients(System.Collections.Generic.IReadOnlyList<string> connectionIds) => _proxy;
        public IClientProxy Group(string groupName) => _proxy;
        public IClientProxy GroupExcept(string groupName, System.Collections.Generic.IReadOnlyList<string> excludedConnectionIds) => _proxy;
        public IClientProxy Groups(System.Collections.Generic.IReadOnlyList<string> groupNames) => _proxy;
        public IClientProxy User(string userId) => _proxy;
        public IClientProxy Users(System.Collections.Generic.IReadOnlyList<string> userIds) => _proxy;
    }

    internal class NoopGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(string connectionId, string groupName, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    public class NoopHubContext<THub> : IHubContext<THub> where THub : Hub
    {
        private readonly IHubClients _clients = new NoopHubClients();
        private readonly IGroupManager _groups = new NoopGroupManager();

        public IHubClients Clients => _clients;

        public IGroupManager Groups => _groups;
    }
}
