using System;
using System.IO;

namespace Higurashi.IOS.Data
{
    public enum DataPackInstallState
    {
        /// <summary>No manifest: nothing was installed.</summary>
        Missing,
        /// <summary>Manifest plus the startup script exist.</summary>
        Ready,
        /// <summary>A manifest exists but the VM cannot start from this install.</summary>
        Incomplete
    }

    /// <summary>
    /// Cheap (a handful of <c>File.Exists</c> calls, no hashing) probe of an
    /// installed data pack. Full SHA-256 verification stays in the import
    /// pipeline; this only decides whether launching the VM can even begin.
    /// </summary>
    public static class DataPackInstallInspector
    {
        public const string ManifestFileName = "manifest.json";
        public const string StartupScriptFileName = "init.mg";

        // Same cascade as the runtime script repository.
        private static readonly string[] ScriptDirectories =
        {
            "CompiledChineseScripts",
            "CompiledUpdateScripts",
            "CompiledScripts"
        };

        public static DataPackInstallState Inspect(string installRoot)
        {
            return Inspect(installRoot, File.Exists);
        }

        public static DataPackInstallState Inspect(string installRoot, Func<string, bool> fileExists)
        {
            if (string.IsNullOrEmpty(installRoot))
            {
                return DataPackInstallState.Missing;
            }
            if (fileExists == null)
            {
                throw new ArgumentNullException(nameof(fileExists));
            }

            if (!fileExists(Path.Combine(installRoot, ManifestFileName)))
            {
                return DataPackInstallState.Missing;
            }

            var streamingAssets = Path.Combine(installRoot, "StreamingAssets");
            for (var i = 0; i < ScriptDirectories.Length; i++)
            {
                var candidate = Path.Combine(
                    Path.Combine(streamingAssets, ScriptDirectories[i]), StartupScriptFileName);
                if (fileExists(candidate))
                {
                    return DataPackInstallState.Ready;
                }
            }
            return DataPackInstallState.Incomplete;
        }
    }
}
