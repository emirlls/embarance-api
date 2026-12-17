using System;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Xunit;

namespace Embarance.Processing;

public class DocumentProcessingJobTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static DocumentProcessingJob NewJob() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        ProcessingStage.TextExtraction, Now);

    [Fact]
    public void A_new_job_is_pending_and_due_at_once()
    {
        var job = NewJob();

        job.Status.ShouldBe(ProcessingJobStatus.Pending);
        job.AttemptCount.ShouldBe(0);
        job.IsDue(Now).ShouldBeTrue();
    }

    [Fact]
    public void Starting_counts_an_attempt_and_leases_the_job()
    {
        var job = NewJob();

        job.Start(Now).ShouldBeTrue();

        job.Status.ShouldBe(ProcessingJobStatus.Running);
        job.AttemptCount.ShouldBe(1);
        job.StartedAt.ShouldBe(Now);
        job.LeaseExpiresAt.ShouldBe(Now + ProcessingConstants.Lease);
        job.IsDue(Now.AddMinutes(1)).ShouldBeFalse();
    }

    [Fact]
    public void Success_finishes_the_job_with_the_engine_used()
    {
        var job = NewJob();
        job.Start(Now);

        job.Succeed("tesseract", "5.3.0", Now.AddSeconds(5));

        job.Status.ShouldBe(ProcessingJobStatus.Succeeded);
        job.CompletedAt.ShouldBe(Now.AddSeconds(5));
        job.EngineName.ShouldBe("tesseract");
        job.LastErrorCode.ShouldBeNull();
        job.IsDue(Now.AddDays(1)).ShouldBeFalse();
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    public void A_transient_failure_is_retried_later_with_a_growing_delay(int attempts, int expectedDelaySeconds)
    {
        var job = NewJob();
        for (var attempt = 1; attempt < attempts; attempt++)
        {
            job.Start(job.NextAttemptAt);
            job.Fail("ServiceUnavailable", isTransient: true, job.NextAttemptAt);
        }

        var failedAt = job.NextAttemptAt.AddSeconds(1);
        job.Start(job.NextAttemptAt);
        var willRetry = job.Fail("ServiceUnavailable", isTransient: true, failedAt);

        willRetry.ShouldBeTrue();
        job.Status.ShouldBe(ProcessingJobStatus.Pending);
        job.LastErrorCode.ShouldBe("ServiceUnavailable");
        job.NextAttemptAt.ShouldBe(failedAt.AddSeconds(expectedDelaySeconds));
        job.IsDue(failedAt).ShouldBeFalse();
        job.IsDue(job.NextAttemptAt).ShouldBeTrue();
    }

    [Fact]
    public void The_last_allowed_attempt_fails_the_job_for_good()
    {
        var job = NewJob();
        for (var attempt = 1; attempt < ProcessingConstants.MaxAttempts; attempt++)
        {
            job.Start(job.NextAttemptAt);
            job.Fail("Timeout", isTransient: true, job.NextAttemptAt);
        }

        job.Start(job.NextAttemptAt);
        var willRetry = job.Fail("Timeout", isTransient: true, Now.AddHours(1));

        willRetry.ShouldBeFalse();
        job.Status.ShouldBe(ProcessingJobStatus.Failed);
        job.CompletedAt.ShouldBe(Now.AddHours(1));
    }

    [Fact]
    public void Analysis_is_retried_longer_so_a_model_restart_does_not_fail_the_document()
    {
        var job = new DocumentProcessingJob(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ProcessingStage.Analysis, Now);
        var now = Now;
        for (var attempt = 1; attempt < ProcessingConstants.MaxAttemptsFor(ProcessingStage.Analysis); attempt++)
        {
            job.Start(now).ShouldBeTrue();
            job.Fail(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true, now).ShouldBeTrue();
            now = job.NextAttemptAt;
        }

        ProcessingConstants.MaxAttemptsFor(ProcessingStage.Analysis).ShouldBeGreaterThan(ProcessingConstants.MaxAttemptsFor(ProcessingStage.TextExtraction));
        job.Start(now).ShouldBeTrue();
        job.Fail(ProcessingConstants.ErrorCodes.ServiceUnavailable, isTransient: true, now).ShouldBeFalse();
    }

    [Fact]
    public void A_permanent_failure_is_not_retried()
    {
        var job = NewJob();
        job.Start(Now);

        job.Fail("CorruptFile", isTransient: false, Now).ShouldBeFalse();

        job.Status.ShouldBe(ProcessingJobStatus.Failed);
        job.AttemptCount.ShouldBe(1);
    }

    [Fact]
    public void A_job_whose_worker_died_is_picked_up_again_after_its_lease()
    {
        var job = NewJob();
        job.Start(Now);

        var afterLease = Now + ProcessingConstants.Lease;
        job.IsDue(afterLease).ShouldBeTrue();
        job.Start(afterLease).ShouldBeTrue();

        job.AttemptCount.ShouldBe(2);
    }

    [Fact]
    public void A_job_that_used_up_its_attempts_while_its_worker_died_fails_instead_of_starting()
    {
        var job = NewJob();
        var at = Now;
        for (var attempt = 1; attempt <= ProcessingConstants.MaxAttempts; attempt++)
        {
            job.Start(at).ShouldBeTrue();
            at += ProcessingConstants.Lease;
        }

        job.Start(at).ShouldBeFalse();

        job.Status.ShouldBe(ProcessingJobStatus.Failed);
        job.LastErrorCode.ShouldBe(ProcessingConstants.ErrorCodes.Interrupted);
    }

    [Fact]
    public void Only_pending_and_running_jobs_are_active()
    {
        var job = NewJob();
        job.IsActive.ShouldBeTrue();
        job.Start(Now);
        job.IsActive.ShouldBeTrue();
        job.Fail("CorruptFile", isTransient: false, Now);
        job.IsActive.ShouldBeFalse();
    }
}
