#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class MazeSceneSetup
{
    const string SpriteFolder = "Assets/Sprites/Maze/";

    [MenuItem("Tools/Laberinto/Crear escenas")]
    public static void CreateScenes()
    {
        foreach (var n in new[] { "Suelo", "Inicio", "Agujero", "Muro", "Meta", "Jugador" })
            ConfigureSprite(SpriteFolder + n + ".png");

        CreateScene(Technique.OSLA, "", "OSLA");
        CreateScene(Technique.QLearning, "", "Q_LEARNER");
        CreateScene(Technique.AStar, "", "A_STAR");

        EditorSceneManager.OpenScene("Assets/Scenes/Q_LEARNER.unity");
        Debug.Log("[Laberinto] Escenas creadas: OSLA, Q_LEARNER y A_STAR");
    }

    static void CreateScene(Technique technique, string folder, string sceneName)
    {
        if (folder != "" && !AssetDatabase.IsValidFolder("Assets/Scenes/" + folder))
            AssetDatabase.CreateFolder("Assets/Scenes", folder);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.17f, 0.2f);
        camGo.transform.position = new Vector3(0, 0, -10);

        var go = new GameObject("Laberinto_" + technique);
        var runner = go.AddComponent<MazeRunner>();
        runner.technique = technique;
        ApplyMySprites(runner);
        runner.BuildBoard();
        AddUI(runner);

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + (folder != "" ? folder + "/" : "") + sceneName + ".unity");
    }

    // Mis sprites (Assets/Sprites): panda = jugador, agua = pared, hueco = agujero, bandera = meta, cesped = suelo
    const string MySpriteFolder = "Assets/Sprites/";

    static void ApplyMySprites(MazeRunner runner)
    {
        runner.floorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MySpriteFolder + "Asset 5.png");
        runner.startSprite = Load("Inicio");
        runner.holeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MySpriteFolder + "Asset 3.png");
        runner.wallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MySpriteFolder + "Asset 4.png");
        runner.goalSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MySpriteFolder + "Asset 2.png");
        runner.playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MySpriteFolder + "Asset 1.png");
        runner.pathColor = new Color(0.05f, 0.35f, 0.12f);     // verde oscuro
        EditorUtility.SetDirty(runner);
    }

    [MenuItem("Tools/Laberinto/Aplicar mis sprites a todas las escenas")]
    public static void ApplyMySpritesToAllScenes()
    {
        string current = EditorSceneManager.GetActiveScene().path;
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            var scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Single);
            var runners = Object.FindObjectsByType<MazeRunner>(FindObjectsSortMode.None);
            foreach (var r in runners) { ApplyMySprites(r); r.BuildBoard(); }
            if (runners.Length > 0) EditorSceneManager.SaveScene(scene);
            Debug.Log("[Laberinto] " + scene.path + ": " + runners.Length + " laberinto(s) actualizado(s)");
        }
        if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current);
    }

    
[MenuItem("Tools/Laberinto/Crear escena A_STAR")]
    public static void CreateAStarScene()
    {
        CreateScene(Technique.AStar, "", "A_STAR");
        Debug.Log("[Laberinto] Escena creada: Assets/Scenes/A_STAR.unity");
    }

    
[MenuItem("Tools/Laberinto/Restaurar laberinto original")]
    public static void RestoreOriginal()
    {
        var r = Object.FindFirstObjectByType<MazeRunner>();
        if (r != null) { r.BuildBoard(true); EditorSceneManager.MarkSceneDirty(r.gameObject.scene); }
    }

    
[MenuItem("Tools/Laberinto/Redibujar laberinto (vista previa)")]
    public static void Rebuild()
    {
        var r = Object.FindFirstObjectByType<MazeRunner>();
        if (r != null) { r.BuildBoard(); EditorSceneManager.MarkSceneDirty(r.gameObject.scene); }
    }

    [MenuItem("Tools/Laberinto/Probar técnicas en consola")]
    public static void TestInConsole()
    {
        foreach (Technique t in System.Enum.GetValues(typeof(Technique)))
        {
            MazeAI.Player p;
            string iter = "";
            if (t == Technique.QLearning)
            {
                string qtable_filename = System.IO.Path.Combine(Application.dataPath, "..", "Data", "qtable.csv");
                var st = new MazeAI.GameState();
                st.Reset(new MazeAI.MazeOriginal(), 100);
                var ql = new MazeAI.QLearner();
                ql.SetHeuristic(new MazeAI.HeuristicRafael());
                MazeAI.QLearner.WriteQtableToFile(ql.Learn(st, 500), qtable_filename);
                p = new MazeAI.QLPlayer(qtable_filename);
                iter = "  iteraciones=" + ql.first_goal_episode;
            }
            else p = new MazeAI.OSLAPlayer();

            var result = new MazeAI.Game().Run(new MazeAI.MazeOriginal(), p, 1f, 100, false);
            Debug.Log("[" + t + "] meta=" + result.reached_goal + "  pasos=" + result.iterations + iter);
        }
    }

    [MenuItem("Tools/Laberinto/Crear UI (Canvas) en la escena actual")]
    public static void CreateUIInCurrentScene()
    {
        var runner = Object.FindFirstObjectByType<MazeRunner>();
        if (runner == null) { Debug.LogWarning("[Laberinto] No hay ningún MazeRunner en la escena."); return; }
        AddUI(runner);
        EditorSceneManager.MarkSceneDirty(runner.gameObject.scene);
        EditorSceneManager.SaveScene(runner.gameObject.scene);
        Debug.Log("[Laberinto] UI creada en la escena " + runner.gameObject.scene.name);
    }

    static void AddUI(MazeRunner runner)
    {
        var old = GameObject.Find("UI");
        if (old != null) Object.DestroyImmediate(old);

        var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        int row = 0;
        runner.iterationsText = null;
        if (runner.technique == Technique.QLearning)
            runner.iterationsText = CreateText(canvasGo.transform, "IteracionesText", "Iteraciones: 0", row++);
        runner.stepsText = CreateText(canvasGo.transform, "PasosText", "Pasos: 0", row);

        EditorUtility.SetDirty(runner);
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string text, int row)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(30, -30 - row * 55);
        rt.sizeDelta = new Vector2(700, 50);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = 40;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.TopLeft;
        return t;
    }

    static Sprite Load(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + n + ".png");

    static void ConfigureSprite(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Debug.LogWarning("[Laberinto] No encuentro " + path); return; }
        if (imp.textureType == TextureImporterType.Sprite) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 64;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }
}
#endif
