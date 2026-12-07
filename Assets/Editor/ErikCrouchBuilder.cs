#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Menu: Dragon Hunt > Build Erik Crouch   (also runs once by itself after compiling if Erik's
/// Animator has no "Crouch" state yet).
///
///  - "Erik_Crouch" clip: axe sheet sprite 22 (the squat)
///  - a "crouch" bool + a Crouch state in Erik's Animator (Any State -> Crouch while crouch is true,
///    back to the idle state when it is false)
///  - sprite 22 gets its pivot under the feet, so the squat stands on the ground like the other frames
///  - PlayerCrouch (S / Down Arrow) is added to the Erik prefab
/// </summary>
[InitializeOnLoad]
public static class ErikCrouchBuilder
{
    const string Dir        = "Assets/dragon hunt assests/characters/Eric-new/";
    const string AxeSheet   = Dir + "erik_spritesheet_v2.png";
    const string BaseCtrl   = Dir + "erik_spritesheet_v2_0.controller";
    const string ErikPrefab = "Assets/prefab/erik_spritesheet_v2_0.prefab";

    // axe idle frame: 434 px tall, centre pivot -> the feet are 217 px under the pivot
    const float AxeFeet = 217f;

    static ErikCrouchBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseCtrl);
            if (ctrl != null && !ctrl.layers[0].stateMachine.states.Any(s => s.state.name == "Crouch")) Build();
        };
    }

    [MenuItem("Dragon Hunt/Build Erik Crouch")]
    public static void Build()
    {
        var log = new List<string>();
        FixAxeCrouchPivot(log);

        var sprite22 = AssetDatabase.LoadAllAssetsAtPath(AxeSheet).OfType<Sprite>().FirstOrDefault(s => s.name == "erik_spritesheet_v2_22");
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseCtrl);
        if (sprite22 == null || ctrl == null) { Debug.LogError("Erik crouch builder: sprite 22 or " + BaseCtrl + " not found."); return; }

        var clip = MakeClip(Dir + "Erik_Crouch.anim", sprite22);
        AddCrouchState(ctrl, clip, log);

        var root = PrefabUtility.LoadPrefabContents(ErikPrefab);
        if (root != null)
        {
            var pc = root.GetComponent<PlayerCrouch>();
            if (pc == null) { pc = root.AddComponent<PlayerCrouch>(); log.Add("PlayerCrouch added to the Erik prefab"); }
            pc.groundLayer = LayerMask.GetMask("Ground");
            PrefabUtility.SaveAsPrefabAsset(root, ErikPrefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("<b>Erik crouch built</b>\n - " + string.Join("\n - ", log));
    }

    /// Axe sprite 22 (the squat) gets its feet on the ground like the standing frames.
    static void FixAxeCrouchPivot(List<string> log)
    {
        var imp = AssetImporter.GetAtPath(AxeSheet) as TextureImporter;
        if (imp == null) return;
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        if (provider == null) return;
        provider.InitSpriteEditorDataProvider();
        var rects = provider.GetSpriteRects();
        int i = System.Array.FindIndex(rects, r => r.name == "erik_spritesheet_v2_22");
        if (i < 0) return;
        var p = new Vector2(0.5f, Mathf.Clamp01(AxeFeet / rects[i].rect.height));
        if (rects[i].alignment == SpriteAlignment.Custom && (rects[i].pivot - p).sqrMagnitude < 1e-6f) return;
        rects[i].alignment = SpriteAlignment.Custom;
        rects[i].pivot = p;
        provider.SetSpriteRects(rects);
        provider.Apply();
        imp.SaveAndReimport();
        log.Add("erik_spritesheet_v2_22: pivot moved so the crouch stands on the ground");
    }

    static void AddCrouchState(AnimatorController ctrl, AnimationClip clip, List<string> log)
    {
        if (!ctrl.parameters.Any(p => p.name == "crouch"))
            ctrl.AddParameter("crouch", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var crouch = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Crouch");
        if (crouch == null)
        {
            crouch = sm.AddState("Crouch", new Vector3(500f, 350f, 0f));
            var into = sm.AddAnyStateTransition(crouch);
            into.AddCondition(AnimatorConditionMode.If, 0f, "crouch");
            into.hasExitTime = false; into.duration = 0f; into.canTransitionToSelf = false;

            var idle = sm.defaultState;
            if (idle != null)
            {
                var back = crouch.AddTransition(idle);
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, "crouch");
                back.hasExitTime = false; back.duration = 0f;
            }
            log.Add("Erik's Animator: 'crouch' bool + Crouch state added");
        }
        crouch.motion = clip;
        EditorUtility.SetDirty(ctrl);
    }

    static AnimationClip MakeClip(string path, Sprite sprite)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = 60f;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var frames = new[]
        {
            new ObjectReferenceKeyframe { time = 0f,   value = sprite },
            new ObjectReferenceKeyframe { time = 0.2f, value = sprite },
        };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        EditorUtility.SetDirty(clip);
        return clip;
    }
}
#endif
