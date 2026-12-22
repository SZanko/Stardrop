using System;
using System.IO;
using System.Threading;

namespace Stardrop.Tests.Infrastructure
{
    internal sealed class TempDirectory : IDisposable
    {
        public const string Prefix = "stardrop-tests-";
        public const string SentinelFileName = ".stardrop-test-root";

        private bool _disposed;

        public string Root { get; }

        public TempDirectory()
        {
            Root = Directory.CreateTempSubdirectory(Prefix).FullName;
            File.WriteAllText(Path.Combine(Root, SentinelFileName), "created by Stardrop.Tests");
        }

        public string Resolve(params string[] segments)
        {
            return PathGuard.EnsureInside(Root, Path.Combine(segments));
        }

        public string CreateDirectory(params string[] segments)
        {
            var path = Resolve(segments);
            Directory.CreateDirectory(path);
            return path;
        }

        public string WriteFile(string relativePath, string contents)
        {
            var path = Resolve(relativePath);
            var parent = Path.GetDirectoryName(path);
            if (parent is not null)
            {
                Directory.CreateDirectory(PathGuard.EnsureInside(Root, parent, allowRoot: true));
            }

            File.WriteAllText(path, contents);
            return path;
        }

        public void DeleteFile(string path)
        {
            File.Delete(PathGuard.EnsureInside(Root, path));
        }

        public void DeleteDirectory(string path)
        {
            Directory.Delete(PathGuard.EnsureInside(Root, path, allowRoot: false), recursive: true);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (!File.Exists(Path.Combine(Root, SentinelFileName)))
            {
                return;
            }

            for (var attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    // Recursive delete removes links without following them (pinned by a test).
                    Directory.Delete(Root, recursive: true);
                    return;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (attempt == 3)
                    {
                        throw;
                    }

                    Thread.Sleep(50);
                }
            }
        }
    }
}
