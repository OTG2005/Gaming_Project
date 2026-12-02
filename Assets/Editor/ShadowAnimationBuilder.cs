#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Builds Shadow's animation clips, his Animator Controller and a ready-to-use Shadow prefab
/// from shadow_spritesheet.png (menu: Dragon Hunt > Build Shadow Animations).
/// It also runs once by itself after the scripts compile if shadow.controller doesn't exist yet.
///
/// Sprite sheet rows (4 frames each, shadow_spritesheet_N):
///   0-3   standing (idle)          4-7   running            8-11  skid / stop (dust)
///   12-15 crouch + leap (jump)     16-18 flying / falling   19    landing
///   20-23 rear up, roar, FIRE, recover (breath attack)
///   24    hurt                     25    knocked down (defeat)  26-27 getting up
///
/// Same set-up as Lab 3: Speed / Height / Grounded parameters, a "Jumping Motion" blend tree on
/// Height (Fall = -1, Jump = 1), no exit time and 0 transition duration on the movement arrows.
/// </summary>
[InitializeOnLoad]
public static class ShadowAnimationBuilder
{
    const string Dir        = "Assets/dragon hunt assests/characters/shadow/";
    const string Sheet      = Dir + "shadow_spritesheet.png";
    const string Controller = Dir + "shadow.controller";
    const string Prefab     = "Assets/prefab/Shadow.prefab";

