namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Helpers;
    using Kenc.Cloudflare.Core.Payloads;

    /// <summary>
    /// Class for interacting with UserTokens API.
    /// </summary>
    public class UserTokensClient : CloudflareEntityClient, IUserTokensClient
    {
        public static readonly string EntityNamePlural = "tokens";

        private const int ListAllPageSize = 50;

        private readonly Uri _baseUri;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserTokensClient"/> class.
        /// </summary>
        /// <param name="httpClient">Client to use to send requests.</param>
        /// <param name="baseUri">Base URI of the API.</param>
        public UserTokensClient(HttpClient httpClient, Uri baseUri) : this(new CloudflareTransport(httpClient), baseUri)
        {
        }

        internal UserTokensClient(CloudflareTransport transport, Uri baseUri) : base(transport)
        {
            _baseUri = baseUri ?? throw new ArgumentNullException(nameof(baseUri));
        }

        public async Task<UserToken> CreateTokenAsync(string name, Policy[] policies, DateTimeOffset? notBefore, DateTimeOffset? expiresOn, UserTokenCondition? conditions = null, CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, $"{EntityNamePlural}");

            var userToken = new UserToken
            {
                Name = name,
                Policies = policies,
                NotBefore = notBefore,
                ExpiresOn = expiresOn,
                Condition = conditions,
            };

            return await SendAsync<UserToken, UserToken>("UserTokens.Create", HttpMethod.Post, targetUri, userToken, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IdResult> DeleteTokenAsync(string id, CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(id)}");
            return await SendAsync<IdResult>("UserTokens.Delete", HttpMethod.Delete, targetUri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<UserToken> GetUserToken(string id, CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(id)}");
            return await SendAsync<UserToken>("UserTokens.Get", HttpMethod.Get, targetUri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<UserToken>> ListTokensAsync(int page = 1, int perPage = 20, Direction direction = Direction.Asc, CancellationToken cancellationToken = default)
        {
            var uri = CreateListUri(page, perPage, direction);
            return await SendAsync<EntityList<UserToken>>("UserTokens.List", HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
        }

        public IAsyncEnumerable<UserToken> ListAllTokensAsync(Direction direction = Direction.Asc, CancellationToken cancellationToken = default)
        {
            return ListAllAsync<UserToken>("UserTokens.List", page => CreateListUri(page, ListAllPageSize, direction), ListAllPageSize, cancellationToken);
        }

        private Uri CreateListUri(int page, int perPage, Direction direction)
        {
            return new Uri(_baseUri, $"{EntityNamePlural}?page={page}&per_page={perPage}&direction={direction.ConvertToString()}");
        }

        public async Task<string> RollTokenAsync(string id, CancellationToken cancellationToken = default)
        {
            var uri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(id)}/value");
            return await SendAsync<string>("UserTokens.Roll", HttpMethod.Put, uri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<TestUserTokenResult> VerifyTokenAsync(string token, CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, $"{EntityNamePlural}/verify");
            using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, targetUri);
            httpRequestMessage.Headers.TryAddWithoutValidation("Authorization", $"Bearer {token}");
            return await SendAsync<TestUserTokenResult>("UserTokens.Verify", httpRequestMessage, cancellationToken).ConfigureAwait(false);
        }

        public async Task<UserToken> UpdateTokenAsync(string id, DateTimeOffset? expiresOn = null, DateTimeOffset? notBefore = null, string? name = null, Policy[]? policies = null, UserTokenStatus? status = null, UserTokenCondition? condition = null, CancellationToken cancellationToken = default)
        {
            var payload = new UpdateUserTokenPayload
            {
                Name = name,
                Status = status,
                ExpiresOn = expiresOn,
                NotBefore = notBefore,
                Condition = condition,
                Policies = policies,
            };

            var targetUri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(id)}");
            return await SendAsync<UpdateUserTokenPayload, UserToken>("UserTokens.Update", HttpMethod.Put, targetUri, payload, cancellationToken).ConfigureAwait(false);
        }
    }
}
