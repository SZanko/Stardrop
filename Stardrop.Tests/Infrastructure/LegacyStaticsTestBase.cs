using System;
using Xunit;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Base for tests that touch the app's process-wide statics. The inherited collection attribute runs every
    /// derived class serially, and each test gets its own redirected <see cref="LegacyStaticsScope"/>.
    /// </summary>
    [Collection(LegacyStaticsCollection.Name)]
    public abstract class LegacyStaticsTestBase : IDisposable
    {
        internal LegacyStaticsScope Scope { get; }

        internal TempDirectory Temp => Scope.Temp;

        protected LegacyStaticsTestBase()
        {
            Scope = new LegacyStaticsScope();
        }

        public void Dispose()
        {
            Scope.Dispose();
        }
    }
}