    static ShadowAnimationBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller) == null &&
                AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet) != null)
                Build();
        };
    }

    [MenuItem("Dragon Hunt/Build Shadow Animations")]
    public static void Build()
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>()
                                   .ToDictionary(s => s.name, s => s);
        Sprite S(int i) { sprites.TryGetValue("shadow_spritesheet_" + i, out var sp); return sp; }
        if (S(0) == null) { Debug.LogError("Shadow: sprite sheet is not sliced (" + Sheet + ")"); return; }

        // ---- clips: (frame, time) keys; the last time is where the clip ends
        var idle   = Clip("Shadow_Idle",   true,  Even(S, new[] { 0, 1, 2, 3 }, 0.18f));
        var run    = Clip("Shadow_Run",    true,  Even(S, new[] { 4, 5, 6, 7 }, 0.1f));
        var stop   = Clip("Shadow_Stop",   false, Even(S, new[] { 8, 9, 10, 11 }, 0.08f));
        var jump   = Clip("Shadow_Jump",   false, Even(S, new[] { 13, 14, 15 }, 0.12f));
        var fall   = Clip("Shadow_Fall",   true,  Even(S, new[] { 16, 17, 18 }, 0.14f));
        var land   = Clip("Shadow_Land",   false, Even(S, new[] { 19 }, 0.15f));
        // timings match Shadow.cs: breath wind-up 0.6 s, flame 0.6 s
        var breath = Clip("Shadow_Breath", false, Keys(S, (20, 0f), (21, 0.3f), (22, 0.6f), (23, 1.2f)), 1.4f);
        // pounce wind-up 0.35 s (crouch), then the leap
        var pounce = Clip("Shadow_Pounce", false, Keys(S, (12, 0f), (13, 0.35f), (14, 0.5f), (15, 0.65f)), 0.9f);
        var hurt   = Clip("Shadow_Hurt",   false, Keys(S, (24, 0f)), 0.35f);
        var defeat = Clip("Shadow_Defeat", false, Keys(S, (24, 0f), (25, 0.2f)), 0.5f);
        var getUp  = Clip("Shadow_GetUp",  false, Even(S, new[] { 26, 27 }, 0.2f));

        // ---- animator controller
        AssetDatabase.DeleteAsset(Controller);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(Controller);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Height", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Breath", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Pounce", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        var ps = ctrl.parameters;            // (a copy - change it, then write it back)
        foreach (var p in ps) if (p.name == "Grounded") p.defaultBool = true;
        ctrl.parameters = ps;

        var sm = ctrl.layers[0].stateMachine;
        var sIdle   = State(sm, "Idle", idle, new Vector3(300, 0));
        var sRun    = State(sm, "Run", run, new Vector3(550, 0));
        var sStop   = State(sm, "Stop", stop, new Vector3(550, 90));
        var sBreath = State(sm, "Breath", breath, new Vector3(50, 200));
        var sPounce = State(sm, "Pounce", pounce, new Vector3(300, 200));
        var sHurt   = State(sm, "Hurt", hurt, new Vector3(550, 200));
        var sDefeat = State(sm, "Defeat", defeat, new Vector3(800, 200));
        sm.defaultState = sIdle;

        // Lab 3 Exercise #09 - "Jumping Motion" blend tree on Height
        var air = ctrl.CreateBlendTreeInController("JumpingMotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Height";
        tree.useAutomaticThresholds = false;
        tree.AddChild(fall, -1f);
        tree.AddChild(jump, 1f);
        MoveState(sm, air, new Vector3(300, -110));

        // movement (no exit time, 0 duration - Lab 3 "Important Note")
        Go(sIdle, sRun, c => c.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed"));
        Go(sRun, sStop, c => c.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed"));
        Go(sStop, sRun, c => c.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed"));
        Exit(sStop, sIdle);
        foreach (var from in new[] { sIdle, sRun, sStop })
            Go(from, air, c => c.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"));
        Go(air, sIdle, c => c.AddCondition(AnimatorConditionMode.If, 0, "Grounded"));

        // abilities (Any State, like the other characters' attacks)
        Any(sm, sBreath, c => c.AddCondition(AnimatorConditionMode.If, 0, "Breath"));
        Any(sm, sPounce, c => c.AddCondition(AnimatorConditionMode.If, 0, "Pounce"));
        Any(sm, sHurt,   c => c.AddCondition(AnimatorConditionMode.If, 0, "Hit"));
        Any(sm, sDefeat, c => c.AddCondition(AnimatorConditionMode.If, 0, "Dead"));
        Exit(sBreath, sIdle);
        Exit(sHurt, sIdle);
        // pounce: after the leap, land (grounded) or keep the flying pose (still in the air)
        var pl = Exit(sPounce, sIdle); pl.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        var pa = Exit(sPounce, air);   pa.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        BuildPrefab(ctrl, S(0));
        AssetDatabase.SaveAssets();
        Debug.Log("<b>Shadow</b>: animations + " + Controller + " + " + Prefab + " built. (unused extra clips: " +
                  land.name + ", " + getUp.name + ")");
    }

    // ============================================================== prefab (not placed in any scene)
    static void BuildPrefab(RuntimeAnimatorController ctrl, Sprite first)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefab) != null)
        {
            // already there: only refresh the controller, keep the user's tweaks
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            var a = root.GetComponent<Animator>();
            if (a != null) a.runtimeAnimatorController = ctrl;
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        var go = new GameObject("Shadow");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = first;
        sr.sortingOrder = 5;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.mass = 4f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var box = go.AddComponent<BoxCollider2D>();          // fits the standing sprite...
        box.size = new Vector2(box.size.x * 0.75f, box.size.y * 0.85f);   // ...then a bit tighter
        box.offset = new Vector2(box.offset.x, box.offset.y - 0.05f);
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        var sh = go.AddComponent<Shadow>();
        sh.groundLayer = LayerMask.GetMask("Ground");
        sh.enemyLayers = LayerMask.GetMask("Enemy");
        PrefabUtility.SaveAsPrefabAsset(go, Prefab);
        Object.DestroyImmediate(go);
    }

    // ============================================================== helpers
    static List<(Sprite, float)> Even(System.Func<int, Sprite> S, int[] frames, float step)
    {
        var l = new List<(Sprite, float)>();
        for (int i = 0; i < frames.Length; i++) l.Add((S(frames[i]), i * step));
        l.Add((null, frames.Length * step));                 // end time
        return l;
    }

    static List<(Sprite, float)> Keys(System.Func<int, Sprite> S, params (int frame, float time)[] keys)
    {
        return keys.Select(k => (S(k.frame), k.time)).ToList();
    }

    static AnimationClip Clip(string name, bool loop, List<(Sprite sprite, float time)> keys, float endTime = -1f)
    {
        string path = Dir + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = 30f;

        // the last entry of Even() has no sprite: it only says where the clip ends
        if (keys.Count > 0 && keys[keys.Count - 1].sprite == null)
        {
            endTime = keys[keys.Count - 1].time;
            keys = keys.Take(keys.Count - 1).ToList();
        }

        var frames = keys.Select(k => new ObjectReferenceKeyframe { time = k.time, value = k.sprite }).ToList();
        // repeat the last picture at the end time so the clip lasts the full length
        if (endTime > frames[frames.Count - 1].time)
            frames.Add(new ObjectReferenceKeyframe { time = endTime, value = frames[frames.Count - 1].value });

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames.ToArray());

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorState State(AnimatorStateMachine sm, string name, Motion m, Vector3 pos)
    {
        var s = sm.AddState(name, pos);
        s.motion = m;
        return s;
    }

    static void MoveState(AnimatorStateMachine sm, AnimatorState s, Vector3 pos)
    {
        var states = sm.states;
        for (int i = 0; i < states.Length; i++) if (states[i].state == s) states[i].position = pos;
        sm.states = states;
    }

    static AnimatorStateTransition Go(AnimatorState from, AnimatorState to, System.Action<AnimatorStateTransition> cond)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false; t.hasFixedDuration = false; t.duration = 0f;
        cond(t);
        return t;
    }

    static AnimatorStateTransition Exit(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = true; t.exitTime = 1f; t.hasFixedDuration = false; t.duration = 0f;
        return t;
    }

    static void Any(AnimatorStateMachine sm, AnimatorState to, System.Action<AnimatorStateTransition> cond)
    {
        var t = sm.AddAnyStateTransition(to);
        t.hasExitTime = false; t.hasFixedDuration = false; t.duration = 0f;
        t.canTransitionToSelf = false;
        cond(t);
    }
}
#endif
