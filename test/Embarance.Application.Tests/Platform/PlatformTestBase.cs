using System;
using System.Threading.Tasks;
using Embarance.Security;

namespace Embarance.Platform;

/// <summary>Claims and documents in both test organizations, made by their own members.</summary>
public abstract class PlatformTestBase : EmbaranceApplicationTestBase
{
    /// <summary>Organization A: one claim with one document. Organization B: two claims, the first with two documents.</summary>
    protected async Task SeedActivityAsync()
    {
        var a = await CreateClaimAsync(TestUsers.Manager);
        await UploadAsync(a.Id, PdfContent, as_: TestUsers.Manager);

        var b = await CreateClaimAsync(TestUsers.OtherTenantManager);
        await CreateClaimAsync(TestUsers.OtherTenantManager);
        await UploadAsync(b.Id, PdfContent, as_: TestUsers.OtherTenantManager);
        await UploadAsync(b.Id, OtherPdfContent, "ruhsat.pdf", as_: TestUsers.OtherTenantManager);
    }

    protected IDisposable AsPlatformAdmin() => LoginAs(TestUsers.PlatformAdmin);
}
