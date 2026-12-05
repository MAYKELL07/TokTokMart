using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace GokilKisah.Editor
{
    public static class PlaytestBuild
    {
        public static void BuildWeb() => Build(BuildTarget.WebGL);
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64);

        static void Build(BuildTarget target)
        {
            var arguments = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(arguments, "-buildOutput") + 1;
            if (outputIndex == 0 || outputIndex >= arguments.Length)
                throw new BuildFailedException("Pass -buildOutput with the destination path.");

            string destination = Path.GetFullPath(arguments[outputIndex]);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { TokMartProjectPaths.MainScene },
                locationPathName = destination,
                target = target,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build ended with {report.summary.result} and {report.summary.totalErrors} errors.");
        }
    }
}
