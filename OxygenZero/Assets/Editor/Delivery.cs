using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
namespace OxygenZero.Editor
{
    public static class Delivery
    {
        static void Build(BuildTarget target,string location,bool test=false)
        {
            string path=Path.GetFullPath("Builds/"+location);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if(!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))
                throw new InvalidOperationException("Falta el módulo de Unity para "+target);
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName=path,target=target,options=test?BuildOptions.Development:BuildOptions.None});
            Debug.Log($"OZ BUILD {target}: {result.summary.result}, {result.summary.totalErrors} errores, {result.summary.totalSize} bytes");
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Error de compilación");
        }
        [MenuItem("Oxygen Zero/Compilar/macOS")] public static void Mac()=>Build(BuildTarget.StandaloneOSX,"macOS/Oxygen Zero.app");
        [MenuItem("Oxygen Zero/Compilar/Windows x64")] public static void Windows()=>Build(BuildTarget.StandaloneWindows64,"Windows/Oxygen Zero.exe");
        [MenuItem("Oxygen Zero/Compilar/Android")] public static void Android()
        {
            EditorUserBuildSettings.buildAppBundle=false;
            Build(BuildTarget.Android,"Android/OxygenZero.apk");
        }
        public static void TestPlayer()=>Build(BuildTarget.StandaloneOSX,"QA/Prueba.app",true);
        public static void Validate(){ WorldBuilder.Bake(); Checks.Run(); TestPlayer(); }
    }
}
