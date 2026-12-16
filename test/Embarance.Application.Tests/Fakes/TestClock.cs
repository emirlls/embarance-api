using System;
using Volo.Abp.Timing;

namespace Embarance.Fakes;

/// <summary>The real UTC clock, moved forward by the test (to reach a retry or a lease end).</summary>
public class TestClock : IClock
{
    public TimeSpan Offset { get; set; }

    public DateTime Now => DateTime.UtcNow + Offset;
    public DateTimeKind Kind => DateTimeKind.Utc;
    public bool SupportsMultipleTimezone => false;
    public DateTime Normalize(DateTime dateTime) => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
    public DateTime ConvertToUserTime(DateTime dateTime) => dateTime;
    public DateTimeOffset ConvertToUserTime(DateTimeOffset dateTimeOffset) => dateTimeOffset;
    public DateTime ConvertToUtc(DateTime dateTime) => dateTime;
}
