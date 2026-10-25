using Kursora.Api.Common.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Api.Common.Extensions;

public static class HttpClientServiceCollectionExtensions
{
    public static IHttpClientBuilder AddKursoraConsulResolvingHandler(this IHttpClientBuilder builder)
    {
        builder.Services.AddTransient<ConsulResolvingHandler>();
        builder.AddHttpMessageHandler<ConsulResolvingHandler>();
        return builder;
    }
}
