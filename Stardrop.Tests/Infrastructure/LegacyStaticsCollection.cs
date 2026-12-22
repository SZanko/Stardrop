using Xunit;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Name holder and xUnit definition of the serial collection for every test that reads or writes the app's
    /// process-wide statics (the logger, settings and translation held by the entry point, and the default folder
    /// paths held by the path helper). Disabling parallelization keeps these tests from overlapping any other test.
    /// </summary>
    [CollectionDefinition(LegacyStaticsCollection.Name, DisableParallelization = true)]
    public sealed class LegacyStaticsCollection
    {
        public const string Name = "LegacyStatics";
    }
}
