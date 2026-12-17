using System.Threading.Tasks;

namespace Embarance.Tenancy;

/// <summary>Stores a platform-wide setting value; the host implements it over the setting store.</summary>
public interface IGlobalSettingWriter
{
    Task SetGlobalAsync(string name, string? value);
}
