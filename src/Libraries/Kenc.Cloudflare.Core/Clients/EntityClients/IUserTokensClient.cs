namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;

    /// <summary>
    /// Client for interacting with the API tokens of the current user.
    /// </summary>
    public interface IUserTokensClient
    {
        /// <summary>
        /// Creates a new user token.
        /// </summary>
        /// <param name="name">Name of token.</param>
        /// <param name="policies">Policies that apply to the new token.</param>
        /// <param name="notBefore">Optional datetime for when the token is valid from.</param>
        /// <param name="expiresOn">Optional datetime for when the token expires.</param>
        /// <param name="conditions">Conditions for the token.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The properties of the user token.</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown for errors returned from the API.</exception>
        Task<UserToken> CreateTokenAsync(string name, Policy[] policies, DateTimeOffset? notBefore, DateTimeOffset? expiresOn, UserTokenCondition? conditions = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Destroy a token
        /// </summary>
        /// <param name="id">Token identifier</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The id of the token that was destroyed.</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown for errors returned from the API.</exception>
        Task<IdResult> DeleteTokenAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get user token details.
        /// </summary>
        /// <param name="id">Token identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>User token properties</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown for errors returned from the API.</exception>
        Task<UserToken> GetUserToken(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a list of tokens registered under the current user.
        /// </summary>
        /// <param name="page">Page</param>
        /// <param name="perPage">Results per page.</param>
        /// <param name="direction">Sorting direction.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A readonly list of <see cref="UserToken"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown for errors returned from the API.</exception>
        Task<IReadOnlyList<UserToken>> ListTokensAsync(int page = 1, int perPage = 20, Direction direction = Direction.Asc, CancellationToken cancellationToken = default);

        /// <summary>
        /// Rolls the token secret.
        /// </summary>
        /// <param name="id">Token identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The new secret.</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown for errors returned from the API.</exception>
        Task<string> RollTokenAsync(string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifies a user token.
        /// </summary>
        /// <param name="token">Token to verify.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The status of the token.</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown for errors returned from the API.</exception>
        Task<TestUserTokenResult> VerifyTokenAsync(string token, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update a user token.
        /// Only specify the properties you wish to update.
        /// </summary>
        /// <param name="id">Token identifier.</param>
        /// <param name="expiresOn">New expires on.</param>
        /// <param name="notBefore">New not before.</param>
        /// <param name="name">New name</param>
        /// <param name="policies">New policies.</param>
        /// <param name="status">New status.</param>
        /// <param name="condition">New conditions.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The updated token.</returns>
        Task<UserToken> UpdateTokenAsync(string id, DateTimeOffset? expiresOn = null, DateTimeOffset? notBefore = null, string? name = null, Policy[]? policies = null, UserTokenStatus? status = null, UserTokenCondition? condition = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists all tokens of the current user, requesting further pages while the result is enumerated.
        /// </summary>
        /// <param name="direction">Sorting direction.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>All matching tokens of the current user.</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown while enumerating when an error is returned from the Cloudflare API.</exception>
        IAsyncEnumerable<UserToken> ListAllTokensAsync(Direction direction = Direction.Asc, CancellationToken cancellationToken = default);
    }
}
