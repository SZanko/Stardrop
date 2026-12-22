using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using System;
using System.Diagnostics;
using System.IO;
using Xunit;

namespace Stardrop.Tests
{
    [Trait(Traits.Category, Traits.Unit)]
    [Collection(LegacyStaticsCollection.Name)]
    public sealed class LegacyStaticsScopeTests
    {
        [Fact]
        public void Statics_OutsideAnyScope_AreFailClosedNull()
        {
            Assert.Null(Program.helper);
            Assert.Null(Pathing.defaultHomePath);
            Assert.Null(Pathing.defaultModPath);
            Assert.Null(Pathing.defaultGamePath);
        }

        [Fact]
        public void Scope_WhileAlive_RedirectsEveryStaticIntoTempRoot()
        {
            var previousSettings = Program.settings;
            var previousTranslation = Program.translation;

            using (var scope = new LegacyStaticsScope())
            {
                Assert.Equal(scope.Temp.Resolve("Stardrop", "Data"), Pathing.defaultHomePath);
                PathGuard.EnsureInside(scope.Temp.Root, Pathing.defaultModPath);
                PathGuard.EnsureInside(scope.Temp.Root, Pathing.defaultGamePath);
                PathGuard.EnsureInside(scope.Temp.Root, Program.helper.GetLogPath());
                Assert.Same(scope.Helper, Program.helper);
                Assert.Equal(Pathing.defaultModPath, Program.settings.ModFolderPath);
                Assert.NotSame(previousSettings, Program.settings);
                Assert.NotSame(previousTranslation, Program.translation);
            }
        }

        [Fact]
        public void Dispose_RestoresEveryStaticToPreviousReference()
        {
            var previousHelper = Program.helper;
            var previousSettings = Program.settings;
            var previousTranslation = Program.translation;
            var previousHome = Pathing.defaultHomePath;
            var previousMod = Pathing.defaultModPath;
            var previousGame = Pathing.defaultGamePath;
            var listenersBefore = Trace.Listeners.Count;

            var scope = new LegacyStaticsScope();
            var root = scope.Temp.Root;
            try
            {
                Assert.Equal(listenersBefore + 1, Trace.Listeners.Count);
            }
            finally
            {
                scope.Dispose();
            }

            Assert.Same(previousHelper, Program.helper);
            Assert.Same(previousSettings, Program.settings);
            Assert.Same(previousTranslation, Program.translation);
            Assert.Equal(previousHome, Pathing.defaultHomePath);
            Assert.Equal(previousMod, Pathing.defaultModPath);
            Assert.Equal(previousGame, Pathing.defaultGamePath);
            Assert.Equal(listenersBefore, Trace.Listeners.Count);
            Assert.False(Directory.Exists(root));
        }

        [Fact]
        public void Dispose_CalledTwice_IsNoOp()
        {
            var previousSettings = Program.settings;
            var scope = new LegacyStaticsScope();

            scope.Dispose();
            scope.Dispose();

            Assert.Same(previousSettings, Program.settings);
            using (new LegacyStaticsScope())
            {
                // A second Dispose of the first scope must not have left the tripwire in a state that blocks this one.
            }
        }

        [Fact]
        public void Constructor_SecondScopeWhileFirstAlive_ThrowsAndLeavesFirstIntact()
        {
            using (var first = new LegacyStaticsScope())
            {
                var home = Pathing.defaultHomePath;
                var settings = Program.settings;

                Assert.Throws<InvalidOperationException>(() => new LegacyStaticsScope());

                Assert.Equal(home, Pathing.defaultHomePath);
                Assert.Same(settings, Program.settings);
                Assert.Same(first.Helper, Program.helper);
                Assert.True(Directory.Exists(first.Temp.Root));
            }

            using (new LegacyStaticsScope())
            {
                Assert.NotNull(Pathing.defaultHomePath);
            }
        }

        [Fact]
        public void Helper_InsideScope_LogsOnlyUnderTempRoot()
        {
            string logPath;
            string root;
            using (var scope = new LegacyStaticsScope())
            {
                root = scope.Temp.Root;
                Assert.False(Program.helper.HasWarning());

                Program.helper.Log("x", Helper.Status.Warning);

                logPath = Program.helper.GetLogPath();
                Assert.True(Program.helper.HasWarning());
                Assert.True(File.Exists(logPath));
                PathGuard.EnsureInside(root, logPath);
                Assert.Equal(scope.Temp.Resolve("Stardrop", "Data", "Logs"), Path.GetDirectoryName(logPath));
            }

            Assert.False(File.Exists(logPath));
            Assert.False(Directory.Exists(root));
        }
    }
}
