using System;
using Embarance.Constants;
using Embarance.Enums;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Embarance.Reviews;

public class ClaimTaskTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);

    private static ClaimTask NewTask(DateTime? dueAt = null)
        => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "  Ekspertiz raporunu iste ", "  ", dueAt);

    [Fact]
    public void A_new_task_is_open_with_its_text_trimmed()
    {
        var task = NewTask(Now.AddDays(2));

        (task.Title, task.Description, task.Status).ShouldBe(("Ekspertiz raporunu iste", (string?)null, ClaimTaskStatus.Open));
        task.IsOverdue(Now).ShouldBeFalse();
        task.IsOverdue(Now.AddDays(3)).ShouldBeTrue();
        Should.Throw<ArgumentException>(() => new ClaimTask(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " ", null, null));
    }

    [Fact]
    public void Completing_records_who_and_when_and_closes_the_task()
    {
        var task = NewTask(Now.AddDays(-1));
        var userId = Guid.NewGuid();

        task.Complete(userId, Now);

        (task.Status, task.ClosedByUserId, task.ClosedAt).ShouldBe((ClaimTaskStatus.Completed, (Guid?)userId, (DateTime?)Now));
        task.IsOverdue(Now).ShouldBeFalse();
        Should.Throw<BusinessException>(() => task.Cancel(userId, Now)).Code.ShouldBe(ExceptionCodes.ClaimTask.NotOpen);
        Should.Throw<BusinessException>(() => task.Change("x", null, null)).Code.ShouldBe(ExceptionCodes.ClaimTask.NotOpen);
    }

    [Fact]
    public void A_cancelled_task_cannot_be_completed()
    {
        var task = NewTask();
        task.Cancel(null, Now);

        task.Status.ShouldBe(ClaimTaskStatus.Cancelled);
        Should.Throw<BusinessException>(() => task.Complete(null, Now)).Code.ShouldBe(ExceptionCodes.ClaimTask.NotOpen);
    }

    [Fact]
    public void A_note_is_trimmed_and_cannot_be_empty()
    {
        new ClaimNote(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "  Sigortalı arandı ").Text.ShouldBe("Sigortalı arandı");
        Should.Throw<ArgumentException>(() => new ClaimNote(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "   "));
        Should.Throw<ArgumentException>(() => new ClaimNote(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('a', ReviewConstants.NoteTextMaxLength + 1)));
    }
}
