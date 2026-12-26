using System;

namespace UnityEngine
{
    /// <summary>Stands in for Unity in CI, so tests can find StreamingAssets without the Editor.</summary>
    internal static class Application
    {
        public static string streamingAssetsPath => AppContext.BaseDirectory;
    }
}
