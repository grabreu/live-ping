using System.Collections.Concurrent;
using Amazon.SimpleSystemsManagement;
using LivePing.Common.Secrets;

namespace LivePing.Bot.Secrets;

public sealed class SsmSecretStore(IAmazonSimpleSystemsManagement ssm) : ISecretStore
{
    private readonly ConcurrentDictionary<string, string> _cache = new();

    public async Task<string> GetAsync(string name)
    {
        if (_cache.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var response = await ssm.GetParameterAsync(new()
        {
            Name = name,
            WithDecryption = true
        });

        return _cache[name] = response.Parameter.Value;
    }
}
