namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Entities;

    /// <summary>
    /// Client for interacting with the current user.
    /// </summary>
    public interface IUserClient
    {
        /// <summary>
        /// Gets a client for interacting with the API tokens of the current user.
        /// </summary>
        IUserTokensClient UserTokenClient { get; }

        /// <summary>
        /// Gets the current user.
        /// </summary>
        Task<User> GetUserAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the current user. Only non-null values are updated.
        /// </summary>
        Task<User> PatchUserAsync(string? firstName = null, string? lastName = null, string? telephone = null, string? country = null, string? zipcode = null, CancellationToken cancellationToken = default);
    }
}
