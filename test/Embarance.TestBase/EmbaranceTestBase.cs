using System;
using System.Threading.Tasks;
using Embarance.Security;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Volo.Abp.Uow;

namespace Embarance;

public abstract class EmbaranceTestBase<TStartupModule> : AbpIntegratedTest<TStartupModule>
    where TStartupModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
    {
        options.UseAutofac();
    }

    /// <summary>Runs the rest of the test (until disposed) as the given user inside the user's tenant.</summary>
    protected IDisposable LoginAs(TestUser user)
    {
        var principal = GetRequiredService<ICurrentPrincipalAccessor>().Change(user.ToPrincipal());
        var tenant = GetRequiredService<ICurrentTenant>().Change(user.TenantId);
        return new CompositeDisposable(tenant, principal);
    }

    protected async Task<TResult> WithUnitOfWorkAsync<TResult>(Func<Task<TResult>> func)
    {
        using var scope = ServiceProvider.CreateScope();
        using var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>().Begin(new AbpUnitOfWorkOptions());
        var result = await func();
        await unitOfWork.CompleteAsync();
        return result;
    }

    protected Task WithUnitOfWorkAsync(Func<Task> action)
        => WithUnitOfWorkAsync(async () =>
        {
            await action();
            return true;
        });

    private sealed class CompositeDisposable(params IDisposable[] items) : IDisposable
    {
        public void Dispose()
        {
            foreach (var item in items)
            {
                item.Dispose();
            }
        }
    }
}
