using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RhythmWitchClone.Gameplay;

namespace RhythmWitchClone.EditorTools
{
    public static class ForestCollisionSetup
    {
        public static readonly string[] Scenes = { "Tutorial", "Tutorial Level", "SafeZone", "Stage2", "Stage3", "Stage4", "Stage5" };
        [MenuItem("Tools/Rhythmancy/Configure Forest Collisions")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string name in Scenes)
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
                    var root = GameObject.Find("Handdrawn Forest Map");
                    if (root == null) throw new Exception("Missing forest: " + name);
                    int count = 0;
                    foreach (Transform prop in root.transform)
                    {
                        var drawing = prop.Find("Drawing");
                        var renderer = drawing == null ? null : drawing.GetComponent<SpriteRenderer>();
                        if (renderer == null || renderer.sprite == null) continue;
                        var size = Vector3.Scale(renderer.sprite.bounds.size, drawing.lossyScale);
                        ForestPropPhysics.Configure(prop.gameObject, renderer.sprite.name, size.y, size.x);
                        count++;
                    }
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log($"FOREST_COLLISION_SETUP: {name}, {count} props configured");
                }
                AssetDatabase.SaveAssets();
            }
            finally { if (!Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(previous); }
        }
    }
}
