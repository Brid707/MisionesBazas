using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace TestSupport
{
    internal static class RepositoryPathResolver
    {
        internal static string ResolveFile(string[] relativeSegments, [CallerFilePath] string callerFilePath = "")
        {
            string resolvedPath = TryResolveFromDirectory(Path.GetDirectoryName(callerFilePath), relativeSegments)
                ?? TryResolveFromDirectory(TestContext.CurrentContext.TestDirectory, relativeSegments)
                ?? TryResolveFromDirectory(Environment.CurrentDirectory, relativeSegments);
            return resolvedPath;
        }

        private static string TryResolveFromDirectory(string startDirectory, string[] relativeSegments)
        {
            string resolvedPath = null;
            if (!string.IsNullOrWhiteSpace(startDirectory))
            {
                var directory = new DirectoryInfo(startDirectory);
                while (directory != null && resolvedPath == null)
                {
                    string candidate = Path.Combine(new[] { directory.FullName }.Concat(relativeSegments).ToArray());
                    if (File.Exists(candidate))
                    {
                        resolvedPath = candidate;
                    }

                    directory = directory.Parent;
                }
            }

            return resolvedPath;
        }
    }
}
