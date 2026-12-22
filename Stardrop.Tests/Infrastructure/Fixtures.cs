using System;
using System.IO;

namespace Stardrop.Tests.Infrastructure
{
    /// <summary>
    /// Read-only access to the committed fixtures under Stardrop.Tests/Fixtures. The folder is copied to the test
    /// output by the csproj, and every path is resolved through <see cref="PathGuard"/> so a test argument can never
    /// reach outside the Fixtures folder.
    /// </summary>
    internal static class Fixtures
    {
        public static string Root { get; } = Path.Combine(AppContext.BaseDirectory, "Fixtures");

        public static string ReadText(string relativePath)
        {
            return File.ReadAllText(PathGuard.EnsureInside(Root, relativePath));
        }

        public static byte[] ReadBytes(string relativePath)
        {
            return File.ReadAllBytes(PathGuard.EnsureInside(Root, relativePath));
        }

        /// <summary>
        /// Path of a fixture in the source tree (not the test output). Used only by baseline regeneration; read-only
        /// callers never write.
        /// </summary>
        public static string GetSourcePath(string relativePath)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Stardrop.Tests.csproj")))
            {
                directory = directory.Parent;
            }

            if (directory is null)
            {
                throw new InvalidOperationException($"Could not find Stardrop.Tests.csproj above {AppContext.BaseDirectory}");
            }

            return PathGuard.EnsureInside(Path.Combine(directory.FullName, "Fixtures"), relativePath);
        }
    }
}
