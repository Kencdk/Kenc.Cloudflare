namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Payloads;

    /// <inheritdoc cref="IUserClient"/>
    public class UserClient : CloudflareEntityClient, IUserClient
    {
        public static readonly string EntityNameSingular = "user";

        private readonly Uri _baseUri;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserClient"/> class.
        /// </summary>
        /// <param name="httpClient">Client to use to send requests.</param>
        /// <param name="baseUri">Base URI of the API.</param>
        public UserClient(HttpClient httpClient, Uri baseUri) : this(new CloudflareTransport(httpClient), baseUri)
        {
        }

        internal UserClient(CloudflareTransport transport, Uri baseUri) : base(transport)
        {
            _baseUri = baseUri ?? throw new ArgumentNullException(nameof(baseUri));
            UserTokenClient = new UserTokensClient(transport, new Uri(baseUri, $"{EntityNameSingular}/"));
        }

        public UserTokensClient UserTokenClient { get; }

        IUserTokensClient IUserClient.UserTokenClient => UserTokenClient;

        public async Task<User> GetUserAsync(CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, EntityNameSingular);
            return await SendAsync<User>("User.Get", HttpMethod.Get, targetUri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<User> PatchUserAsync(string? firstName = null, string? lastName = null, string? telephone = null, string? country = null, string? zipcode = null, CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, EntityNameSingular);
            var payload = new UpdateUserPayload
            {
                FirstName = firstName,
                LastName = lastName,
                Telephone = telephone,
                Country = country,
                Zipcode = zipcode
            };

            return await SendAsync<UpdateUserPayload, User>("User.Patch", HttpMethod.Patch, targetUri, payload, cancellationToken).ConfigureAwait(false);
        }
    }
}
