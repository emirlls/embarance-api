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
    private static readonly Guid UserId = Guid.NewGuid();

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
        document.Reject("  okunamıyor ", UserId, Now);

        document.Status.ShouldBe(DocumentStatus.Rejected);
        document.RejectionReason.ShouldBe("okunamıyor");
        (document.RejectedByUserId, document.RejectedAt).ShouldBe((UserId, Now));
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

        Should.Throw<BusinessException>(() => document.Reject("x", null, Now)).Code.ShouldBe(ExceptionCodes.Document.NotEditable);
    }

    [Fact]
    public void Processing_moves_the_current_version_through_processing_to_processed()
    {
        var document = NewDocument();
        var version = document.AddVersion(Guid.NewGuid(), File(), "key-1", null, Now);

        document.MarkProcessing(version.Id);
        document.Status.ShouldBe(DocumentStatus.Processing);

        document.MarkProcessed(version.Id, needsReview: false);
        document.Status.ShouldBe(DocumentStatus.Processed);
    }

    [Fact]
    public void A_result_that_needs_a_person_puts_the_document_in_review()
    {
        var document = NewDocument();
        var version = document.AddVersion(Guid.NewGuid(), File(), "key-1", null, Now);
        document.MarkProcessing(version.Id);

        document.MarkProcessed(version.Id, needsReview: true);

        document.Status.ShouldBe(DocumentStatus.NeedsReview);
    }

    [Fact]
    public void A_retry_queues_the_document_again_and_a_final_failure_marks_it_failed()
    {
        var document = NewDocument();
        var version = document.AddVersion(Guid.NewGuid(), File(), "key-1", null, Now);
        document.MarkProcessing(version.Id);

        document.MarkProcessingRetry(version.Id);
        document.Status.ShouldBe(DocumentStatus.Queued);

        document.MarkProcessingFailed(version.Id);
        document.Status.ShouldBe(DocumentStatus.Failed);
    }

    [Fact]
    public void Results_of_an_older_version_do_not_change_the_document()
    {
        var document = NewDocument();
        var first = document.AddVersion(Guid.NewGuid(), File("a"), "key-1", null, Now);
        document.AddVersion(Guid.NewGuid(), File("b"), "key-2", null, Now);

        document.MarkProcessed(first.Id, needsReview: false);
        document.MarkProcessingFailed(first.Id);

        document.Status.ShouldBe(DocumentStatus.Queued);
    }

    [Fact]
    public void Processing_results_do_not_reopen_a_rejected_or_archived_document()
    {
        var document = NewDocument();
        var version = document.AddVersion(Guid.NewGuid(), File(), "key-1", null, Now);
        document.Reject("okunaksız", null, Now);

        document.MarkProcessed(version.Id, needsReview: false);

        document.Status.ShouldBe(DocumentStatus.Rejected);
    }

    [Fact]
    public void Reprocessing_queues_an_editable_document()
    {
        var document = NewDocument();
        var version = document.AddVersion(Guid.NewGuid(), File(), "key-1", null, Now);
        document.MarkProcessingFailed(version.Id);

        document.QueueForReprocessing();

        document.Status.ShouldBe(DocumentStatus.Queued);
        document.Archive();
        Should.Throw<BusinessException>(() => document.QueueForReprocessing()).Code.ShouldBe(ExceptionCodes.Document.NotEditable);
    }
}
