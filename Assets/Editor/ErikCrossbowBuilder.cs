#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Menu: Dragon Hunt > Build Erik Crossbow   (also runs once by itself after compiling if the
/// crossbow override controller doesn't exist yet).
///
///  1. CROSSBOW SHEET: erik_crossbow.png is imported with the same size as the axe sheet (pixels per
///     unit) and the feet as pivot, so switching sheets doesn't make Erik grow, shrink or jump.
///  2. CROSSBOW CLIPS + "erik_crossbow.overrideController": every clip of Erik's Animator has a crossbow
///     version (idle, run, jump, fall, shoot, hurt, crouch = crossbow sheet sprite 12). PlayerWeapon swaps
///     the clips when Erik switches between the axe and the crossbow.
///  3. "Assets/prefab/ErikBolt.prefab": the bolt Erik shoots (Lab 9 PlayerBullet -> PlayerBolt).
/// </summary>
[InitializeOnLoad]
public static class ErikCrossbowBuilder
{
    const string Dir          = "Assets/dragon hunt assests/characters/Eric-new/";
    const string CrossSheet   = Dir + "erik_crossbow.png";
    const string BaseCtrl     = Dir + "erik_spritesheet_v2_0.controller";
    public const string CrossCtrl = Dir + "erik_crossbow.overrideController";
    const string CrossClipDir = Dir + "Crossbow/";
    public const string BoltPrefabPath = "Assets/prefab/ErikBolt.prefab";
    const string EnemyBolt    = "Assets/prefab/CrossbowBolt.prefab";

    // axe idle frame: 434 px tall, centre pivot, 100 pixels per unit -> the feet are 2.17 units under the pivot
    const float AxeFeetUnits = 2.17f;
    const float AxeIdleHeightUnits = 4.34f;

    static ErikCrossbowBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(CrossCtrl) == null &&
                AssetDatabase.LoadAssetAtPath<Texture2D>(CrossSheet) != null)
                Build();
        };
    }

    [MenuItem("Dragon Hunt/Build Erik Crossbow")]
    public static void Build()
    {
        var log = new List<string>();

        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseCtrl);
        if (ctrl == null) { Debug.LogError("Erik crossbow builder: " + BaseCtrl + " not found."); return; }
        if (!ctrl.layers[0].stateMachine.states.Any(s => s.state.name == "Crouch")) ErikCrouchBuilder.Build();   // the crouch clip is overridden too

        FixCrossbowImport(log);

        var cross = Sprites(CrossSheet, "erik_crossbow_");
        if (cross.Count < 28) { Debug.LogError("Erik crossbow builder: the crossbow sheet is not sliced in 28 sprites."); return; }

        // ---------------------------------------------------------------- crossbow clips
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

        BuildBoltPrefab(log);

        AssetDatabase.SaveAssets();
        Debug.Log("<b>Erik crossbow built</b>\n - " + string.Join("\n - ", log));
    }

    // ==================================================================== importer fix
    /// Crossbow sheet: same size as the axe sheet, pivot under the feet.
    static void FixCrossbowImport(List<string> log)
    {
        var imp = AssetImporter.GetAtPath(CrossSheet) as TextureImporter;
        if (imp == null) return;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        if (provider == null) return;
        provider.InitSpriteEditorDataProvider();
        var rects = provider.GetSpriteRects();
        int idleIndex = System.Array.FindIndex(rects, r => r.name == "erik_crossbow_0");
        if (idleIndex < 0 || rects[idleIndex].rect.height <= 0f) return;

        float ppu = 100f * rects[idleIndex].rect.height / (AxeIdleHeightUnits * 100f);   // the crossbow idle is as tall as the axe idle
        float feetPixels = AxeFeetUnits * ppu;                                            // feet distance under the pivot, in crossbow pixels

        bool changed = Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.01f;
        for (int i = 0; i < rects.Length; i++)
        {
            var p = new Vector2(0.5f, Mathf.Clamp01(feetPixels / rects[i].rect.height));
            if (rects[i].alignment != SpriteAlignment.Custom || (rects[i].pivot - p).sqrMagnitude > 1e-6f) changed = true;
            rects[i].alignment = SpriteAlignment.Custom;
            rects[i].pivot = p;
        }
        if (!changed) return;

        imp.spritePixelsPerUnit = ppu;
        imp.SaveAndReimport();
        // (the importer is re-read, then the pivots are written)
        provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        provider.Apply();
        imp.SaveAndReimport();
        log.Add("erik_crossbow.png: pixels per unit " + ppu.ToString("0.#") + ", pivots at the feet (same size / position as the axe sheet)");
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
