using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Embarance.Security;
using NSubstitute;
using Volo.Abp.Identity;

namespace Embarance.Fakes;

/// <summary>
/// The platform's accounts for the real account directory and identity manager: the test users, plus every account
/// a test opens. Accounts are platform-side, so none of them belongs to a tenant.
/// </summary>
public static class InMemoryAccounts
{
    public static IIdentityUserRepository CreateRepository()
    {
        var accounts = TestUsers.All.Append(TestUsers.PlatformAdmin)
            .Select(u => new IdentityUser(u.Id, u.UserName, $"{u.UserName}@example.test"))
            .ToList();
        var repository = Substitute.For<IIdentityUserRepository>();

        repository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => accounts.FirstOrDefault(u => u.Id == call.ArgAt<Guid>(0)));
        repository.GetListAsync().ReturnsForAnyArgs(_ => accounts.ToList());
        repository.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => accounts.Where(u => call.ArgAt<IEnumerable<Guid>>(0).Contains(u.Id)).ToList());
        repository.FindByNormalizedUserNameAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => accounts.FirstOrDefault(u => u.NormalizedUserName == call.ArgAt<string>(0)));
        repository.FindByNormalizedEmailAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => accounts.FirstOrDefault(u => u.NormalizedEmail == call.ArgAt<string>(0)));
        repository.GetListByNormalizedRoleNameAsync("ADMIN", Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => accounts.Where(u => u.Id == TestUsers.PlatformAdmin.Id).ToList());
        repository.InsertAsync(Arg.Any<IdentityUser>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                accounts.Add(call.ArgAt<IdentityUser>(0));
                return call.ArgAt<IdentityUser>(0);
            });
        repository.UpdateAsync(Arg.Any<IdentityUser>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<IdentityUser>(0));
        return repository;
    }

    /// <summary>The identity manager gives a new account the default roles; there are none on the platform.</summary>
    public static IIdentityRoleRepository WithNoDefaultRoles(this IIdentityRoleRepository repository)
    {
        repository.GetDefaultOnesAsync().ReturnsForAnyArgs(_ => new List<IdentityRole>());
        return repository;
    }
}
