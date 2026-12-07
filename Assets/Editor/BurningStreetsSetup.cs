using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Builds the scene once from the group's existing Level 2 layout.
public static class BurningStreetsSetup
{
    const string ScenePath = "Assets/Scenes/Level_2.unity";
    const string Art = "Assets/BurningStreets/";
    const string Props = "Assets/prop/Props/";
    const string Characters = "Assets/dragon hunt assests/characters/";
    const float Street = -3.41f;
    static Transform route;
    static FreyaCallout freya;

    static T Component<T>(GameObject obj) where T : Component
    {
        return obj.GetComponent<T>() ?? obj.AddComponent<T>();
    }

    static Sprite SpriteAt(string path)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>();
        return sprites.OrderBy(s => s.name.Length).ThenBy(s => s.name).First();
    }

    static GameObject Prop(string name, string path, float x, float y, float width, float height, int order = 1)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(route);
        obj.transform.position = new Vector2(x, y);
        var sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteAt(path);
        sr.sortingLayerName = "character";
        sr.sortingOrder = order;
        var size = sr.sprite.bounds.size;
        obj.transform.localScale = new Vector3(width / size.x, height / size.y, 1);
        obj.transform.position -= obj.transform.TransformVector(sr.sprite.bounds.center);
        return obj;
    }

    static BoxCollider2D Box(GameObject obj, bool trigger)
    {
        var box = obj.AddComponent<BoxCollider2D>();
        var sprite = obj.GetComponent<SpriteRenderer>().sprite;
        box.size = sprite.bounds.size;
        box.offset = sprite.bounds.center;
        box.isTrigger = trigger;
        return box;
    }

    static void Platform(string name, string art, float x, float y, float w, float h)
    {
        var obj = Prop(name, Props + art + ".png", x, Street + y, w, h);
        obj.layer = LayerMask.NameToLayer("Ground");
        Box(obj, false);
    }

    static void Fire(float x, float delay = 0f)
    {
        var obj = Prop("Street fire", Art + "StreetFire.png", x, Street + .38f, 1.25f, .76f);
        Box(obj, true);
        var fire = obj.AddComponent<FireHazard>();
        fire.pulsing = true;
        fire.startDelay = delay;
        fire.flameSprite = obj.GetComponent<SpriteRenderer>();
    }

    static void Beam(float x)
    {
        var obj = Prop("Loose roof beam", Props + "planks.png", x, Street + 4.6f, 2.4f, .4f);
        Box(obj, false);
        obj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var beam = obj.AddComponent<FallingBeam>();
        beam.creakSound = beam.crashSound = "dummy_hit_wood";
    }

    static TorchCheckpoint Checkpoint(float x, bool first)
    {
        var obj = Prop(first ? "Village entrance" : "Harbour checkpoint", Props + "cp_off.png", x, Street + 1f, 1, 2);
        Box(obj, true);
        var cp = obj.AddComponent<TorchCheckpoint>();
        cp.postRenderer = obj.GetComponent<SpriteRenderer>();
        cp.unlitSprite = cp.postRenderer.sprite;
        cp.litSprite = SpriteAt(Props + "cp_lit.png");
        cp.startLit = first;
        cp.lightSoundKey = "checkpoint_light";
        return cp;
    }

    static GameObject RingPrefab()
    {
        var obj = Prop("Spiked Ring", Art + "SpikedRing.png", 0, 0, .65f, .65f);
        Box(obj, true);
        // Match Erik's axe mask without attracting his allies away from the Engineers.
        obj.layer = LayerMask.NameToLayer("Water");
        obj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var ring = obj.AddComponent<SpikedRing>();
        ring.groundLayer = LayerMask.GetMask("Ground");
        ring.hitSound = "player_hurt";
        var prefab = PrefabUtility.SaveAsPrefabAsset(obj, Art + "Spiked Ring.prefab");
        Object.DestroyImmediate(obj);
        return prefab;
    }

    static void Encounter(float x, GameObject ring)
    {
        var prisoner = Prop("Village dragon", Characters + "rare_dragon/rare_dragon_spritesheet.png",
            x + 3, Street + .85f, 1.35f, 1.3f, 2);
        var bars = Prop("Dragon cage", Art + "DragonCage.png", x + 3, Street + 1, 1.9f, 2, 3);
        Box(bars, true);
        var cage = bars.AddComponent<DragonCage>();
        cage.dragon = prisoner.transform;
        cage.freya = freya;
        cage.breakSound = "dummy_hit_wood";
        cage.freedSound = "checkpoint_light";
        cage.nettedSound = "beast_growl";
        // Water is unused in this street. Erik can hit cages without allies targeting them.
        bars.layer = LayerMask.NameToLayer("Water");
        var hunter = Prop("Trap Engineer", Characters + "trap engineer/trap_engineer_spritesheet.png",
            x, Street + 1.15f, 1.6f, 2.3f, 3);
        hunter.layer = LayerMask.NameToLayer("Enemy");
        Box(hunter, false);
        hunter.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        hunter.AddComponent<Animator>().runtimeAnimatorController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Art + "Trap Engineer.controller");
        var engineer = hunter.AddComponent<TrapEngineer>();
        engineer.cage = cage;
        engineer.freya = freya;
        engineer.ringPrefab = ring;
        engineer.throwSound = "axe_swing";
    }

    static void Sign(string line, float x, float y, Transform parent = null)
    {
        var label = new GameObject("Sign", typeof(RectTransform)).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent ? parent : route, false);
        label.transform.position = new Vector3(x, y, 0);
        label.rectTransform.sizeDelta = new Vector2(9, 1.5f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 3.5f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(1,.95f,.8f);
        label.outlineWidth = .2f;
        label.text = line;
        label.renderer.sortingLayerName = "Decorations";
        label.renderer.sortingOrder = 5;
    }

    static void SetupFreya(PlayerHealth hp)
    {
        var obj = GameObject.Find("freya_spritesheet_0");
        obj.transform.position = hp.transform.position + Vector3.right * 2;
        var ally = Component<Freya_Controller>(obj);
        Component<BoxCollider2D>(obj);
        var anim = Component<Animator>(obj);
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            Characters + "freya/freya_spritesheet_0 1.controller");
        ally.player = hp.transform;
        ally.enemyLayers = LayerMask.GetMask("Enemy");
        ally.groundLayer = LayerMask.GetMask("Ground");
        freya = Component<FreyaCallout>(obj);
        Sign("Freya", obj.transform.position.x, obj.transform.position.y + 1.7f, obj.transform);
        freya.text = obj.transform.Find("Sign").GetComponent<TextMeshPro>();
        freya.bubble = freya.text.gameObject;
        ally.callout = freya;
    }

    static void RetryPanel(PlayerHealth hp)
    {
        var canvas = Object.FindObjectOfType<Canvas>();
        var panel = new GameObject("Retry from checkpoint", typeof(RectTransform), typeof(Image), typeof(Button));
        panel.transform.SetParent(canvas.transform, false);
        panel.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 72);
        panel.GetComponent<Image>().color = new Color(.18f,.1f,.12f,.96f);
        var label = new GameObject("Retry label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(panel.transform, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.sizeDelta = Vector2.zero;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 24;
        label.text = "Game over\nRetry from checkpoint";
        hp.gameOver = Component<GameOverUI>(canvas.gameObject);
        hp.gameOver.panel = panel;
        hp.gameOver.mainMenuScene = "Main_Menu";
        UnityEventTools.AddPersistentListener(panel.GetComponent<Button>().onClick, hp.gameOver.Retry);
        panel.SetActive(false);
    }

    [MenuItem("Dragon Hunt/Setup Burning Streets")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        if (GameObject.Find("The Burning Streets") || Object.FindObjectOfType<ShadowNet>() != null) return;
        foreach (var name in new[]{"DragonCage","HuntersNet","SpikedRing","StreetFire"})
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        route = new GameObject("The Burning Streets").transform;
        var hp = Object.FindObjectOfType<PlayerHealth>();
        hp.maxHealth = 110;
        hp.useLevelManagerRespawn = false;
        hp.healthBar = Object.FindObjectOfType<HealthBarUI>();
        hp.livesUI = Object.FindObjectOfType<LivesUI>();
        var pc = hp.GetComponent<PlayerController>();
        pc.jumpHeight = 7;
        var attack = hp.GetComponent<PlayerAttack>();
        attack.attackKey = KeyCode.X;
        attack.enemyLayers = LayerMask.GetMask("Enemy","Water");
        var animation = hp.GetComponent<PlayerAnimatorParams>();
        if (animation) animation.attackKey = KeyCode.X;
        var sounds = hp.GetComponent<PlayerSounds>();
        if (sounds) sounds.attackKey = KeyCode.X;
        SetupFreya(hp);
        RetryPanel(hp);
        var rm = route.gameObject.AddComponent<RespawnManager>();
        rm.player = hp;
        rm.currentCheckpoint = Checkpoint(-8,true).transform;
        Checkpoint(30,false);
        var cam = Object.FindObjectOfType<CameraFollow>();
        cam.Target = hp.transform;
        cam.maxX = 41;
        var bg = GameObject.Find("level_2_bg").GetComponent<SpriteRenderer>();
        bg.sortingOrder = -10;
        var copy = Object.Instantiate(bg.gameObject,route);
        copy.transform.position += Vector3.right * bg.bounds.size.x;
        Platform("Overturned cart","cart",0,.65f,2.5f,1.3f);
        Fire(3.5f);
        Beam(8);
        var ring = RingPrefab();
        Encounter(14,ring);
        Platform("Crates","crates",22,.55f,1.7f,1.1f);
        Platform("Cart deck","cart",24.4f,.95f,2.6f,1.9f);
        var rune = Prop("Hidden silver rune",Props+"rune.png",24.4f,Street+3.7f,.6f,.75f);
        Box(rune,true);
        rune.AddComponent<SilverRune>();
        Fire(27, 1.5f);
        Beam(33);
        Encounter(37,ring);
        var shadow = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefab/Shadow.prefab"));
        shadow.transform.position = hp.transform.position + Vector3.right*4;
        shadow.GetComponent<Shadow>().canBeDefeated = false;
        shadow.GetComponent<SpriteRenderer>().sortingLayerName = "character";
        PrefabUtility.RecordPrefabInstancePropertyModifications(shadow.GetComponent<SpriteRenderer>());
        var net = Prop("Harbour net",Art+"HuntersNet.png",44,Street+2.4f,2.1f,4.8f,3);
        Box(net,false);
        var call = net.AddComponent<ShadowNet>();
        call.shadow = shadow.GetComponent<Shadow>();
        call.freya = freya;
        var exit = new GameObject("To the Harbour");
        exit.transform.SetParent(route);
        exit.transform.position = new Vector2(48,Street+2);
        var gate = exit.AddComponent<BoxCollider2D>();
        gate.size = new Vector2(2,7);
        gate.isTrigger = true;
        var finish = exit.AddComponent<LevelExit>();
        finish.nextSceneName = "Level_3";
        finish.requiredClearedObstacle = net;
        Sign("K  Call Shadow",43,2.1f);
        var pit = new GameObject("Below the street");
        pit.transform.SetParent(route);
        pit.transform.position = new Vector2(25,-9);
        var pitBox = pit.AddComponent<BoxCollider2D>();
        pitBox.isTrigger = true;
        pitBox.size = new Vector2(160,3);
        pit.AddComponent<PitTrap>();
        foreach (var c in hp.GetComponents<Component>()) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        PrefabUtility.RecordPrefabInstancePropertyModifications(shadow.GetComponent<Shadow>());
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Level 2 could not be saved.");
        Debug.Log("Burning Streets scene saved.");
    }
}
