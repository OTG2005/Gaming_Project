#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Menu: Dragon Hunt > Build Erik Crouch + Crossbow   (also runs once by itself after compiling
/// if the crossbow override controller doesn't exist yet).
///
///  1. CROUCH: "Erik_Crouch" clip (axe sheet sprite 22), a "crouch" bool and a Crouch state in
///     Erik's Animator (Any State -> Crouch while crouch is true, back to Idle when false).
///     PlayerCrouch is added to the Erik prefab.
///  2. CROSSBOW SHEET: erik_crossbow.png is imported with the same size as the axe sheet
///     (pixels per unit) and the feet as pivot, so swapping sheets doesn't make Erik jump / shrink.
///  3. CROSSBOW CLIPS + "erik_crossbow.overrideController": the same Animator as the axe one,
///     every clip replaced by its crossbow version (crouch = crossbow sheet sprite 12, attack = shooting).
///  4. "Assets/prefab/ErikBolt.prefab": the bolt Erik shoots (Lab 9 PlayerBullet -> PlayerBolt).
/// </summary>
[InitializeOnLoad]
public static class ErikAnimationBuilder
{
    const string Dir          = "Assets/dragon hunt assests/characters/Eric-new/";
    const string AxeSheet     = Dir + "erik_spritesheet_v2.png";
    const string CrossSheet   = Dir + "erik_crossbow.png";
    const string BaseCtrl     = Dir + "erik_spritesheet_v2_0.controller";
    public const string CrossCtrl = Dir + "erik_crossbow.overrideController";
    const string CrossClipDir = Dir + "Crossbow/";
    const string ErikPrefab   = "Assets/prefab/erik_spritesheet_v2_0.prefab";
    public const string BoltPrefabPath = "Assets/prefab/ErikBolt.prefab";
    const string EnemyBolt    = "Assets/prefab/CrossbowBolt.prefab";

    // axe idle frame: 434 px tall, centre pivot -> feet are 217 px under the pivot
    const float AxeFeet = 217f;
    const float AxeIdleHeight = 434f;

