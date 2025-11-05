using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs
{
    /// <summary>
    /// A no-operation implementation of IHubContext for testing or scenarios where hub functionality is not needed.
    /// </summary>
    internal class NoopClientProxy : IClientProxy
    {
        /// <summary>
        /// Sends a message to the client. This implementation does nothing.
        /// </summary>
        /// <param name="method"></param>
        /// <param name="arg1"></param>
        /// <returns></returns>
        public Task SendAsync(string method, object? arg1)
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Sends a message to the client. This implementation does nothing.
        /// </summary>
        /// <param name="method"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        public Task SendAsync(string method, object?[] args)
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Sends a message to the client. This implementation does nothing.
        /// </summary>
        /// <param name="method"></param>
        /// <param name="args"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task SendCoreAsync(string method, object?[] args, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// A no-operation implementation of IHubClients for testing or scenarios where hub functionality is not needed.
    /// </summary>
    internal class NoopHubClients : IHubClients
    {
        /// <summary>
        /// A no-operation client proxy used for all client interactions.
        /// </summary>
        private readonly IClientProxy _proxy = new NoopClientProxy();

        /// <summary>
        /// The clients connected to the hub. This implementation provides no-op functionality.
        /// </summary>
        public IClientProxy All => _proxy;

        /// <summary>
        /// The clients connected to the hub, excluding specified connection IDs. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="excludedConnectionIds"></param>
        /// <returns></returns>
        public IClientProxy AllExcept(System.Collections.Generic.IReadOnlyList<string> excludedConnectionIds) => _proxy;

        /// <summary>
        /// Gets a client proxy for a specific connection ID. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="connectionId"></param>
        /// <returns></returns>
        public IClientProxy Client(string connectionId) => _proxy;

        /// <summary>
        /// Gets a client proxy for multiple connection IDs. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="connectionIds"></param>
        /// <returns></returns>
        public IClientProxy Clients(System.Collections.Generic.IReadOnlyList<string> connectionIds) => _proxy;

        /// <summary>
        /// Gets a client proxy for a specific group. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="groupName"></param>
        /// <returns></returns>
        public IClientProxy Group(string groupName) => _proxy;

        /// <summary>
        /// Gets a client proxy for a group excluding specified connection IDs. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="groupName"></param>
        /// <param name="excludedConnectionIds"></param>
        /// <returns></returns>
        public IClientProxy GroupExcept(string groupName, System.Collections.Generic.IReadOnlyList<string> excludedConnectionIds) => _proxy;

        /// <summary>
        /// Gets a client proxy for multiple groups. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="groupNames"></param>
        /// <returns></returns>
        public IClientProxy Groups(System.Collections.Generic.IReadOnlyList<string> groupNames) => _proxy;

        /// <summary>
        /// Gets a client proxy for a specific user. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public IClientProxy User(string userId) => _proxy;
        
        /// <summary>
        /// Gets a client proxy for multiple users. This implementation provides no-op functionality.
        /// </summary>
        /// <param name="userIds"></param>
        /// <returns></returns>
        public IClientProxy Users(System.Collections.Generic.IReadOnlyList<string> userIds) => _proxy;
    }

    /// <summary>
    /// A no-operation implementation of IGroupManager for testing or scenarios where group management is not needed.
    /// </summary>
    internal class NoopGroupManager : IGroupManager
    {
        /// <summary>
        /// Adds a connection to a group. This implementation does nothing.
        /// </summary>
        /// <param name="connectionId"></param>
        /// <param name="groupName"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task AddToGroupAsync(string connectionId, string groupName, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Removes a connection from a group. This implementation does nothing.
        /// </summary>
        /// <param name="connectionId"></param>
        /// <param name="groupName"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task RemoveFromGroupAsync(string connectionId, string groupName, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// A no-operation implementation of IHubContext for testing or scenarios where hub functionality is not needed.
    /// </summary>
    /// <typeparam name="THub"></typeparam>
    public class NoopHubContext<THub> : IHubContext<THub> where THub : Hub
    {
        /// <summary>
        /// The clients connected to the hub. This implementation provides no-op functionality.
        /// </summary>
        private readonly IHubClients _clients = new NoopHubClients();

        /// <summary>
        /// The group manager for the hub. This implementation provides no-op functionality.
        /// </summary>
        private readonly IGroupManager _groups = new NoopGroupManager();

        /// <summary>
        /// The clients connected to the hub. This implementation provides no-op functionality.
        /// </summary>
        public IHubClients Clients => _clients;

        /// <summary>
        /// The group manager for the hub. This implementation provides no-op functionality.
        /// </summary>
        public IGroupManager Groups => _groups;
    }
}
