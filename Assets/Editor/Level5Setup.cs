#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click setup for Level 5 (menu:  Dragon Hunt > Setup Level 5).
/// Safe to run again: it only adds what is missing and re-assigns the references.
///
/// What it does:
///  - Crossbow Hunter: Enemy layer/tag, Rigidbody2D, CrossbowHunter script, bolt prefab, fire point, glint.
///  - Warlord: Enemy layer/tag, Rigidbody2D, Warlord script, a boss health bar on the Canvas.
///  - Freya (Astrid): Freya_Controller + FreyaCallout (with a speech bubble), linked to Erik.
///  - Erik: health bar + lives UI linked. Adds a SoundManager (boss music).
///  - Creates the CrossbowArmy and WarlordArmy prefabs.
///  - The story: checkpoints sorted left to right = Checkpoint 0 (Erik's start), 1, 2, 3, 4.
///      CrossbowScenario: meet at 1 (intro once), army of 4, fight at 2 (after-army line).
///      WarlordScenario : meet at 3 (intro once), army of 6, fight at 4.
///    The army trigger points (SpawnPoint) are linked to their army prefab; a Warlord army trigger
///    point is created at checkpoint 3 if there isn't one yet.
///  - Lab 9 dialogue: a Dialogue Panel (text + Next button) on the Canvas, a DialogueManager, and
///    an NPCDialogue on each boss with his intro cut into parts (Intro_Parts folders).
///  - Erik: crouch, and the crossbow he gets from the Crossbow Hunter (PlayerWeapon + PlayerShooting).
///  - Adds Level_5 to File > Build Settings.
/// </summary>
public static class Level5Setup
{
    const string ScenePath   = "Assets/Scenes/Level_5.unity";
    const string Chars       = "Assets/dragon hunt assests/characters/";
    const string CrossDir    = Chars + "crossbow_hunter/";
    const string WarDir      = Chars + "warlord/";
    const string BoltPrefab  = "Assets/prefab/CrossbowBolt.prefab";
    const string CrossArmyPrefab = "Assets/prefab/CrossbowArmy.prefab";
    const string WarArmyPrefab   = "Assets/prefab/WarlordArmy.prefab";

    static readonly List<string> log = new List<string>();

