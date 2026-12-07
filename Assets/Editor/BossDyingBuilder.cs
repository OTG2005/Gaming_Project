#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Menu: Dragon Hunt > Build Boss Dying Sheets   (also runs once by itself after compiling if a boss
/// controller has no "Dying" state yet).
///
/// The two "dying" pictures (crossbow_dying.png / warlord_dying.png: 4 fall frames + 4 talking frames,
/// transparent background) become real sprite sheets for the Crossbow Hunter and the Warlord:
///   - the sheet is cut into 8 sprites (4 x 2 grid, trimmed), with the pivot set so the fallen boss lies
///     on the same ground line as the standing one (his collider centre is the pivot),
///   - the pixels per unit are chosen so the boss has the same size as before,
///   - 3 clips are made:  Dying (frames 1-4: falls over), DownIdle (sits there), Talking (loop: moves the
///     mouth and the hand while he says his defeat line),
///   - the boss Animator gets the states Dying / DownIdle / Talking (trigger "BossDie", bool "BossDeath",
///     bool "Talking"). The armies share the controller but keep their old Defeat animation.
/// </summary>
[InitializeOnLoad]
public static class BossDyingBuilder
{
    const string Chars = "Assets/dragon hunt assests/characters/";

    class Boss
    {
        public string name, folder, sheet, controller, prefix;
        public float figureHeight;     // height of the standing boss in the old sprites (local units)
        public float halfHeight;       // half of his collider height (local units): the ground is that far under his pivot
        public float airLift;          // how high the mid-air frame (2nd) is lifted above the ground
        public float groundSink;       // lowers the whole fallen boss a bit (local units) if he floats above the ground
    }

    static readonly Boss[] Bosses =
    {
        new Boss { name = "Crossbow Hunter", folder = Chars + "crossbow_hunter/", sheet = "crossbow_dying_spritesheet.png",
                   controller = "crossbow_hunter_spritesheet_0.controller", prefix = "crossbow_dying",
                   figureHeight = 2.31f, halfHeight = 1.155f, airLift = 0.35f },
        new Boss { name = "Warlord", folder = Chars + "warlord/", sheet = "warlord_dying_spritesheet.png",
                   controller = "warlord_spritesheet_0.controller", prefix = "warlord_dying",
                   figureHeight = 2.05f, halfHeight = 1.2603f, airLift = 0.45f, groundSink = 0.1f },
    };

