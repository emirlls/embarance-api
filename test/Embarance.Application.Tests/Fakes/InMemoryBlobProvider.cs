using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using Volo.Abp.BlobStoring;
using Volo.Abp.DependencyInjection;

namespace Embarance.Fakes;

/// <summary>Stands in for the file system document storage in tests.</summary>
public class InMemoryBlobProvider : BlobProviderBase, ISingletonDependency
{
    private readonly ConcurrentDictionary<string, byte[]> _blobs = new();

    public int Count => _blobs.Count;

    public override async Task SaveAsync(BlobProviderSaveArgs args)
    {
        var key = GetKey(args);
        if (!args.OverrideExisting && _blobs.ContainsKey(key))
        {
            throw new BlobAlreadyExistsException($"Blob '{args.BlobName}' already exists.");
        }

        _blobs[key] = await args.BlobStream.GetAllBytesAsync(args.CancellationToken);
    }

    public override Task<bool> DeleteAsync(BlobProviderDeleteArgs args) => Task.FromResult(_blobs.TryRemove(GetKey(args), out _));

    public override Task<bool> ExistsAsync(BlobProviderExistsArgs args) => Task.FromResult(_blobs.ContainsKey(GetKey(args)));

    public override Task<Stream?> GetOrNullAsync(BlobProviderGetArgs args)
        => Task.FromResult<Stream?>(_blobs.TryGetValue(GetKey(args), out var content) ? new MemoryStream(content) : null);

    private static string GetKey(BlobProviderArgs args) => $"{args.ContainerName}/{args.BlobName}";
}
