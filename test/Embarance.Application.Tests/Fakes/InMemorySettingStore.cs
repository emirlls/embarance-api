using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Tenancy;
using Volo.Abp.Settings;

namespace Embarance.Fakes;

/// <summary>Global setting values in memory, written the way the platform writes them.</summary>
public class InMemorySettingStore : ISettingStore, IGlobalSettingWriter
{
    private readonly ConcurrentDictionary<string, string?> _global = new();

    public Task SetGlobalAsync(string name, string? value)
    {
        _global[name] = value;
        return Task.CompletedTask;
    }

    public Task<string?> GetOrNullAsync(string name, string? providerName, string? providerKey)
        => Task.FromResult(providerName == GlobalSettingValueProvider.ProviderName ? _global.GetValueOrDefault(name) : null);

    public async Task<List<SettingValue>> GetAllAsync(string[] names, string? providerName, string? providerKey)
    {
        var values = new List<SettingValue>();
        foreach (var name in names)
        {
            values.Add(new SettingValue(name, await GetOrNullAsync(name, providerName, providerKey)));
        }

        return values.ToList();
    }
}
