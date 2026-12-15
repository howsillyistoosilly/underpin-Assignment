using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace UnderpinSlot.Editor
{
    /// <summary>
    /// Batch-mode and menu helper for producing a clean WebGL build in /Build/WebGL.
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutputPath = "Build/WebGL";

        [MenuItem("Underpin Slot/Build WebGL")]
        public static void BuildWebGL()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.productName = "Underpin Slot Machine";
            PlayerSettings.companyName = "UnderpinCandidate";

            if (!Directory.Exists(OutputPath))
            {
                Directory.CreateDirectory(OutputPath);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainSlotGame.unity" },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception($"WebGL build failed with result: {report.summary.result}");
            }

            Debug.Log($"[WebGLBuilder] WebGL build succeeded at {Path.GetFullPath(OutputPath)} ({report.summary.totalSize / (1024f * 1024f):0.0} MB)");
        }
    }
}