    static BossDyingBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (var b in Bosses)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(b.folder + b.controller);
                if (ctrl != null && AssetDatabase.LoadAssetAtPath<Texture2D>(b.folder + b.sheet) != null &&
                    !ctrl.layers[0].stateMachine.states.Any(s => s.state.name == "Dying")) { Build(); return; }
            }
        };
    }

    [MenuItem("Dragon Hunt/Build Boss Dying Sheets")]
    public static void Build()
    {
        var log = new List<string>();
        foreach (var b in Bosses) BuildBoss(b, log);
        AssetDatabase.SaveAssets();
        Debug.Log("<b>Boss dying sheets built</b>\n - " + string.Join("\n - ", log));
    }

    // ============================================================== one boss
    static void BuildBoss(Boss b, List<string> log)
    {
        string path = b.folder + b.sheet;
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null) { log.Add(b.name + ": " + path + " not found"); return; }

        // ---- read the pixels (the file itself, not the imported texture)
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(tex, File.ReadAllBytes(path));
        int W = tex.width, H = tex.height;
        var px = tex.GetPixels32();
        Object.DestroyImmediate(tex);

        // ---- 4 x 2 grid: find the picture inside each cell
        const int Cols = 4, Rows = 2;
        int cw = W / Cols, ch = H / Rows;
        var rects = new RectInt[Cols * Rows];
        var ground = new int[Cols * Rows];
        for (int r = 0; r < Rows; r++)             // r = 0: the top row of the picture
            for (int c = 0; c < Cols; c++)
            {
                int cx = c * cw, cy = (Rows - 1 - r) * ch;      // texture coordinates: y goes up
                Analyze(px, W, cx, cy, cw, ch, out rects[r * Cols + c], out ground[r * Cols + c]);
            }

        // ---- size: the fallen-over boss is as big as the standing one (first frame = standing)
        float ppu = rects[0].height / b.figureHeight;

        // ---- import: 8 sprites with the pivot on the common ground line
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = ppu;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.maxTextureSize = 4096;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        provider.InitSpriteEditorDataProvider();
        var old = provider.GetSpriteRects().ToDictionary(s => s.name, s => s);
        var list = new List<SpriteRect>();
        for (int i = 0; i < rects.Length; i++)
        {
            string n = b.prefix + "_" + i;
            var rc = rects[i];
            float lift = (i == 1) ? b.airLift : 0f;                                  // frame 2 is in the air
            float pivotAbsY = ground[i] + (b.halfHeight + b.groundSink - lift) * ppu;   // sheet y that sits on the boss's pivot
            float cellCenterX = (i % Cols) * cw + cw * 0.5f;
            var sr = old.ContainsKey(n) ? old[n] : new SpriteRect { name = n, spriteID = GUID.Generate() };
            sr.rect = new Rect(rc.x, rc.y, rc.width, rc.height);
            sr.alignment = SpriteAlignment.Custom;
            sr.pivot = new Vector2((cellCenterX - rc.x) / rc.width, (pivotAbsY - rc.y) / rc.height);
            list.Add(sr);
        }
        provider.SetSpriteRects(list.ToArray());
        provider.Apply();
        imp.SaveAndReimport();
        log.Add(b.name + ": " + b.sheet + " cut into 8 sprites, " + ppu.ToString("0.#") + " pixels per unit");

        // ---- clips
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name, s => s);
        Sprite S(int i) { return sprites[b.prefix + "_" + i]; }
        string clipDir = b.folder + "Dying/";
        if (!AssetDatabase.IsValidFolder(clipDir.TrimEnd('/'))) AssetDatabase.CreateFolder(b.folder.TrimEnd('/'), "Dying");

        var dying = MakeClip(clipDir + b.prefix + "_Dying.anim", false, (S(0), 0f), (S(1), 0.16f), (S(2), 0.34f), (S(3), 0.55f), (S(3), 0.8f));
        var down = MakeClip(clipDir + b.prefix + "_DownIdle.anim", true, (S(4), 0f), (S(4), 0.5f));
        // mouth and hand move: closed - open - open - closed ...
        var talk = MakeClip(clipDir + b.prefix + "_Talking.anim", true,
            (S(5), 0f), (S(6), 0.14f), (S(7), 0.28f), (S(6), 0.42f), (S(5), 0.56f), (S(7), 0.70f), (S(6), 0.84f), (S(4), 0.98f), (S(4), 1.12f));

        // ---- Animator states
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(b.folder + b.controller);
        if (ctrl == null) { log.Add(b.name + ": controller not found"); return; }
        AddStates(ctrl, dying, down, talk, log, b.name);
    }

    // ============================================================== sprite analysis
    /// Trimmed rectangle of the opaque pixels in a cell + the "ground" row: the row below which only
    /// 3 % of the pixels lie (so a thin bow limb or spear tip below the body doesn't count as ground).
    static void Analyze(Color32[] px, int W, int cx, int cy, int cw, int ch, out RectInt rect, out int groundY)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        var rowCount = new int[ch];
        long total = 0;
        for (int y = 0; y < ch; y++)
            for (int x = 0; x < cw; x++)
                if (px[(cy + y) * W + cx + x].a > 16)
                {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                    rowCount[y]++; total++;
                }
        if (maxX < 0) { rect = new RectInt(cx, cy, cw, ch); groundY = cy; return; }

        long acc = 0; int g = minY;
        for (int y = minY; y <= maxY; y++) { acc += rowCount[y]; if (acc >= total * 0.03) { g = y; break; } }

        const int pad = 2;
        int x0 = Mathf.Max(0, minX - pad), y0 = Mathf.Max(0, minY - pad);
        int x1 = Mathf.Min(cw - 1, maxX + pad), y1 = Mathf.Min(ch - 1, maxY + pad);
        rect = new RectInt(cx + x0, cy + y0, x1 - x0 + 1, y1 - y0 + 1);
        groundY = cy + g;
    }

    // ============================================================== animator
    static void AddStates(AnimatorController ctrl, AnimationClip dying, AnimationClip down, AnimationClip talk, List<string> log, string who)
    {
        Ensure(ctrl, "BossDeath", AnimatorControllerParameterType.Bool);   // the boss is dead (armies don't set it)
        Ensure(ctrl, "BossDie", AnimatorControllerParameterType.Trigger);  // play the fall-over animation (once)
        Ensure(ctrl, "Talking", AnimatorControllerParameterType.Bool);     // lying there talking

        var sm = ctrl.layers[0].stateMachine;

        // the old Defeat animation stays for the armies: it is never used when BossDeath is on
        foreach (var t in AllTransitions(sm))
            if (t.destinationState != null && t.destinationState.name == "Defeat" &&
                !t.conditions.Any(c => c.parameter == "BossDeath"))
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "BossDeath");

        var dyingState = GetOrAddState(sm, "Dying", new Vector3(900f, 500f, 0f));
        var downState = GetOrAddState(sm, "DownIdle", new Vector3(1150f, 500f, 0f));
        var talkState = GetOrAddState(sm, "Talking", new Vector3(1400f, 500f, 0f));
        dyingState.motion = dying; downState.motion = down; talkState.motion = talk;

        if (!sm.anyStateTransitions.Any(t => t.destinationState == dyingState))
        {
            var t = sm.AddAnyStateTransition(dyingState);
            t.AddCondition(AnimatorConditionMode.If, 0f, "BossDie");
            t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
        }
        if (!dyingState.transitions.Any(t => t.destinationState == downState))
        {
            var t = dyingState.AddTransition(downState);
            t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f;
        }
        if (!downState.transitions.Any(t => t.destinationState == talkState))
        {
            var t = downState.AddTransition(talkState);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Talking");
            t.hasExitTime = false; t.duration = 0f;
        }
        if (!talkState.transitions.Any(t => t.destinationState == downState))
        {
            var t = talkState.AddTransition(downState);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Talking");
            t.hasExitTime = false; t.duration = 0f;
        }
        EditorUtility.SetDirty(ctrl);
        log.Add(who + ": Animator states Dying / DownIdle / Talking added (BossDie, BossDeath, Talking)");
    }

    static IEnumerable<AnimatorStateTransition> AllTransitions(AnimatorStateMachine sm)
    {
        foreach (var t in sm.anyStateTransitions) yield return t;
        foreach (var s in sm.states) foreach (var t in s.state.transitions) yield return t;
    }

    static AnimatorState GetOrAddState(AnimatorStateMachine sm, string name, Vector3 pos)
    {
        var s = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == name);
        return s != null ? s : sm.AddState(name, pos);
    }

    static void Ensure(AnimatorController ctrl, string name, AnimatorControllerParameterType type)
    {
        if (!ctrl.parameters.Any(p => p.name == name)) ctrl.AddParameter(name, type);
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
}
#endif
