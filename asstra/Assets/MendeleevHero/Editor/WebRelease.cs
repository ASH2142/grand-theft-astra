using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
public static class WebRelease
{
    const string Key="Street.PendingWebBuild";
    [MenuItem("Tools/Mendeleevsk/Build Web")]
    public static void Start(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.WebGL){Build();return;}
        SessionState.SetBool(Key,true);
        if(!EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.WebGL,BuildTarget.WebGL)){
            SessionState.SetBool(Key,false);Debug.LogError("WEBBUILD switch failed");
        }
    }
    [InitializeOnLoadMethod]
    static void Resume(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Ready;}
    static void Ready(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorUserBuildSettings.activeBuildTarget!=BuildTarget.WebGL)return;
        EditorApplication.update-=Ready;SessionState.SetBool(Key,false);Build();
    }
    static void Build(){
        const string page="Assets/WebGLTemplates/Street/";
        foreach(var file in new[]{"index.html","street.js","street.css"})
            if(!File.Exists(page+file)||new FileInfo(page+file).Length<100){Debug.LogError("WEBBUILD empty template file "+file);return;}
        Debug.Log("WEBBUILD starting");
        // Hashed names: a phone never mixes cached files of two releases.
        PlayerSettings.WebGL.nameFilesAsHashes=true;
        PlayerSettings.productName="Grand Theft Astra";
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback=true;
        PlayerSettings.WebGL.template="PROJECT:Street";
        var dir=Path.GetFullPath("WebRelease");
        if(Directory.Exists(dir+"/Build"))Directory.Delete(dir+"/Build",true);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/SampleScene.unity"},locationPathName=dir,
            target=BuildTarget.WebGL,options=BuildOptions.None});
        Debug.Log("WEBBUILD "+report.summary.result+" errors "+report.summary.totalErrors);
        foreach(var junk in Directory.GetDirectories(dir,"*DoNotShip"))Directory.Delete(junk,true);
        if(report.summary.result!=BuildResult.Succeeded)return;
        File.WriteAllText(Path.Combine(dir,".nojekyll"),"");
        // The page asks for its own style and script by content, so a cached old copy is never used.
        var index=Path.Combine(dir,"index.html");var html=File.ReadAllText(index);
        foreach(var file in new[]{"street.css","street.js"}){
            using var md5=System.Security.Cryptography.MD5.Create();
            var tag=System.BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(Path.Combine(dir,file)))).Replace("-","").Substring(0,10).ToLower();
            if(!html.Contains("\""+file+"\""))Debug.LogError("WEBBUILD no link to "+file);
            html=html.Replace("\""+file+"\"","\""+file+"?v="+tag+"\"");
        }
        File.WriteAllText(index,html);
    }
}
