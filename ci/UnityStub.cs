using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace UnityEngine
{
    /// <summary>Stands in for Unity in CI, so tests can find the files of the project without the Editor.</summary>
    internal static class Application
    {
        public static string streamingAssetsPath => AppContext.BaseDirectory;

        /// <summary>The Assets folder. Found from the place of this file, which is ci/UnityStub.cs.</summary>
        public static string dataPath =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile()), "..", "Unity", "Assets"));

        private static string ThisFile([CallerFilePath] string path = "") => path;
    }
}
