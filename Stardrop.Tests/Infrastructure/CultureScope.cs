using System;
using System.Globalization;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Sets the current thread's culture and UI culture to the invariant culture and restores the previous ones on
    /// dispose, so culture-sensitive formatting (digit grouping, decimal separator) is the same on every machine.
    /// </summary>
    internal sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _previousCulture;
        private readonly CultureInfo _previousUiCulture;
        private bool _disposed;

        public CultureScope()
        {
            _previousCulture = CultureInfo.CurrentCulture;
            _previousUiCulture = CultureInfo.CurrentUICulture;

            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            CultureInfo.CurrentCulture = _previousCulture;
            CultureInfo.CurrentUICulture = _previousUiCulture;
        }
    }
}