    [MenuItem("Dragon Hunt/Setup Level 5")]
    public static void Run()
    {
        log.Clear();

        // ---- open Level 5 (asks to save the current scene first if needed)
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        LayerMask ground = LayerMask.GetMask("Ground");
        LayerMask enemies = LayerMask.GetMask("Enemy");
        if (enemyLayer < 0) { Debug.LogError("Level5Setup: there is no 'Enemy' layer."); return; }

        // ---- find the objects in the scene (including switched-off ones)
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
        GameObject erik    = all.FirstOrDefault(g => g.GetComponent<PlayerController>() != null);
        GameObject freya   = all.FirstOrDefault(g => g.name.ToLower().StartsWith("freya") && g.GetComponent<SpriteRenderer>() != null);
        GameObject hunter  = all.FirstOrDefault(g => g.name.StartsWith("crossbow_hunter_spritesheet"));
        GameObject warlord = all.FirstOrDefault(g => g.name.StartsWith("warlord_spritesheet"));
        Canvas canvas      = all.Select(g => g.GetComponent<Canvas>()).FirstOrDefault(c => c != null && c.isRootCanvas);

        if (erik == null) { Debug.LogError("Level5Setup: Erik (PlayerController) not found in Level 5."); return; }

        // ---- Erik: link his UI
        var erikHealth = erik.GetComponent<PlayerHealth>();
        if (erikHealth != null && canvas != null)
        {
            var bar = canvas.GetComponentsInChildren<HealthBarUI>(true).FirstOrDefault(h => h.name != "BossBar");
            if (bar != null) erikHealth.healthBar = bar;
            var lives = canvas.GetComponentInChildren<LivesUI>(true);
            if (lives != null) erikHealth.livesUI = lives;
            var gameOver = Object.FindObjectOfType<GameOverUI>(true);
            if (gameOver != null) erikHealth.gameOver = gameOver;
            Dirty(erikHealth);
            log.Add("Erik: health bar " + (bar != null) + ", lives " + (lives != null) + ", game over " + (gameOver != null));
        }

        // ---- Erik: crouch + crossbow (given by the Crossbow Hunter when he is defeated)
        SetupErikWeapons(erik);

        // ---- Lab 9 dialogue box
        var dialogue = SetupDialogueUI(scene, all, canvas, erik);

        // ---- shared assets
        var bolt = AssetDatabase.LoadAssetAtPath<GameObject>(BoltPrefab);
        var crossCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CrossDir + "crossbow_hunter_spritesheet_0.controller");
        var warCtrl   = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(WarDir + "warlord_spritesheet_0.controller");
        var crossArmyCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CrossDir + "Army/crossbow_army.overrideController");
        var warArmyCtrl   = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(WarDir + "Army/warlord_army.overrideController");
        var freyaCallout = (FreyaCallout)null;

        // ---- Freya
        if (freya != null)
        {
            SetupBody(freya, 0, ground, 1f);
            var fc = GetOrAdd<Freya_Controller>(freya);
            fc.player = erik.transform;
            fc.groundLayer = ground;
            fc.enemyLayers = enemies;

            freyaCallout = GetOrAdd<FreyaCallout>(freya);
            var bubble = freya.transform.Find("Bubble");
            if (bubble == null)
            {
                bubble = new GameObject("Bubble", typeof(RectTransform)).transform;
                bubble.SetParent(freya.transform, false);
            }
            bubble.localPosition = new Vector3(0f, 1.6f, 0f);
            var tmp = bubble.GetComponent<TextMeshPro>();
            if (tmp == null) tmp = bubble.gameObject.AddComponent<TextMeshPro>();
            tmp.text = "Freya";
            tmp.fontSize = 3.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.95f, 0.7f);
            tmp.rectTransform.sizeDelta = new Vector2(7f, 1.5f);
            var mr = bubble.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 50;
            freyaCallout.bubble = bubble.gameObject;
            freyaCallout.text = tmp;
            fc.callout = freyaCallout;
            Dirty(fc); Dirty(freyaCallout); Dirty(tmp);
            log.Add("Freya: Freya_Controller + speech bubble linked to Erik");
        }
        else log.Add("Freya NOT found (add the freya prefab to the scene and run again)");

        // ---- Crossbow Hunter
        if (hunter != null)
        {
            SetupBody(hunter, enemyLayer, ground, 3f);
            SetController(hunter, crossCtrl);
            var ch = GetOrAdd<CrossbowHunter>(hunter);
            ConfigureHunter(ch, bolt, ground, false);
            ch.firePoint = GetOrCreateChild(hunter.transform, "FirePoint", new Vector3(0.5f, 0.2f, 0f));
            ch.glint = CreateGlint(hunter.transform, new Vector3(0.5f, 0.2f, 0f));
            Dirty(ch);
            log.Add("Crossbow Hunter: script, bolt, fire point, glint, sounds");
        }
        else log.Add("Crossbow Hunter NOT found");

        // ---- Warlord + boss bar
        if (warlord != null)
        {
            SetupBody(warlord, enemyLayer, ground, 10f);   // heavy: Erik can't push him around
            SetController(warlord, warCtrl);
            var w = GetOrAdd<Warlord>(warlord);
            ConfigureWarlord(w, ground, freyaCallout, true);
            w.fadeOutWhenDefeated = false;
            if (canvas != null)
            {
                var bossBar = GetOrCreateBossBar(canvas);
                if (bossBar != null) { w.bossBar = bossBar; w.bossBarRoot = bossBar.gameObject; }
            }
            Dirty(w);
            log.Add("Warlord: script, sounds, boss bar " + (w.bossBar != null));
        }
        else log.Add("Warlord NOT found");

        // ---- army prefabs + a few soldiers in the level
        var crossArmy = BuildArmyPrefab(CrossArmyPrefab, "CrossbowArmy", Chars + "crossbow_hunter/crossbow_hunter_army_spritesheet.png",
                                        crossArmyCtrl, enemyLayer, ground, 1.4f, new Vector2(0.8f, 1.5f), Vector2.zero, isCrossbow: true, bolt: bolt);
        var warArmy   = BuildArmyPrefab(WarArmyPrefab, "WarlordArmy", Chars + "warlord/warlord_army_spritesheet.png",
                                        warArmyCtrl, enemyLayer, ground, 1.9f, new Vector2(0.7f, 1.4f), new Vector2(0f, -0.15f), isCrossbow: false, bolt: bolt);

        // ---- the story: checkpoints, armies, boss scenarios
        SetupScenarios(scene, all, hunter, warlord, crossArmy, warArmy, freyaCallout, dialogue);

        // ---- music
        var sm = Object.FindObjectOfType<SoundManager>(true);
        if (sm == null)
        {
            sm = new GameObject("SoundManager").AddComponent<SoundManager>();
            SceneManager.MoveGameObjectToScene(sm.gameObject, scene);
        }
        sm.musicName = "bgm_boss_warlord";
        sm.ambienceNames = new[] { "amb_wind_loop" };
        Dirty(sm);
        log.Add("SoundManager: music bgm_boss_warlord");

        // ---- build settings
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            log.Add("Level_5 added to Build Settings");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("<b>Level 5 setup done</b>\n - " + string.Join("\n - ", log));
    }

    // ============================================================== characters
    static void ConfigureHunter(CrossbowHunter ch, GameObject bolt, LayerMask ground, bool army)
    {
        ch.boltPrefab = bolt;
        ch.groundLayer = ground;
        ch.spriteFacesRight = true;
        if (army)
        {
            ch.waitForScenario = false;   // fights as soon as Erik is close
            ch.maxHealth = 25;            // one axe hit
            ch.noticeRange = 10f;
            ch.reloadTime = 1.8f;
            ch.maxSpeed = 1.5f;
            ch.fadeOutWhenDefeated = true;
        }
        else
        {
            ch.waitForScenario = true;    // the CrossbowScenario starts his fight
            ch.maxHealth = 200;           // 8 axe hits: room for the 25 / 50 / 75 % lines
            ch.noticeRange = 14f;
            ch.fadeOutWhenDefeated = false;
        }
        ch.damage = 10;
    }

    static void ConfigureWarlord(Warlord w, LayerMask ground, FreyaCallout freya, bool boss)
    {
        w.groundLayer = ground;
        w.freya = boss ? freya : null;
        w.spriteFacesRight = true;
        w.isBoss = boss;
        w.damage = 10;
        if (boss)
        {
            w.waitForScenario = true;     // the WarlordScenario starts his fight
            w.maxHealth = 250;            // 10 axe hits
            w.maxSpeed = 3.5f;
            w.blockOutsideOpening = true;
            w.fadeOutWhenDefeated = false;
        }
        else
        {
            // a spear soldier of the Warlord's army: weaker, slower, no blocking, no boss bar
            w.waitForScenario = false;
            w.maxHealth = 75;
            w.blockOutsideOpening = false;
            w.fadeOutWhenDefeated = true;
            w.activateRange = 12f;
            w.maxSpeed = 2.8f;
            w.canJump = false;
            w.strikeDamage = 15; w.lungeDamage = 10; w.sweepDamage = 15;
            w.strikeWindup = 0.8f; w.lungeWindup = 0.7f; w.sweepWindup = 0.9f;
            w.recoverTime = 1.2f;
        }
    }

    // ============================================================== story
    static void SetupScenarios(Scene scene, List<GameObject> all, GameObject hunter, GameObject warlord,
                               GameObject crossArmy, GameObject warArmy, FreyaCallout astrid, Dialogue dialogue)
    {
        // checkpoints left -> right. Checkpoint 0 = where Erik starts.
        var cps = all.Where(g => g.name.StartsWith("CheckPoint_Red_Post"))
                     .OrderBy(g => g.transform.position.x).Select(g => g.transform).ToList();
        log.Add("Checkpoints found (left to right): " + string.Join(", ", cps.Select(c => c.name + " x=" + c.position.x.ToString("0.#"))));
        if (cps.Count < 5) { log.Add("NEED 5 checkpoints (0 = start, 1-2 Crossbow, 3-4 Warlord) - scenarios NOT set up"); return; }

        // ---- armies
        var spawners = all.Select(g => g.GetComponent<SpawnPoint>()).Where(s => s != null).ToList();
        SpawnPoint crossSpawner = spawners.FirstOrDefault(s => s.name == "ArmyTriggerPoints")
                               ?? spawners.FirstOrDefault(s => s.enemy != null && s.enemy.name.StartsWith("CrossbowArmy"))
                               ?? spawners.FirstOrDefault(s => !s.name.ToLower().Contains("warlord"));
        SpawnPoint warSpawner = spawners.FirstOrDefault(s => s != crossSpawner && s.name.ToLower().Contains("warlord"))
                             ?? spawners.FirstOrDefault(s => s != crossSpawner && s.enemy != null && s.enemy.name.StartsWith("WarlordArmy"));
        if (crossSpawner == null) crossSpawner = CreateSpawner(scene, "ArmyTriggerPoints", cps[1].position.x, 13f);
        if (warSpawner == null)   warSpawner   = CreateSpawner(scene, "WarlordArmyTriggerPoints", cps[3].position.x, 10f);

        ConfigureSpawner(crossSpawner, crossArmy, 4);
        ConfigureSpawner(warSpawner, warArmy, 6);
        log.Add("Crossbow army: " + crossSpawner.name + " (4)   Warlord army: " + warSpawner.name + " (6)");

        // ---- scenarios
        if (hunter != null)
        {
            var sc = GetOrAdd<BossScenario>(GetOrCreateRoot(scene, all, "CrossbowScenario"));
            sc.boss = hunter.GetComponent<CrossbowHunter>();
            sc.army = crossSpawner;
            sc.meetCheckpoint = cps[1];
            sc.fightCheckpoint = cps[2];
            sc.astrid = astrid;
            sc.astridOnMeet = "The Crossbow Hunter!";
            sc.astridOnFight = "Hit him while he reloads!";
            sc.introClip     = Clip(CrossDir + "CrossBow_Hunter_Intro.wav");
            sc.afterArmyClip = Clip(CrossDir + "Crossbow_After_Army.mp3");
            sc.damage25Clip  = Clip(CrossDir + "Crossbow_Attack.wav");
            sc.damage50Clip  = Clip(CrossDir + "Crossbow_taunt.wav");
            sc.damage75Clip  = Clip(CrossDir + "Crossbow_Damage.wav");
            sc.defeatClip    = Clip(CrossDir + "Crossbow_Defeat.wav");
            sc.giveErikCrossbow = true;   // he gives Erik his crossbow for the Warlord fight
            sc.introDialogue = SetupIntroDialogue(hunter, dialogue, CrossDir + "Intro_Parts/Crossbow_Intro_", CrossbowIntroText);
            Dirty(sc);
            log.Add("CrossbowScenario: meet at " + cps[1].name + ", fight at " + cps[2].name);
        }
        if (warlord != null)
        {
            var sc = GetOrAdd<BossScenario>(GetOrCreateRoot(scene, all, "WarlordScenario"));
            sc.boss = warlord.GetComponent<Warlord>();
            sc.army = warSpawner;
            sc.meetCheckpoint = cps[3];
            sc.fightCheckpoint = cps[4];
            sc.astrid = astrid;
            sc.astridOnMeet = "That's the Warlord...";
            sc.astridOnFight = "";
            sc.introClip     = Clip(WarDir + "Warlord_Intro.wav");
            // there is no "Warlord after army" recording yet: his "initiate attack" line is used
            sc.afterArmyClip = Clip(WarDir + "Warlord_Initiate_Attck.wav");
            sc.damage25Clip  = Clip(WarDir + "Warlord_Mid_Attack.wav");
            sc.damage50Clip  = null;      // no Warlord taunt recording yet - drag one in when you have it
            sc.damage75Clip  = Clip(WarDir + "Warlord_Damage.wav");
            sc.defeatClip    = Clip(WarDir + "Warlord_Defeat.wav");
            sc.giveErikCrossbow = false;
            sc.introDialogue = SetupIntroDialogue(warlord, dialogue, WarDir + "Intro_Parts/Warlord_Intro_", WarlordIntroText);
            Dirty(sc);
            log.Add("WarlordScenario: meet at " + cps[3].name + ", fight at " + cps[4].name + " (50% taunt clip empty)");
        }
    }

    // ============================================================== Lab 9 dialogue
    // One sentence per part of the recording (the intro .wav was cut at its pauses into 6 parts).
    // These texts are placeholders written for the scene - change them in the boss's NPCDialogue
    // (Inspector) so they match exactly what he says. Running the setup again keeps your edits.
    static readonly string[] CrossbowIntroText =
    {
        "Crossbow Hunter: Well, well... the boy from Sherholm, still chasing dragons.",
        "Crossbow Hunter: You climbed all the way up to the Warlord's fortress. Brave. Stupid, but brave.",
        "Crossbow Hunter: These walls belong to me.",
        "Crossbow Hunter: Nobody gets past.",
        "Crossbow Hunter: My men will take care of you first...",
        "Crossbow Hunter: ...and whatever is left of you, my bolts will finish!",
    };
    static readonly string[] WarlordIntroText =
    {
        "Warlord: So you are the one.",
        "Warlord: You beat my hunters and took their crossbow.",
        "Warlord: Impressive.",
        "Warlord: But the dragon in that cage is mine, and so is everything north of the sea.",
        "Warlord: My soldiers will break you.",
        "Warlord: And if they fail... my spear will not!",
    };

    static Dialogue SetupDialogueUI(Scene scene, List<GameObject> all, Canvas canvas, GameObject erik)
    {
        // the panel / text you already made are used when they exist ("DialoguePanel", "DialogueSentences")
        var panelT = all.Where(g => g != null && (g.name == "DialoguePanel" || g.name == "Dialogue Panel") && g.GetComponent<RectTransform>() != null)
                        .Select(g => g.transform).FirstOrDefault();
        if (panelT != null && panelT.GetComponentInParent<Canvas>(true) != null) canvas = panelT.GetComponentInParent<Canvas>(true);
        if (canvas == null) { log.Add("No Canvas - Dialogue Panel NOT made"); return null; }

        // ---- Exercise #25: Panel (dark grey, alpha 245)
        GameObject panel = panelT != null ? panelT.gameObject : new GameObject("Dialogue Panel", typeof(RectTransform), typeof(Image));
        if (panelT == null)
        {
            panel.transform.SetParent(canvas.transform, false);
            var img = panel.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            img.type = Image.Type.Sliced;
            img.color = new Color32(40, 40, 40, 245);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 40f);
            rt.sizeDelta = new Vector2(900f, 160f);
        }

        // ---- TextMeshPro - Text, a bit smaller than the panel
        TextMeshProUGUI text = panel.GetComponentsInChildren<TextMeshProUGUI>(true)
                                    .FirstOrDefault(t => t.name == "DialogueSentences" || t.name == "Dialogue Sentences");
        if (text == null)
            text = all.Where(g => g != null && (g.name == "DialogueSentences" || g.name == "Dialogue Sentences"))
                      .Select(g => g.GetComponent<TextMeshProUGUI>()).FirstOrDefault(t => t != null);
        if (text == null)
        {
            text = new GameObject("Dialogue Sentences", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(panel.transform, false);
            var rt = text.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(24f, 46f); rt.offsetMax = new Vector2(-24f, -18f);
            text.fontSize = 28;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.enableWordWrapping = true;
            text.text = "";
        }

        // ---- Button "Next"
        var buttonT = panel.transform.Find("Continue Button");
        GameObject button = buttonT != null ? buttonT.gameObject : null;
        if (button == null)
        {
            button = new GameObject("Continue Button", typeof(RectTransform), typeof(Image), typeof(Button));
            button.transform.SetParent(panel.transform, false);
            var img = button.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            var rt = button.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-14f, 10f);
            rt.sizeDelta = new Vector2(130f, 36f);
            var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(button.transform, false);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.text = "Next";
            label.fontSize = 22;
            label.color = new Color32(40, 40, 40, 255);
            label.alignment = TextAlignmentOptions.Center;
        }

        // small hint: the keys that skip
        if (panel.transform.Find("Skip Hint") == null)
        {
            var hint = new GameObject("Skip Hint", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            hint.transform.SetParent(panel.transform, false);
            var rt = hint.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(24f, 12f);
            rt.sizeDelta = new Vector2(400f, 30f);
            hint.text = "Enter / E - skip";
            hint.fontSize = 18;
            hint.color = new Color(1f, 1f, 1f, 0.55f);
        }

        // ---- EventSystem (needed for the button click)
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>(true) == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);
            log.Add("EventSystem added");
        }

        // ---- DialogueManager object (yours if it exists). The old DialogueManager script on it is
        //      switched off - the Dialogue script below does the same job plus the voice parts.
        var dlg = Object.FindObjectOfType<Dialogue>(true);
        if (dlg == null)
        {
            var go = all.FirstOrDefault(g => g != null && g.name == "DialogueManager" && g.transform.parent == null);
            if (go == null) { go = new GameObject("DialogueManager"); SceneManager.MoveGameObjectToScene(go, scene); }
            dlg = go.AddComponent<Dialogue>();
        }
        var oldManager = dlg.GetComponent<DialogueManager>();
        if (oldManager != null)
        {
            if (oldManager.typingSpeed > 0f) dlg.typingSpeed = oldManager.typingSpeed;
            oldManager.enabled = false;
            Dirty(oldManager);
            log.Add("DialogueManager: old DialogueManager component switched off, the Dialogue script (Lab 9 + voice) is used");
        }
        dlg.textDisplay = text;
        dlg.continueButton = button;
        dlg.dialogueBox = panel;
        dlg.playerRB = erik.GetComponent<Rigidbody2D>();
        if (dlg.typingSpeed <= 0f) dlg.typingSpeed = 0.02f;
        Dirty(dlg);

        // ---- Exercise #25: the Next button's OnClick() -> Dialogue.NextSentence()
        var btn = button.GetComponent<Button>();
        bool linked = false;
        for (int i = 0; i < btn.onClick.GetPersistentEventCount(); i++)
            if (btn.onClick.GetPersistentTarget(i) == dlg && btn.onClick.GetPersistentMethodName(i) == "NextSentence") linked = true;
        if (!linked) UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, dlg.NextSentence);
        Dirty(btn);

        panel.SetActive(false);
        log.Add("Dialogue Panel + DialogueManager (Lab 9) ready");
        return dlg;
    }

    static NPCDialogue SetupIntroDialogue(GameObject boss, Dialogue manager, string partPrefix, string[] text)
    {
        var parts = new List<AudioClip>();
        for (int i = 1; ; i++)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(partPrefix + i + ".wav");
            if (c == null) break;
            parts.Add(c);
        }
        if (parts.Count == 0) { log.Add("Intro parts not found: " + partPrefix + "1.wav (the full intro clip is used instead)"); return null; }

        var npc = GetOrAdd<NPCDialogue>(boss);
        npc.dialogueManager = manager;
        npc.voiceParts = parts.ToArray();
        npc.triggerOnEnter = false;                 // the BossScenario starts it
        if (npc.dialogue == null || npc.dialogue.Length != parts.Count || npc.dialogue.All(string.IsNullOrEmpty))
            npc.dialogue = text.Take(parts.Count).Concat(Enumerable.Repeat("", Mathf.Max(0, parts.Count - text.Length))).ToArray();
        Dirty(npc);
        log.Add(boss.name + ": intro dialogue with " + parts.Count + " voice parts");
        return npc;
    }

    // ============================================================== Erik's weapons
    static void SetupErikWeapons(GameObject erik)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(ErikAnimationBuilder.CrossCtrl) == null)
            ErikAnimationBuilder.Build();

        var crouch = GetOrAdd<PlayerCrouch>(erik);
        crouch.groundLayer = LayerMask.GetMask("Ground");
        Dirty(crouch);

        var shoot = GetOrAdd<PlayerShooting>(erik);
        shoot.shootingPoint = GetOrCreateChild(erik.transform, "ShootingPoint", new Vector3(1.6f, 0.35f, 0f));
        shoot.bullet = AssetDatabase.LoadAssetAtPath<GameObject>(ErikAnimationBuilder.BoltPrefabPath);
        shoot.sr = erik.GetComponent<SpriteRenderer>();
        Dirty(shoot);

        var weapon = GetOrAdd<PlayerWeapon>(erik);
        var anim = erik.GetComponent<Animator>();
        if (anim != null && !(anim.runtimeAnimatorController is AnimatorOverrideController))
            weapon.axeController = anim.runtimeAnimatorController;
        weapon.crossbowController = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(ErikAnimationBuilder.CrossCtrl);
        weapon.startWithCrossbow = false;
        Dirty(weapon);
        log.Add("Erik: crouch (S / Down), crossbow after the Crossbow Hunter (bolt " + (shoot.bullet != null) + ", sheet " + (weapon.crossbowController != null) + ")");
    }

    static void ConfigureSpawner(SpawnPoint s, GameObject armyPrefab, int count)
    {
        if (armyPrefab != null) s.enemy = armyPrefab.transform;
        s.count = count;
        s.spawnOnPlayerEnter = false;           // the BossScenario spawns it after the boss's intro
        var c = s.GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
        if (s.spawnPoint == null)
        {
            var child = s.transform.Find("SpawnPoint");
            if (child == null) { child = new GameObject("SpawnPoint").transform; child.SetParent(s.transform, false); child.localPosition = new Vector3(10f, 0f, 0f); }
            s.spawnPoint = child;
        }
        Dirty(s);
    }

    static SpawnPoint CreateSpawner(Scene scene, string name, float x, float spawnAhead)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(x - 0.3f, -2.63f, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 6f);
        var s = go.AddComponent<SpawnPoint>();
        var child = new GameObject("SpawnPoint").transform;
        child.SetParent(go.transform, false);
        child.localPosition = new Vector3(spawnAhead, 0f, 0f);
        s.spawnPoint = child;
        log.Add("Created " + name + " at x=" + x.ToString("0.#") + " (move its SpawnPoint child to where the army should appear)");
        return s;
    }

    static GameObject GetOrCreateRoot(Scene scene, List<GameObject> all, string name)
    {
        var go = all.FirstOrDefault(g => g.name == name && g.transform.parent == null);
        if (go != null) return go;
        go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        all.Add(go);
        return go;
    }

    static void SetupBody(GameObject go, int layer, LayerMask ground, float mass)
    {
        go.layer = layer;
        if (layer != 0) go.tag = "Enemy";
        var rb = GetOrAdd<Rigidbody2D>(go);
        rb.freezeRotation = true;
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (go.GetComponent<Collider2D>() == null) go.AddComponent<BoxCollider2D>();
        Dirty(rb);
    }

    static void SetController(GameObject go, RuntimeAnimatorController ctrl)
    {
        var anim = GetOrAdd<Animator>(go);
        if (ctrl != null) anim.runtimeAnimatorController = ctrl;
        Dirty(anim);
    }

    // ============================================================== army
    static GameObject BuildArmyPrefab(string path, string name, string sheetPath, RuntimeAnimatorController ctrl,
                                      int layer, LayerMask ground, float scale, Vector2 colliderSize, Vector2 colliderOffset,
                                      bool isCrossbow, GameObject bolt)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().FirstOrDefault(s => s.name.EndsWith("_0"));
        if (sprite == null || ctrl == null) { log.Add(name + " prefab NOT made (sprite or controller missing)"); return null; }

        var go = new GameObject(name);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = colliderSize;
        box.offset = colliderOffset;
        SetupBody(go, layer, ground, isCrossbow ? 3f : 5f);
        SetController(go, ctrl);

        if (isCrossbow)
        {
            var ch = go.AddComponent<CrossbowHunter>();
            ConfigureHunter(ch, bolt, ground, true);
            ch.firePoint = GetOrCreateChild(go.transform, "FirePoint", new Vector3(0.45f, 0.15f, 0f));
            ch.glint = CreateGlint(go.transform, new Vector3(0.45f, 0.15f, 0f));
        }
        else
        {
            var w = go.AddComponent<Warlord>();
            ConfigureWarlord(w, ground, null, false);
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        log.Add(name + " prefab saved: " + path);
        return prefab;
    }

    // ============================================================== helpers
    static HealthBarUI GetOrCreateBossBar(Canvas canvas)
    {
        var existing = canvas.GetComponentsInChildren<HealthBarUI>(true).FirstOrDefault(h => h.name == "BossBar");
        if (existing != null) return existing;

        // copy Erik's health bar so it gets the same frame / fill pictures
        var playerBar = canvas.GetComponentsInChildren<HealthBarUI>(true).FirstOrDefault();
        if (playerBar == null) return null;
        var copy = Object.Instantiate(playerBar.gameObject, canvas.transform);
        copy.name = "BossBar";
        var rt = copy.GetComponent<RectTransform>();
        Vector2 size = rt.rect.size;                 // real size before changing the anchors
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -40f);
        rt.sizeDelta = new Vector2(Mathf.Max(size.x * 1.6f, 500f), Mathf.Max(size.y, 30f));

        // a red-black fill for the boss
        var bar = copy.GetComponent<HealthBarUI>();
        if (bar.fill != null) bar.fill.color = new Color(0.75f, 0.1f, 0.1f);

        // name label above the bar
        var label = new GameObject("BossName", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(copy.transform, false);
        label.text = "THE WARLORD";
        label.fontSize = 28;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, 0.85f, 0.6f);
        var lrt = label.rectTransform;
        lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(1f, 1f);
        lrt.pivot = new Vector2(0.5f, 0f);
        lrt.anchoredPosition = new Vector2(0f, 4f);
        lrt.sizeDelta = new Vector2(0f, 36f);

        copy.SetActive(false);          // the Warlord shows it when the fight starts
        log.Add("Boss bar created on the Canvas");
        return bar;
    }

    static Transform GetOrCreateChild(Transform parent, string name, Vector3 localPos)
    {
        var t = parent.Find(name);
        if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
        t.localPosition = localPos;
        return t;
    }

    static SpriteRenderer CreateGlint(Transform parent, Vector3 localPos)
    {
        var t = GetOrCreateChild(parent, "Glint", localPos);
        t.localScale = Vector3.one * 0.35f;
        var sr = t.GetComponent<SpriteRenderer>();
        if (sr == null) sr = t.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        sr.color = new Color(1f, 0.95f, 0.6f, 0.9f);
        var parentSr = parent.GetComponent<SpriteRenderer>();
        sr.sortingOrder = (parentSr != null ? parentSr.sortingOrder : 0) + 1;
        sr.enabled = false;
        return sr;
    }

    static AudioClip Clip(string path)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (c == null) log.Add("Sound not found: " + path);
        return c;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void Dirty(Object o)
    {
        if (o == null) return;
        EditorUtility.SetDirty(o);
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
}
#endif