    static ErikAnimationBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(CrossCtrl) == null &&
                AssetDatabase.LoadAssetAtPath<Texture2D>(CrossSheet) != null)
                Build();
        };
    }

    [MenuItem("Dragon Hunt/Build Erik Crouch + Crossbow")]
    public static void Build()
    {
        var log = new List<string>();
        FixCrossbowImport(log);
        FixAxeCrouchPivot(log);

        var axe   = Sprites(AxeSheet, "erik_spritesheet_v2_");
        var cross = Sprites(CrossSheet, "erik_crossbow_");
        if (axe.Count == 0 || cross.Count == 0) { Debug.LogError("Erik builder: a sprite sheet is not sliced."); return; }

        // ---------------------------------------------------------------- 1. crouch (axe)
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseCtrl);
        if (ctrl == null) { Debug.LogError("Erik builder: " + BaseCtrl + " not found."); return; }
        var crouchClip = MakeClip(Dir + "Erik_Crouch.anim", true, (axe[22], 0f), (axe[22], 0.2f));
        AddCrouchState(ctrl, crouchClip, log);

        // ---------------------------------------------------------------- 3. crossbow clips
        if (!AssetDatabase.IsValidFolder(Dir + "Crossbow")) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Crossbow");
        var replace = new Dictionary<string, AnimationClip>
        {
            // original clip name -> crossbow version (lengths close to the axe ones)
            { "anim",   MakeClip(CrossClipDir + "Erik_CB_Idle.anim",   true,  (cross[0], 0f), (cross[1], 0.25f), (cross[2], 0.5f), (cross[3], 0.75f), (cross[3], 1f)) },
            { "Run",    MakeClip(CrossClipDir + "Erik_CB_Run.anim",    true,  (cross[4], 0f), (cross[5], 0.125f), (cross[6], 0.25f), (cross[7], 0.375f), (cross[7], 0.5f)) },
            { "Jump",   MakeClip(CrossClipDir + "Erik_CB_Jump.anim",   false, (cross[13], 0f), (cross[14], 0.2f), (cross[15], 0.45f), (cross[15], 1.5f)) },
            { "fall",   MakeClip(CrossClipDir + "Erik_CB_Fall.anim",   false, (cross[16], 0f), (cross[17], 0.25f), (cross[18], 0.5f), (cross[18], 0.6f)) },
            { "hit",    MakeClip(CrossClipDir + "Erik_CB_Shoot.anim",  false, (cross[20], 0f), (cross[21], 0.1f), (cross[22], 0.2f), (cross[23], 0.4f), (cross[23], 0.5f)) },
            { "damage", MakeClip(CrossClipDir + "Erik_CB_Damage.anim", false, (cross[24], 0f), (cross[25], 0.111f), (cross[26], 0.222f), (cross[27], 0.333f), (cross[27], 0.4f)) },
            { "Erik_Crouch", MakeClip(CrossClipDir + "Erik_CB_Crouch.anim", true, (cross[12], 0f), (cross[12], 0.2f)) },
        };
        // same looping as the axe clips
        foreach (var c in ctrl.animationClips.Distinct())
            if (replace.TryGetValue(c.name, out var cb))
            {
                var s = AnimationUtility.GetAnimationClipSettings(cb);
                s.loopTime = AnimationUtility.GetAnimationClipSettings(c).loopTime;
                AnimationUtility.SetAnimationClipSettings(cb, s);
            }

        var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(CrossCtrl);
        if (over == null)
        {
            over = new AnimatorOverrideController(ctrl);
            AssetDatabase.CreateAsset(over, CrossCtrl);
        }
        over.runtimeAnimatorController = ctrl;
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        over.GetOverrides(pairs);
        int replaced = 0;
        for (int i = 0; i < pairs.Count; i++)
            if (pairs[i].Key != null && replace.TryGetValue(pairs[i].Key.name, out var cb))
            { pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, cb); replaced++; }
        over.ApplyOverrides(pairs);
        EditorUtility.SetDirty(over);
        log.Add("erik_crossbow.overrideController: " + replaced + "/" + pairs.Count + " clips replaced by crossbow clips");

        // ---------------------------------------------------------------- 4. bolt prefab
        BuildBoltPrefab(log);

        // ---------------------------------------------------------------- crouch script on the Erik prefab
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
        Debug.Log("<b>Erik crouch + crossbow built</b>\n - " + string.Join("\n - ", log));
    }

    // ==================================================================== importer fixes
    /// Crossbow sheet: same size as the axe sheet, pivot under the feet.
    static void FixCrossbowImport(List<string> log)
    {
        var imp = AssetImporter.GetAtPath(CrossSheet) as TextureImporter;
        if (imp == null) return;
        var sheet = imp.spritesheet;
        var idle = sheet.FirstOrDefault(s => s.name == "erik_crossbow_0");
        if (idle.rect.height <= 0f) return;
        float ppu = 100f * idle.rect.height / AxeIdleHeight;    // crossbow idle as tall as axe idle
        float feet = AxeFeet * ppu / 100f;                       // feet distance under the pivot, in crossbow pixels
        bool changed = Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.01f;
        for (int i = 0; i < sheet.Length; i++)
        {
            var p = new Vector2(0.5f, Mathf.Clamp01(feet / sheet[i].rect.height));
            if (sheet[i].alignment != (int)SpriteAlignment.Custom || (sheet[i].pivot - p).sqrMagnitude > 1e-6f) changed = true;
            sheet[i].alignment = (int)SpriteAlignment.Custom;
            sheet[i].pivot = p;
        }
        if (!changed) return;
        imp.spritePixelsPerUnit = ppu;
        imp.spritesheet = sheet;
        imp.SaveAndReimport();
        log.Add("erik_crossbow.png: pixels per unit " + ppu.ToString("0.#") + ", pivots at the feet (same size / position as the axe sheet)");
    }

    /// Axe sprite 22 (the squat) gets its feet on the ground like the standing frames.
    static void FixAxeCrouchPivot(List<string> log)
    {
        var imp = AssetImporter.GetAtPath(AxeSheet) as TextureImporter;
        if (imp == null) return;
        var sheet = imp.spritesheet;
        int i = System.Array.FindIndex(sheet, s => s.name == "erik_spritesheet_v2_22");
        if (i < 0) return;
        var p = new Vector2(0.5f, Mathf.Clamp01(AxeFeet / sheet[i].rect.height));
        if (sheet[i].alignment == (int)SpriteAlignment.Custom && (sheet[i].pivot - p).sqrMagnitude < 1e-6f) return;
        sheet[i].alignment = (int)SpriteAlignment.Custom;
        sheet[i].pivot = p;
        imp.spritesheet = sheet;
        imp.SaveAndReimport();
        log.Add("erik_spritesheet_v2_22: pivot moved so the crouch stands on the ground");
    }

    // ==================================================================== animator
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

    // ==================================================================== helpers
    static Dictionary<int, Sprite> Sprites(string path, string prefix)
    {
        var d = new Dictionary<int, Sprite>();
        foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
            if (s.name.StartsWith(prefix) && int.TryParse(s.name.Substring(prefix.Length), out int i)) d[i] = s;
        return d;
    }

    static AnimationClip MakeClip(string path, bool loop, params (Sprite sprite, float time)[] keys)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = 60f;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var frames = keys.Select(k => new ObjectReferenceKeyframe { time = k.time, value = k.sprite }).ToArray();
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void BuildBoltPrefab(List<string> log)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BoltPrefabPath) != null) return;
        var enemyBolt = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyBolt);
        var enemySr = enemyBolt != null ? enemyBolt.GetComponent<SpriteRenderer>() : null;

        var go = new GameObject("ErikBolt");
        var sr = go.AddComponent<SpriteRenderer>();
        if (enemySr != null)
        {
            sr.sprite = enemySr.sprite;
            sr.sortingLayerID = enemySr.sortingLayerID;
            sr.sortingOrder = enemySr.sortingOrder;
            go.transform.localScale = enemyBolt.transform.localScale;
        }
        else sr.sprite = Resources.Load<Sprite>("crossbow_arrow");
        sr.color = new Color(1f, 0.95f, 0.8f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var bolt = go.AddComponent<PlayerBolt>();
        bolt.groundLayer = LayerMask.GetMask("Ground");
        PrefabUtility.SaveAsPrefabAsset(go, BoltPrefabPath);
        Object.DestroyImmediate(go);
        log.Add("ErikBolt prefab saved: " + BoltPrefabPath);
    }
}
#endif
