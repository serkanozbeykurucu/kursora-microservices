using Microsoft.Extensions.Configuration;

namespace Kursora.Api.Common.Configuration;

public class ConsulKeyValueConfigurationSource : IConfigurationSource
{
    public required string ConsulAddress { get; init; }

    public required string Key { get; init; }

    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(5);

    public bool Optional { get; init; } = true;

    public IConfigurationProvider Build(IConfigurationBuilder builder)
    {
        return new ConsulKeyValueConfigurationProvider(this);
    }
}
