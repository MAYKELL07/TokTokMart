using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GokilKisah.Editor
{
    public static class AndroidBuild
    {
        public static bool IsBuildingPlayer {get;private set;}
        const string DefaultOutput = "Builds/Android/TokTokMart.apk";
        [Serializable] class Toolchain {public string sdk;public string ndk;public string jdk;}
        static void ConfigureToolchain()
        {
            const string path="Tools/android-toolchain.local.json";
            if(!File.Exists(path))return;
            var config=JsonUtility.FromJson<Toolchain>(File.ReadAllText(path));
            var type=Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
            if(type==null)throw new InvalidOperationException("Restart Unity to load the newly installed Android module");
            foreach(var pair in new[]{("sdkRootPath",config.sdk),("ndkRootPath",config.ndk),("jdkRootPath",config.jdk)})
            {
                if(!Directory.Exists(pair.Item2))throw new DirectoryNotFoundException(pair.Item2);
                type.GetProperty(pair.Item1).SetValue(null,pair.Item2);
            }
        }
        public static void MenuBuild()=>Build(DefaultOutput);
        public static string Build(string path)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first");
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))throw new InvalidOperationException("Android Build Support module is required");
            ConfigureToolchain();
            PlayerSettings.companyName="TokTokMart";PlayerSettings.productName="TokTokMart";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.toktokmart.demo");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore=false;
            EditorUserBuildSettings.buildAppBundle=false;Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport report;
            IsBuildingPlayer=true;
            try
            {
                report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=new[]{TokMartProjectPaths.MainScene},locationPathName=path,
                    target=BuildTarget.Android,options=BuildOptions.None});
            }
            finally {IsBuildingPlayer=false;}
            string result=report.summary.result+" / "+report.summary.totalErrors+" errors / "+report.summary.totalSize+" bytes";
            string reportDirectory=Path.Combine("Verification/Builds",PlayerSettings.bundleVersion);
            Directory.CreateDirectory(reportDirectory);File.WriteAllText(Path.Combine(reportDirectory,"build-result.txt"),result);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(result);
            return result;
        }
        public static void BatchBuild()
        {
            string path=DefaultOutput;
            string[] args=Environment.GetCommandLineArgs();
            int output=Array.IndexOf(args,"-buildOutput");
            if(output>=0&&output+1<args.Length)path=args[output+1];
            Build(path);
        }
    }
}
