using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Constants;
using Embarance.Dtos.Claims;
using Embarance.Dtos.Documents;
using Embarance.Enums;
using Embarance.Security;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace Embarance.Documents;

public class ClaimDocumentAppServiceTests : EmbaranceApplicationTestBase
{
    [Fact]
    public async Task Upload_stores_the_file_and_queues_it_for_processing()
    {
        var claim = await CreateClaimAsync();

        var document = await UploadAsync(claim.Id, category: DocumentCategory.AccidentReport);

        document.Status.ShouldBe(DocumentStatus.Queued);
        document.Category.ShouldBe(DocumentCategory.AccidentReport);
        var version = document.Versions.ShouldHaveSingleItem();
        version.FileName.ShouldBe("tutanak.pdf");
        version.ContentType.ShouldBe("application/pdf");
        Blobs.Count.ShouldBe(1);

        var uploaded = UploadedEvents.Events.ShouldHaveSingleItem();
        uploaded.ClaimDocumentId.ShouldBe(document.Id);
        uploaded.DocumentVersionId.ShouldBe(version.Id);
        uploaded.TenantId.ShouldBe(TestUsers.TenantA);
    }

    [Fact]
    public async Task The_storage_key_leaves_tenant_separation_to_the_storage_provider()
    {
        var claim = await CreateClaimAsync();

        var document = await UploadAsync(claim.Id);

        var version = document.Versions.ShouldHaveSingleItem();
        UploadedEvents.Events.ShouldHaveSingleItem().StorageKey
            .ShouldBe($"claims/{claim.Id:N}/documents/{document.Id:N}/{version.Id:N}");
    }

    [Fact]
    public async Task A_stored_file_is_removed_when_the_upload_transaction_fails()
    {
        var claim = await CreateClaimAsync();

        using (LoginAs(TestUsers.Manager))
        {
            await Should.ThrowAsync<InvalidOperationException>(() => WithUnitOfWorkAsync(async () =>
            {
                await DocumentAppService.UploadAsync(claim.Id, new UploadClaimDocumentDto { File = File(PdfContent) });
                Blobs.Count.ShouldBe(1);
                throw new InvalidOperationException("The transaction fails after the file was stored.");
            }));
        }

        Blobs.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Download_returns_the_original_bytes()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.Manager))
        {
            var file = await DocumentAppService.DownloadAsync(document.Id, versionNumber: null);

            file.FileName.ShouldBe("tutanak.pdf");
            file.ContentType.ShouldBe("application/pdf");
            using var buffer = new MemoryStream();
            await file.GetStream().CopyToAsync(buffer);
            buffer.ToArray().ShouldBe(PdfContent);
        }
    }

    [Fact]
    public async Task A_file_whose_content_does_not_match_its_extension_is_rejected_and_not_stored()
    {
        var claim = await CreateClaimAsync();

        (await Should.ThrowAsync<BusinessException>(() => UploadAsync(claim.Id, PngContent, "tutanak.pdf")))
            .Code.ShouldBe(ExceptionCodes.Document.UnsupportedFileType);
        Blobs.Count.ShouldBe(0);
        UploadedEvents.Events.ShouldBeEmpty();
    }

    [Fact]
    public async Task Another_tenant_cannot_reach_the_document()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.OtherTenantManager))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.GetAsync(document.Id)))
                .Code.ShouldBe(ExceptionCodes.Document.NotFound);
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.DownloadAsync(document.Id, null)))
                .Code.ShouldBe(ExceptionCodes.Document.NotFound);
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.GetListAsync(claim.Id)))
                .Code.ShouldBe(ExceptionCodes.Claim.NotFound);
        }
    }

    [Fact]
    public async Task A_new_version_keeps_the_old_one_downloadable()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.Manager))
        {
            var updated = await DocumentAppService.UploadVersionAsync(document.Id, new UploadDocumentVersionDto { File = File(OtherPdfContent) });

            updated.CurrentVersionNumber.ShouldBe(2);
            updated.Versions.Select(v => v.VersionNumber).ShouldBe([2, 1]);

            using var buffer = new MemoryStream();
            await (await DocumentAppService.DownloadAsync(document.Id, 1)).GetStream().CopyToAsync(buffer);
            buffer.ToArray().ShouldBe(PdfContent);
        }

        Blobs.Count.ShouldBe(2);
    }

    [Fact]
    public async Task The_same_file_cannot_become_a_second_version()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.Manager))
        {
            (await Should.ThrowAsync<BusinessException>(() =>
                    DocumentAppService.UploadVersionAsync(document.Id, new UploadDocumentVersionDto { File = File(PdfContent) })))
                .Code.ShouldBe(ExceptionCodes.Document.DuplicateVersion);
        }
    }

    [Fact]
    public async Task Documents_cannot_be_added_to_a_cancelled_claim()
    {
        var claim = await CreateClaimAsync();
        using (LoginAs(TestUsers.Manager))
        {
            await ClaimAppService.ChangeStatusAsync(claim.Id, new ChangeClaimStatusDto { Status = ClaimStatus.Cancelled });
        }

        (await Should.ThrowAsync<BusinessException>(() => UploadAsync(claim.Id)))
            .Code.ShouldBe(ExceptionCodes.Claim.Closed);
    }

    [Fact]
    public async Task An_auditor_cannot_upload()
    {
        var claim = await CreateClaimAsync();

        await Should.ThrowAsync<AbpAuthorizationException>(() => UploadAsync(claim.Id, as_: TestUsers.Auditor));
    }

    [Fact]
    public async Task An_adjuster_cannot_reach_documents_of_a_claim_not_assigned_to_them()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.Adjuster))
        {
            (await Should.ThrowAsync<BusinessException>(() => DocumentAppService.GetAsync(document.Id)))
                .Code.ShouldBe(ExceptionCodes.Document.NotFound);
        }
    }

    [Fact]
    public async Task The_operator_corrects_the_category_and_a_rejected_document_is_frozen()
    {
        var claim = await CreateClaimAsync();
        var document = await UploadAsync(claim.Id);

        using (LoginAs(TestUsers.Operator))
        {
            var classified = await DocumentAppService.ChangeCategoryAsync(document.Id, new ChangeDocumentCategoryDto { Category = DocumentCategory.Invoice });
            classified.Category.ShouldBe(DocumentCategory.Invoice);
            classified.IsCategoryConfirmed.ShouldBeTrue();
        }

        using (LoginAs(TestUsers.Manager))
        {
            var rejected = await DocumentAppService.RejectAsync(document.Id, new RejectDocumentDto { Reason = "okunamıyor" });
            rejected.Status.ShouldBe(DocumentStatus.Rejected);

            (await Should.ThrowAsync<BusinessException>(() =>
                    DocumentAppService.ChangeCategoryAsync(document.Id, new ChangeDocumentCategoryDto { Category = DocumentCategory.Other })))
                .Code.ShouldBe(ExceptionCodes.Document.NotEditable);
        }
    }
}
