using Xunit;

// The tests share one in-memory database per module instance; run test classes one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
