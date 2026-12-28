using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System.Linq;

internal static class HeroBuilder
{
    const string Folder = "Assets/MendeleevHero/";
    [MenuItem("Tools/Mendeleevsk/Create Hero Prefab")]
    static void Build()
    {
        string file = Folder + "Hero.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(file);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.SaveAndReimport();
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips) { clip.name = "Walk"; clip.loopTime = true; }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        var walk = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().First(c => c.name == "Walk");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Hero.png");
        mat.SetFloat("_Smoothness", 0.23f);
        AssetDatabase.CreateAsset(mat, AssetDatabase.GenerateUniqueAssetPath(Folder + "Hero.mat"));
        var controller = AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(Folder + "Hero.controller"));
        controller.AddMotion(walk);
        var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(file));
        try {
            foreach (var renderer in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.sharedMaterial = mat;
            var animator = hero.GetComponent<Animator>() ?? hero.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            Selection.activeObject = PrefabUtility.SaveAsPrefabAsset(hero, AssetDatabase.GenerateUniqueAssetPath(Folder + "Hero.prefab"));
            AssetDatabase.SaveAssets();
        } finally { Object.DestroyImmediate(hero); }
    }
}
