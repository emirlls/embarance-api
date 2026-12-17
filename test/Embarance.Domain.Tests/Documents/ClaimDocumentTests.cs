using System;
using System.Linq;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Documents;

public class ClaimDocumentTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static InspectedFile File(string sha = "a") =>
        new("tutanak.pdf", DocumentFileType.Pdf, "application/pdf", 10, sha.PadLeft(DocumentConstants.Sha256Length, '0'));

    private static ClaimDocument NewDocument(DocumentCategory category = DocumentCategory.Unknown) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), category);

    [Fact]
    public void The_first_version_is_number_one_and_queues_the_document()
    {
        var document = NewDocument();

        var version = document.AddVersion(Guid.NewGuid(), File(), "key-1", Guid.NewGuid(), Now);

        version.VersionNumber.ShouldBe(1);
        document.CurrentVersionNumber.ShouldBe(1);
        document.Status.ShouldBe(DocumentStatus.Queued);
        version.TenantId.ShouldBe(document.TenantId);
    }

    [Fact]
    public void A_new_version_keeps_the_earlier_ones()
    {
        var document = NewDocument();
        document.AddVersion(Guid.NewGuid(), File("a"), "key-1", null, Now);

        document.AddVersion(Guid.NewGuid(), File("b"), "key-2", null, Now);

        document.Versions.Select(v => v.VersionNumber).ShouldBe([1, 2]);
        document.CurrentVersionNumber.ShouldBe(2);
    }

    [Fact]
    public void The_same_content_cannot_be_uploaded_twice_to_one_document()
    {
        var document = NewDocument();
        document.AddVersion(Guid.NewGuid(), File("a"), "key-1", null, Now);

        Should.Throw<BusinessException>(() => document.AddVersion(Guid.NewGuid(), File("a"), "key-2", null, Now))
            .Code.ShouldBe(ExceptionCodes.Document.DuplicateVersion);
    }

    [Fact]
    public void Changing_the_category_marks_it_as_confirmed_by_a_person()
    {
        var document = NewDocument();

        document.ChangeCategory(DocumentCategory.AccidentReport);

        document.Category.ShouldBe(DocumentCategory.AccidentReport);
        document.IsCategoryConfirmed.ShouldBeTrue();
    }

    [Fact]
    public void A_category_given_at_upload_counts_as_confirmed()
    {
        NewDocument(DocumentCategory.Invoice).IsCategoryConfirmed.ShouldBeTrue();
        NewDocument().IsCategoryConfirmed.ShouldBeFalse();
    }

    [Fact]
    public void A_rejected_document_cannot_be_changed()
    {
        var document = NewDocument();
        document.Reject("  okunamıyor ");

        document.Status.ShouldBe(DocumentStatus.Rejected);
        document.RejectionReason.ShouldBe("okunamıyor");
        Should.Throw<BusinessException>(() => document.ChangeCategory(DocumentCategory.Invoice))
            .Code.ShouldBe(ExceptionCodes.Document.NotEditable);
        Should.Throw<BusinessException>(() => document.AddVersion(Guid.NewGuid(), File(), "k", null, Now))
            .Code.ShouldBe(ExceptionCodes.Document.NotEditable);
    }

    [Fact]
    public void An_archived_document_cannot_be_rejected()
    {
        var document = NewDocument();
        document.Archive();

        Should.Throw<BusinessException>(() => document.Reject("x")).Code.ShouldBe(ExceptionCodes.Document.NotEditable);
    }
}
