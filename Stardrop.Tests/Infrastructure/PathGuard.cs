using System;
using System.IO;

namespace Stardrop.Tests.Infrastructure
{
    internal static class PathGuard
    {
        // Known limitation: on macOS the temp root lives under the /var to /private/var link,
        // so in-root links are rejected there (fail-closed). Linux CI is the target.
        public static string EnsureInside(string root, string candidate, bool allowRoot = false)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                throw new UnsafePathException($"Refusing empty path. Root: {root}");
            }

            var fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate, fullRoot));
            var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            var isRoot = string.Equals(full, fullRoot, comparison);
            if (!isRoot && !IsUnder(full, fullRoot, comparison))
            {
                throw new UnsafePathException($"Refusing path outside the test root. Root: {fullRoot} Path: {full}");
            }

            if (isRoot)
            {
                if (!allowRoot)
                {
                    throw new UnsafePathException($"Refusing the test root itself. Root: {fullRoot} Path: {full}");
                }

                return full;
            }

            EnsureNoEscapingLinks(fullRoot, full, comparison);
            return full;
        }

        private static bool IsUnder(string full, string fullRoot, StringComparison comparison)
        {
            return full.StartsWith(fullRoot + Path.DirectorySeparatorChar, comparison);
        }

        private static void EnsureNoEscapingLinks(string fullRoot, string full, StringComparison comparison)
        {
            var current = full;
            while (!string.Equals(current, fullRoot, comparison))
            {
                FileSystemInfo info = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
                if (info.LinkTarget is not null)
                {
                    EnsureLinkStaysInside(fullRoot, full, info, comparison);
                }

                var parent = Path.GetDirectoryName(current);
                if (parent is null)
                {
                    break;
                }

                current = parent;
            }
        }

        private static void EnsureLinkStaysInside(string fullRoot, string full, FileSystemInfo link, StringComparison comparison)
        {
            FileSystemInfo? resolved;
            try
            {
                resolved = link.ResolveLinkTarget(returnFinalTarget: true);
            }
            catch (IOException)
            {
                throw new UnsafePathException($"Refusing unresolvable link. Root: {fullRoot} Path: {full} Link: {link.FullName}");
            }

            if (resolved is null)
            {
                throw new UnsafePathException($"Refusing unresolvable link. Root: {fullRoot} Path: {full} Link: {link.FullName}");
            }

            var target = Path.TrimEndingDirectorySeparator(resolved.FullName);
            if (!string.Equals(target, fullRoot, comparison) && !IsUnder(target, fullRoot, comparison))
            {
                throw new UnsafePathException($"Refusing link that leaves the test root. Root: {fullRoot} Path: {full} Link: {link.FullName} Target: {target}");
            }
        }
    }
}
