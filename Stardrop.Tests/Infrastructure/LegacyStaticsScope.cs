using Stardrop.Models;
using Stardrop.Utilities;
using System;
using System.Threading;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Snapshots the app statics, redirects them into a per-scope <see cref="TempDirectory"/> and restores the exact
    /// previous references on dispose. A static tripwire turns two live scopes (a test outside the LegacyStatics
    /// collection) into a loud failure instead of a silent race.
    /// </summary>
    internal sealed class LegacyStaticsScope : IDisposable
    {
        private static int _active;

        private readonly Helper _previousHelper;
        private readonly Settings _previousSettings;
        private readonly Translation _previousTranslation;
        private readonly string _previousHomePath;
        private readonly string _previousModPath;
        private readonly string _previousGamePath;
        private readonly Helper _helper;
        private bool _disposed;

        public TempDirectory Temp { get; }

        public Helper Helper => _helper;

        public LegacyStaticsScope()
        {
            if (Interlocked.CompareExchange(ref _active, 1, 0) != 0)
            {
                throw new InvalidOperationException("Two LegacyStaticsScope instances are alive at once; a test is outside the LegacyStatics collection or created a second scope.");
            }

            _previousHelper = Program.helper;
            _previousSettings = Program.settings;
            _previousTranslation = Program.translation;
            _previousHomePath = Pathing.defaultHomePath;
            _previousModPath = Pathing.defaultModPath;
            _previousGamePath = Pathing.defaultGamePath;

            TempDirectory? temp = null;
            try
            {
                temp = new TempDirectory();
                Temp = temp;

                Pathing.SetHomePath(temp.Root);
                Pathing.defaultModPath = temp.CreateDirectory("Mods");
                Pathing.defaultGamePath = temp.CreateDirectory("Game");
                Program.settings = new Settings { ModFolderPath = Pathing.defaultModPath };
                Program.translation = new Translation();
                _helper = new Helper("log", ".txt", temp.CreateDirectory("Stardrop", "Data", "Logs"));
                Program.helper = _helper;
            }
            catch
            {
                RestoreStatics();
                temp?.Dispose();
                Interlocked.Exchange(ref _active, 0);
                throw;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            try
            {
                // Close the log file before the directory is deleted (Windows keeps it locked otherwise).
                _helper.DisableTracing();
                RestoreStatics();
                Temp.Dispose();
            }
            finally
            {
                Interlocked.Exchange(ref _active, 0);
            }
        }

        private void RestoreStatics()
        {
            Program.helper = _previousHelper;
            Program.settings = _previousSettings;
            Program.translation = _previousTranslation;
            Pathing.defaultHomePath = _previousHomePath;
            Pathing.defaultModPath = _previousModPath;
            Pathing.defaultGamePath = _previousGamePath;
        }
    }
}
