using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveDiagnostics
{
    [MenuItem("Tools/REFACTORY/Day 16/Validate Save System")]
    public static void Validate()
    {
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1)
                throw new InvalidOperationException("Open LevelScene alone in Edit Mode.");
            var saves=SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root=>root.GetComponentsInChildren<RefactorySaveV030>(true)).ToArray();
            if(saves.Length!=1)throw new InvalidOperationException("Expected one checkpoint component.");
            var s=saves[0];
            if(!s.CheckSetup(out var info) || !s.CheckPolicy(out info))throw new InvalidOperationException(info);
            var report="Day 16 static checks only / "+info+"\n"+s.InspectFiles();
            if(report.Contains("INVALID /"))Debug.LogWarning(report,s);
            else Debug.Log(report,s);
        }
        catch(Exception ex){Debug.LogError("Day 16 static diagnostics / "+ex.Message);}
    }
}
