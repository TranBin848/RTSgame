using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
static class AnimateMenuTrees
{
    const string Marker="Temp/AnimateMenuTrees-Run", Log="Temp/AnimateMenuTrees-Test.txt", Key="AnimateMenuTrees.Test";
    static AnimateMenuTrees()
    {
        EditorApplication.delayCall+=Run;
        EditorApplication.playModeStateChanged+=mode=>
        {
            if(mode!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
            SessionState.SetBool(Key,false);
            var trees=Resources.FindObjectsOfTypeAll<Image>().Where(i=>i.gameObject.scene.isLoaded&&i.name.IndexOf("pine", StringComparison.OrdinalIgnoreCase) >= 0&&i.gameObject.scene.name=="MainMenu").ToArray();
            var frames=trees.ToDictionary(i=>i,i=>new HashSet<int>());
            double start=EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction check=null;
            check=()=>{
                foreach(var tree in trees)if(tree!=null&&tree.sprite!=null)frames[tree].Add(tree.sprite.GetInstanceID());
                if(EditorApplication.timeSinceStartup-start<2)return;
                bool passed=trees.Length==6&&frames.Values.All(values=>values.Count>=2);
                File.AppendAllText(Log,"\n"+(passed?"PASS":"FAIL")+" Play animation: "+string.Join(", ",frames.Select(pair=>pair.Key.name+"="+pair.Value.Count+" distinct frames")));
                EditorApplication.update-=check;EditorApplication.isPlaying=false;
            };
            EditorApplication.update+=check;
        };
    }
    static void Run()
    {
        if(!File.Exists(Marker))return;File.Delete(Marker);
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit Mode required");
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/TerrainObjects/Tree1Idle.anim");
            var binding=AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b=>b.propertyName=="m_Sprite");
            var frames=AnimationUtility.GetObjectReferenceCurve(clip,binding).Select(k=>k.value as Sprite).ToArray();
            var landscape=GameObject.Find("Vinland Landscape");
            var trees=landscape.transform.Cast<Transform>().Select(t=>t.GetComponent<Image>())
                .Where(i=>i!=null&&i.sprite!=null&&i.sprite.texture==frames[0].texture).ToArray();
            if(trees.Length!=6||frames.Length!=8)throw new Exception($"Unexpected trees {trees.Length}/frames {frames.Length}");
            for(int i=0;i<trees.Length;i++)
            {
                var actor=trees[i].GetComponent<MenuVignetteActor>()??Undo.AddComponent<MenuVignetteActor>(trees[i].gameObject);
                var data=new SerializedObject(actor);var array=data.FindProperty("m_Frames");array.arraySize=frames.Length;
                for(int j=0;j<frames.Length;j++)array.GetArrayElementAtIndex(j).objectReferenceValue=frames[j];
                data.FindProperty("m_FramesPerSecond").floatValue=frames.Length/clip.length;
                data.FindProperty("m_Offset").floatValue=i*.137f;
                data.FindProperty("m_Travel").vector2Value=Vector2.zero;
                data.ApplyModifiedProperties();
            }
            EditorSceneManager.MarkSceneDirty(landscape.scene);EditorSceneManager.SaveScene(landscape.scene);
            File.WriteAllText(Log,$"Saved {trees.Length} menu trees with {frames.Length} frames from Tree1Idle, {frames.Length/clip.length} fps, staggered phase.");
            Selection.activeGameObject=trees[0].gameObject;
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        catch(Exception e){File.WriteAllText(Log,e.ToString());}
    }
}
