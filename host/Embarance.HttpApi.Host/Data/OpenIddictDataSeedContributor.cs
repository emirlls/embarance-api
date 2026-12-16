using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using OpenIddict.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Embarance.Data;

/// <summary>Registers the API scope and the public password-flow clients: the web app and Swagger UI.</summary>
public class OpenIddictDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IOpenIddictApplicationManager _applicationManager;
    private readonly IOpenIddictScopeManager _scopeManager;
    private readonly IConfiguration _configuration;

    public OpenIddictDataSeedContributor(
        IOpenIddictApplicationManager applicationManager,
        IOpenIddictScopeManager scopeManager,
        IConfiguration configuration
    )
    {
        _applicationManager = applicationManager;
        _scopeManager = scopeManager;
        _configuration = configuration;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        // Clients and scopes belong to the host; creating a tenant must not add them again.
        if (context.TenantId is not null)
        {
            return;
        }

        await EnsureScopeAsync();
        await EnsurePasswordClientAsync(_configuration[AuthConstants.AppClientIdKey] ?? AuthConstants.DefaultAppClientId, "Embarance Web");
        await EnsurePasswordClientAsync(_configuration[AuthConstants.SwaggerClientIdKey] ?? AuthConstants.DefaultSwaggerClientId, "Embarance Swagger UI");
    }

    private async Task EnsureScopeAsync()
    {
        if (await _scopeManager.FindByNameAsync(AuthConstants.Scope) is not null)
        {
            return;
        }

        await _scopeManager.CreateAsync(new OpenIddictScopeDescriptor
        {
            Name = AuthConstants.Scope,
            DisplayName = "Embarance API",
            Resources = { AuthConstants.Audience }
        });
    }

    private async Task EnsurePasswordClientAsync(string clientId, string displayName)
    {
        if (await _applicationManager.FindByClientIdAsync(clientId) is not null)
        {
            return;
        }

        await _applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            DisplayName = displayName,
            ClientType = OpenIddictConstants.ClientTypes.Public,
            ConsentType = OpenIddictConstants.ConsentTypes.Implicit,
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.Endpoints.Revocation,
                OpenIddictConstants.Permissions.GrantTypes.Password,
                OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                OpenIddictConstants.Permissions.Scopes.Email,
                OpenIddictConstants.Permissions.Scopes.Profile,
                OpenIddictConstants.Permissions.Scopes.Roles,
                OpenIddictConstants.Permissions.Prefixes.Scope + OpenIddictConstants.Scopes.OfflineAccess,
                OpenIddictConstants.Permissions.Prefixes.Scope + AuthConstants.Scope
            }
        });
    }
}
