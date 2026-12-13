using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.ValueTask;
using Soenneker.Cohere.HttpClients.Abstract;
using Soenneker.Cohere.OpenApiClientUtil.Abstract;
using Soenneker.Cohere.OpenApiClient;
using Soenneker.Kiota.GenericAuthenticationProvider;
using Soenneker.Utils.AsyncSingleton;

namespace Soenneker.Cohere.OpenApiClientUtil;

/// <inheritdoc cref="ICohereOpenApiClientUtil" />
public sealed class CohereOpenApiClientUtil : ICohereOpenApiClientUtil
{
    private readonly AsyncSingleton<CohereOpenApiClient> _client;

    public CohereOpenApiClientUtil(ICohereOpenApiHttpClient httpClientUtil, IConfiguration configuration)
    {
        _client = new AsyncSingleton<CohereOpenApiClient>((httpClientUtil, configuration), static async (state, token) =>
        {
            var (clientProvider, config) = ((ICohereOpenApiHttpClient, IConfiguration))state;
            HttpClient httpClient = await clientProvider.Get(token).NoSync();

            var apiKey = config.GetStringStrict("Cohere:ApiKey");
            string authHeaderName = config["Cohere:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = config["Cohere:AuthHeaderValueTemplate"] ?? "Bearer {token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            var requestAdapter = new HttpClientRequestAdapter(
                new GenericAuthenticationProvider(headerName: authHeaderName, headerValue: authHeaderValue),
                httpClient: httpClient);

            return new CohereOpenApiClient(requestAdapter);
        });
    }

    public ValueTask<CohereOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
