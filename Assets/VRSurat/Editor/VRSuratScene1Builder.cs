#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates an editable, self-contained Unity 6 scene with no external 3D assets or
/// required package downloads. On first project import it creates the real .unity
/// scene file (not a demo image or a scene that exists only during Play Mode).
/// </summary>
[InitializeOnLoad]
public static class VRSuratScene1Builder
{
    private const string RootFolder = "Assets/VRSurat";
    private const string TextureFolder = RootFolder + "/Textures/";
    private const string MaterialFolder = RootFolder + "/Generated/Materials";
    public const string ScenePath = RootFolder + "/Scenes/Scene01_MainMenu.unity";

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static System.Random random;

    static VRSuratScene1Builder()
    {
        // Wait for importing/compiling to finish, then save an editable Scene asset.
        // Does not require Play mode.
        EditorApplication.delayCall += TryScheduleAutoCreate;
    }

    private static bool attemptedAutoCreate;

    private static void TryScheduleAutoCreate()
    {
        EditorApplication.update -= AutoCreateWhenReady;
        EditorApplication.update += AutoCreateWhenReady;
    }

    private static void AutoCreateWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        // Only once per assembly reload. The scene is saved on disk as .unity,
        // containing the editable Environment, Player, and UI object hierarchy.
        EditorApplication.update -= AutoCreateWhenReady;
        if (attemptedAutoCreate || File.Exists(ScenePath)) return;
        attemptedAutoCreate = true;
        if (!File.Exists(TextureFolder + "sign_quest_letter.png"))
        {
            Debug.LogWarning("[VR-SURAT] Tekstur belum lengkap. Jalankan menu VR-SURAT > 01 untuk membuat scene.");
            return;
        }
        try
        {
            CreateScene();
            Debug.Log("[VR-SURAT] Scene 1 tersimpan dan terbuka di SCENE MODE, dengan semua objek di Hierarchy.");
        }
        catch (Exception e)
        {
            Debug.LogError("[VR-SURAT] Scene gagal dibuat otomatis. Klik menu VR-SURAT > 01 untuk mencoba lagi. " + e);
        }
    }

    [MenuItem("VR-SURAT/01 - Buat atau Perbarui Scene 1 (Menu Utama)")]
    public static void CreateScene()
    {
        Directory.CreateDirectory(MaterialFolder);
        Directory.CreateDirectory(RootFolder + "/Scenes");
        materials.Clear();
        random = new System.Random(20261106);
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = RGB(179, 190, 193);
        RenderSettings.fog = false;
        QualitySettings.shadowDistance = 18f;

        Transform world = NewGroup("ENVIRONMENT - Ruang Kantor dan Arsip", null);
        BuildRoom(world);
        BuildFurniture(world);
        BuildDecorations(world);
        BuildLighting(world);

        Transform rig = NewGroup("PLAYER - XR Rig Root (Meta Quest Ready)", null);
        rig.position = new Vector3(0f, 0f, -3.6f);
        GameObject cameraObject = new GameObject("Main Camera - Tampilan Pemain");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(rig, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.66f, 0f);
        cameraObject.transform.localRotation = Quaternion.identity;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RGB(195, 214, 217);
        camera.fieldOfView = 66f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 70f;
        camera.allowHDR = true;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<VRSuratHeadTracking>();
        VRSuratDesktopMovement desktop = rig.gameObject.AddComponent<VRSuratDesktopMovement>();
        desktop.playerCamera = camera;

        Transform menuGroup = NewGroup("UI - Menu 3D (tombol raycast)", null);
        VRSuratMenuController controller = menuGroup.gameObject.AddComponent<VRSuratMenuController>();
        controller.playerCamera = camera;
        controller.xrRig = rig;
        controller.maxRayDistance = 15;

        Transform home = NewGroup("HOME - Menu Utama", menuGroup);
        controller.homePanel = home.gameObject;
        UIPlane("Papan Judul QUEST LETTER", "sign_quest_letter.png", new Vector3(0f, 2.60f, 0.68f),
            new Vector2(2.48f, .98f), home);
        MakeButton("01 - Mulai Game", "button_mulai.png", new Vector3(0f, 1.75f, .55f),
            new Vector2(1.48f, .30f), home, controller, VRSuratMenuController.MenuCommand.Start);
        MakeButton("02 - Pengaturan", "button_pengaturan.png", new Vector3(0f, 1.40f, .55f),
            new Vector2(1.48f, .30f), home, controller, VRSuratMenuController.MenuCommand.Settings);
        MakeButton("03 - Cara Main", "button_cara_main.png", new Vector3(0f, 1.05f, .55f),
            new Vector2(1.48f, .30f), home, controller, VRSuratMenuController.MenuCommand.Help);
        UIPlane("Keterangan judul", "subtitle.png", new Vector3(0f, .70f, .58f),
            new Vector2(2.4f, .19f), home);
        MakeButton("Keluar / Exit (opsional)", "button_keluar.png", new Vector3(2.57f, .67f, 1.1f),
            new Vector2(.81f, .16f), home, controller, VRSuratMenuController.MenuCommand.Exit);

        Transform overlays = NewGroup("OVERLAY - Panel Lanjutan", menuGroup);
        controller.overlays = overlays.gameObject;
        Transform select = NewGroup("Pilih Game (mockup Scene 2)", overlays);
        Transform settings = NewGroup("Pengaturan Audio", overlays);
        Transform tutorial = NewGroup("Tutorial / Cara Main", overlays);
        Transform comingSoon = NewGroup("Lanjutan Scene 2", overlays);
        controller.selectGamePanel = select.gameObject;
        controller.settingsPanel = settings.gameObject;
        controller.helpPanel = tutorial.gameObject;
        controller.comingSoonPanel = comingSoon.gameObject;

        UIPlane("Panel Pilih Game", "modal_pilih_game.png", new Vector3(0f, 1.81f, .41f), new Vector2(4.40f, 2.72f), select);
        MakeButton("Sorter", "button_sorter.png", new Vector3(-.92f, 1.48f, .30f), new Vector2(1.55f, .32f), select, controller, VRSuratMenuController.MenuCommand.Sorter);
        MakeButton("Puzzle", "button_puzzle.png", new Vector3(.92f, 1.48f, .30f), new Vector2(1.55f, .32f), select, controller, VRSuratMenuController.MenuCommand.Puzzle);
        MakeButton("Kembali dari Pilih Game", "button_kembali.png", new Vector3(0f, .64f, .30f), new Vector2(1.15f, .24f), select, controller, VRSuratMenuController.MenuCommand.Back);

        UIPlane("Panel Pengaturan", "modal_pengaturan.png", new Vector3(0f, 1.81f, .41f), new Vector2(4.40f, 2.72f), settings);
        controller.audioOnButton = MakeButton("Matikan Audio", "button_aktif.png", new Vector3(0f, 1.39f, .30f), new Vector2(2.15f, .32f), settings, controller, VRSuratMenuController.MenuCommand.ToggleAudio).gameObject;
        controller.audioOffButton = MakeButton("Nyalakan Audio", "button_nonaktif.png", new Vector3(0f, 1.39f, .30f), new Vector2(2.15f, .32f), settings, controller, VRSuratMenuController.MenuCommand.ToggleAudio).gameObject;
        MakeButton("Kembali dari Pengaturan", "button_kembali.png", new Vector3(0f, .64f, .30f), new Vector2(1.15f, .24f), settings, controller, VRSuratMenuController.MenuCommand.Back);

        UIPlane("Panel Tutorial", "modal_cara_main.png", new Vector3(0f, 1.81f, .41f), new Vector2(4.40f, 2.72f), tutorial);
        MakeButton("Kembali dari Tutorial", "button_kembali.png", new Vector3(0f, .64f, .30f), new Vector2(1.15f, .24f), tutorial, controller, VRSuratMenuController.MenuCommand.Back);

        UIPlane("Info Scene 2 Belum Ditambahkan", "modal_belum_ada.png", new Vector3(0f, 1.81f, .41f), new Vector2(4.40f, 2.72f), comingSoon);
        MakeButton("Menu Utama", "button_main_menu.png", new Vector3(0f, .64f, .30f), new Vector2(1.25f, .24f), comingSoon, controller, VRSuratMenuController.MenuCommand.Back);

        overlays.gameObject.SetActive(false);
        controller.audioOffButton.SetActive(false);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        if (!saved) throw new InvalidOperationException("Unity tidak dapat menyimpan " + ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorSceneManager.OpenScene(ScenePath);
        Selection.activeGameObject = home.gameObject;
        // In Scene mode the office and menu are visible immediately, even before Play.
        SceneView view = EditorWindow.GetWindow<SceneView>();
        if (view != null)
        {
            view.pivot = new Vector3(0f, 1.8f, 1.4f);
            view.rotation = Quaternion.Euler(8f, 0f, 0f);
            view.size = 5.7f;
            view.Repaint();
            view.Focus();
        }
        Debug.Log("[VR-SURAT] Scene EDITABLE tersimpan: " + ScenePath + ". Buka tab Scene, lihat Hierarchy.");
    }

    [MenuItem("VR-SURAT/02 - Buka Scene 1 (Menu Utama)")]
    private static void OpenScene()
    {
        if (!File.Exists(ScenePath)) CreateScene();
        else EditorSceneManager.OpenScene(ScenePath);
    }

    private static Transform NewGroup(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, string mat,
        Vector3? euler = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.eulerAngles = euler.Value;
        go.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        go.isStatic = true;
        return go;
    }

    private static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 scale,
        string mat, Vector3? euler = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.eulerAngles = euler.Value;
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        go.isStatic = true;
        return go;
    }

    private static GameObject Cylinder(string name, Transform parent, Vector3 position, Vector3 scale,
        string mat, Vector3? euler = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.eulerAngles = euler.Value;
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        go.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        go.isStatic = true;
        return go;
    }

    private static Material Mat(string key)
    {
        if (materials.TryGetValue(key, out Material existing) && existing != null) return existing;
        string path = MaterialFolder + "/" + key + ".mat";
        Material asset = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (asset == null)
        {
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            if (shader == null) throw new InvalidOperationException("Shader Standard/Diffuse tidak tersedia di proyek. Gunakan template 3D Built-in atau pasang URP.");
            asset = new Material(shader);
            Color col;
            switch (key)
            {
                case "WallCream": col = RGB(220, 221, 198); break;
                case "WallWarm": col = RGB(229, 225, 200); break;
                case "Ceiling": col = RGB(241, 239, 227); break;
                case "Floor": col = RGB(192, 164, 113); break;
                case "FloorStripe": col = RGB(172, 144, 95); break;
                case "Skirting": col = RGB(97, 74, 59); break;
                case "Wood": col = RGB(110, 77, 62); break;
                case "WoodLight": col = RGB(143, 108, 80); break;
                case "WoodDark": col = RGB(75, 54, 48); break;
                case "Cabinet": col = RGB(119, 95, 80); break;
                case "Door": col = RGB(151, 119, 102); break;
                case "Metal": col = RGB(180, 186, 183); break;
                case "White": col = RGB(246, 242, 219); break;
                case "Paper": col = RGB(244, 245, 231); break;
                case "Blue": col = RGB(33, 105, 153); break;
                case "Navy": col = RGB(31, 54, 90); break;
                case "PlantDark": col = RGB(39, 105, 71); break;
                case "Plant": col = RGB(54, 136, 84); break;
                case "PlantLight": col = RGB(82, 157, 90); break;
                case "Pot": col = RGB(173, 207, 210); break;
                case "Black": col = RGB(35, 39, 43); break;
                case "BookTeal": col = RGB(62, 129, 139); break;
                case "BookPink": col = RGB(182, 111, 115); break;
                case "BookGold": col = RGB(176, 151, 85); break;
                case "BookGreen": col = RGB(89, 122, 99); break;
                case "BookBlue": col = RGB(68, 97, 138); break;
                case "BookCream": col = RGB(208, 201, 170); break;
                case "Lamp": col = RGB(236, 210, 156); break;
                default: col = Color.white; break;
            }
            asset.color = col;
            if (asset.HasProperty("_Metallic")) asset.SetFloat("_Metallic", key == "Metal" ? .35f : 0f);
            if (asset.HasProperty("_Smoothness")) asset.SetFloat("_Smoothness", .3f);
            AssetDatabase.CreateAsset(asset, path);
        }
        materials[key] = asset;
        return asset;
    }

    private static Material TexturedMat(string pngName)
    {
        string key = "UI_" + Path.GetFileNameWithoutExtension(pngName);
        if (materials.TryGetValue(key, out Material mat) && mat != null) return mat;
        string path = MaterialFolder + "/" + key + ".mat";
        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            string texPath = TextureFolder + pngName;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            if (tex == null) throw new FileNotFoundException("Texture missing in Unity: " + texPath);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("Shader Unlit tidak ditemukan. Cek Render Pipeline Unity.");
            mat = new Material(shader);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (urp)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            mat.color = Color.white;
            AssetDatabase.CreateAsset(mat, path);
        }
        materials[key] = mat;
        return mat;
    }

    private static GameObject UIPlane(string name, string pngName, Vector3 pos, Vector2 dimensions, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        // Unity Quad normal points towards -Z. The player stands at -Z, so face the quad forward.
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(dimensions.x, dimensions.y, 1);
        go.GetComponent<Renderer>().sharedMaterial = TexturedMat(pngName);
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        return go;
    }

    private static VRSuratMenuTarget MakeButton(string name, string png, Vector3 position, Vector2 dimensions,
        Transform parent, VRSuratMenuController controller, VRSuratMenuController.MenuCommand command)
    {
        GameObject go = UIPlane(name, png, position, dimensions, parent);
        BoxCollider col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(1f, 1f, .09f);
        VRSuratMenuTarget button = go.AddComponent<VRSuratMenuTarget>();
        button.command = command;
        button.controller = controller;
        return button;
    }

    private static Color RGB(byte red, byte green, byte blue)
    {
        return new Color32(red, green, blue, 255);
    }

    private static void BuildRoom(Transform p)
    {
        Cube("Lantai - kayu terang", p, new Vector3(0, -.12f, .5f), new Vector3(8.25f, .22f, 9.0f), "Floor");
        for (int i = 0; i < 18; i++)
        {
            float x = -3.94f + i * .46f;
            Cube("Garis lantai " + (i+1).ToString("00"), p, new Vector3(x, .001f, .5f),
                new Vector3(.013f, .005f, 8.78f), "FloorStripe");
        }
        Cube("Dinding belakang", p, new Vector3(0, 1.94f, 4.55f), new Vector3(8.2f, 3.98f, .2f), "WallCream");
        Cube("Dinding kiri", p, new Vector3(-4.05f, 1.9f, .5f), new Vector3(.18f, 3.90f, 8.95f), "WallWarm");
        Cube("Dinding kanan", p, new Vector3(4.05f, 1.9f, .5f), new Vector3(.18f, 3.90f, 8.95f), "WallWarm");
        Cube("Langit-langit", p, new Vector3(0, 3.93f, .5f), new Vector3(8.2f, .14f, 9.0f), "Ceiling");
        Cube("Panel kayu belakang", p, new Vector3(0, .55f, 4.41f), new Vector3(8.0f, 1.1f, .08f), "WoodDark");
        Cube("Garis list belakang", p, new Vector3(0, 1.1f, 4.36f), new Vector3(8.0f, .07f, .12f), "Skirting");
        Cube("List bawah kiri", p, new Vector3(-3.91f, .18f, .5f), new Vector3(.11f, .35f, 8.85f), "Skirting");
        Cube("List bawah kanan", p, new Vector3(3.91f, .18f, .5f), new Vector3(.11f, .35f, 8.85f), "Skirting");

        // Large window + view, deliberately not using an external skybox or city asset.
        UIPlane("Pemandangan kota melalui kaca", "window_view.png", new Vector3(0f, 2.53f, 4.40f),
            new Vector2(4.08f, 1.55f), p);
        Cube("Bingkai jendela atas", p, new Vector3(0, 3.35f, 4.31f), new Vector3(4.33f, .15f, .13f), "White");
        Cube("Bingkai jendela bawah", p, new Vector3(0, 1.74f, 4.31f), new Vector3(4.33f, .18f, .17f), "White");
        Cube("Bingkai jendela kiri", p, new Vector3(-2.12f, 2.54f, 4.31f), new Vector3(.15f, 1.74f, .13f), "White");
        Cube("Bingkai jendela kanan", p, new Vector3(2.12f, 2.54f, 4.31f), new Vector3(.15f, 1.74f, .13f), "White");
        for (int i = -1; i <= 1; i++)
        {
            if (i == 0) continue;
            Cube("Sekat kaca vertikal " + i, p, new Vector3(i * 1.04f, 2.54f, 4.28f),
                new Vector3(.095f, 1.65f, .11f), "White");
        }
        Cube("Sekat kaca horizontal", p, new Vector3(0, 2.68f, 4.28f), new Vector3(4.18f, .084f, .10f), "White");
        Cube("Ambang jendela kayu", p, new Vector3(0, 1.68f, 4.15f), new Vector3(4.48f, .10f, .38f), "WoodLight");
        // A soft runner on the left of the desk.
        Cube("Alas karpet area meja", p, new Vector3(.20f, .013f, 2.25f), new Vector3(3.15f, .017f, 2.28f), "BookCream");
    }

    private static void BuildFurniture(Transform p)
    {
        // Tall left bookcases: silhouette and colored file binders like storyboard S1.
        Transform bookshelves = NewGroup("Lemari buku kiri dan arsip", p);
        for (int b = 0; b < 2; b++)
        {
            float bx = -3.31f + b * 1.08f;
            float front = 3.15f;
            Cube("Kiri - lemari belakang " + b, bookshelves, new Vector3(bx, 1.65f, front+.28f),
                new Vector3(1.03f, 3.28f, .10f), "WoodDark");
            Cube("Sisi kiri lemari", bookshelves, new Vector3(bx-.52f,1.64f,front), new Vector3(.09f,3.25f,.65f),"Wood");
            Cube("Sisi kanan lemari", bookshelves, new Vector3(bx+.52f,1.64f,front), new Vector3(.09f,3.25f,.65f),"Wood");
            for (int s=0;s<5;s++)
            {
                float shelfY=.23f+s*.72f;
                Cube("Rak horizontal " + b + "-" + s, bookshelves,
                    new Vector3(bx, shelfY, front), new Vector3(1.10f,.09f,.71f),"WoodLight");
                if (s==0) continue;
                float bookStart=bx-.43f;
                float px=bookStart;
                for (int n=0;n<11;n++)
                {
                    float width=.048f+(float)random.NextDouble()*.025f;
                    float height=.32f+(float)random.NextDouble()*.22f;
                    string[] palette={"BookTeal","BookPink","BookGold","BookGreen","BookBlue","BookCream"};
                    Cube("Map arsip / Buku " + b + "-" + s + "-" + n, bookshelves,
                        new Vector3(px, shelfY+.05f+height/2f, front-.145f),
                        new Vector3(width,height,.24f), palette[random.Next(palette.Length)]);
                    px+=width+.012f;
                    if(px>bx+.41f) break;
                }
            }
            Cube("Kaki lemari / kabinet", bookshelves, new Vector3(bx,.29f,front-.03f),
                new Vector3(1.01f,.57f,.62f), "Cabinet");
            Cube("Handle pintu kabinet", bookshelves, new Vector3(bx+.27f,.32f,front-.37f),
                new Vector3(.025f,.15f,.022f), "Metal");
        }

        Transform rightWardrobe = NewGroup("Lemari kanan dan kabinet", p);
        Cube("Badan lemari tinggi", rightWardrobe, new Vector3(3.03f, 1.80f, 3.08f), new Vector3(1.28f,3.42f,.9f),"WoodDark");
        Cube("Pintu kiri", rightWardrobe,new Vector3(2.72f,1.85f,2.59f),new Vector3(.58f,3.15f,.06f),"Door");
        Cube("Pintu kanan", rightWardrobe,new Vector3(3.34f,1.85f,2.59f),new Vector3(.58f,3.15f,.06f),"Door");
        Cylinder("Gagang lemari kiri", rightWardrobe,new Vector3(2.96f,1.77f,2.53f),new Vector3(.022f,.10f,.022f),"Metal");
        Cylinder("Gagang lemari kanan", rightWardrobe,new Vector3(3.10f,1.77f,2.53f),new Vector3(.022f,.10f,.022f),"Metal");
        Cube("Kabinet kanan bawah", rightWardrobe, new Vector3(3.20f,.47f,1.30f),new Vector3(1.40f,.86f,1.15f),"Wood");
        Cube("Tutup kabinet kanan", rightWardrobe,new Vector3(3.2f,.91f,1.30f),new Vector3(1.48f,.09f,1.19f),"WoodLight");
        Cube("Pintu kabinet kanan 1", rightWardrobe,new Vector3(2.86f,.46f,.70f),new Vector3(.62f,.72f,.04f),"Door");
        Cube("Pintu kabinet kanan 2", rightWardrobe,new Vector3(3.52f,.46f,.70f),new Vector3(.62f,.72f,.04f),"Door");
        Cylinder("Handle kabinet bawah 1", rightWardrobe,new Vector3(3.10f,.55f,.66f),new Vector3(.022f,.075f,.022f),"Metal");
        Cylinder("Handle kabinet bawah 2", rightWardrobe,new Vector3(3.27f,.55f,.66f),new Vector3(.022f,.075f,.022f),"Metal");

        Transform desk = NewGroup("Meja kerja kantor", p);
        Cube("Meja top kayu", desk,new Vector3(.20f,.89f,2.68f),new Vector3(2.60f,.14f,1.20f),"WoodLight");
        for (int side=-1;side<=1;side+=2)
        for(int depth=-1;depth<=1;depth+=2)
            Cube("Kaki meja",desk,new Vector3(.20f+side*1.17f,.45f,2.68f+depth*.47f),new Vector3(.13f,.82f,.14f),"WoodDark");
        Cube("Panel depan meja",desk,new Vector3(.2f,.52f,3.05f),new Vector3(2.25f,.56f,.07f),"Wood");
        Cube("Laci meja",desk,new Vector3(1.03f,.60f,2.05f),new Vector3(.62f,.45f,.08f),"Wood");
        Cube("Gagang laci",desk,new Vector3(1.03f,.64f,1.99f),new Vector3(.21f,.035f,.028f),"Metal");
        for(int i=0;i<4;i++)
        Cube("Tumpukan dokumen - " + i,desk,new Vector3(-.65f,.99f+i*.018f,2.65f),
            new Vector3(.40f,.018f,.32f),"Paper");
        Cube("Laptop tutup",desk,new Vector3(.45f,1.12f,2.75f),new Vector3(.60f,.035f,.41f),"Black",new Vector3(-10f,0f,0f));
        Cube("Laptop screen",desk,new Vector3(.45f,1.35f,3.04f),new Vector3(.62f,.44f,.035f),"Navy",new Vector3(-17f,0f,0f));

        Transform chair = NewGroup("Kursi kantor",p);
        Cube("Dudukan kursi",chair,new Vector3(-.1f,.62f,1.66f),new Vector3(.69f,.12f,.64f),"WoodDark");
        Cube("Sandaran kursi",chair,new Vector3(-.1f,1.13f,1.98f),new Vector3(.73f,.86f,.12f),"Cabinet",new Vector3(-9f,0f,0f));
        for(int i=-1;i<=1;i+=2)
            Cube("Kaki kursi",chair,new Vector3(-.1f+i*.25f,.30f,1.65f),new Vector3(.07f,.60f,.07f),"Metal");
    }

    private static void BuildDecorations(Transform p)
    {
        Plant(p,new Vector3(1.95f,.42f,3.49f),1.05f,"Tanaman dekat jendela");
        Plant(p,new Vector3(-1.96f,.52f,4.06f),.74f,"Tanaman di sisi kiri");
        Plant(p,new Vector3(3.16f,1.00f,1.12f),.46f,"Tanaman mini di kabinet");

        Transform noticeboard=NewGroup("Papan pengumuman",p);
        Cube("Papan pengumuman kantor",noticeboard,new Vector3(3.91f,2.35f,.3f),new Vector3(.07f,1.5f,1.26f),"WoodLight");
        Cube("Isi papan",noticeboard,new Vector3(3.86f,2.36f,.3f),new Vector3(.01f,1.31f,1.02f),"BookCream");
        for(int j=0;j<3;j++)
        Cube("Memo di papan "+j,noticeboard,new Vector3(3.82f,2.78f-j*.34f,.30f),new Vector3(.013f,.22f,.61f),"Paper");

        Transform wallFrames=NewGroup("Hiasan minimalis",p);
        for(int i=0;i<2;i++)
        {
            float x= -2.96f +i*.74f;
            Cube("Bingkai sertifikat",wallFrames,new Vector3(x,2.60f,4.29f),new Vector3(.59f,.72f,.08f),"WoodDark");
            Cube("Kertas sertifikat",wallFrames,new Vector3(x,2.60f,4.22f),new Vector3(.50f,.63f,.015f),"Paper");
            for(int line=0;line<3;line++)
            Cube("Garis sertifikat",wallFrames,new Vector3(x,2.7f-line*.13f,4.202f),new Vector3(.35f,.015f,.008f),"BookTeal");
        }
        // A small overhead lamp above the work area.
        Cylinder("Lampu gantung",p,new Vector3(0,3.52f,2.80f),new Vector3(.37f,.09f,.37f),"Lamp");
        Cylinder("Kabel lampu",p,new Vector3(0,3.78f,2.8f),new Vector3(.015f,.18f,.015f),"Metal");
    }

    private static void Plant(Transform p,Vector3 origin,float scale,string name)
    {
        Transform root=NewGroup(name,p);
        Cylinder("Pot tanaman",root,origin,new Vector3(.32f*scale,.35f*scale,.32f*scale),"Pot");
        Cylinder("Batang",root,origin+Vector3.up*.64f*scale,new Vector3(.036f*scale,.47f*scale,.036f*scale),"WoodDark");
        for(int i=0;i<11;i++)
        {
            float theta=(float)(i*2.39996322972865);
            float h=.55f+.14f*(i%4);
            Vector3 pos=origin+new Vector3((float)Math.Cos(theta)*.30f*scale,
                h*scale+.16f*scale,(float)Math.Sin(theta)*.30f*scale);
            Sphere("Daun " + i,root,pos,new Vector3(.25f*scale,.57f*scale,.16f*scale),
                i%3==0?"PlantLight":i%2==0?"PlantDark":"Plant",
                new Vector3(20f,(float)(theta*180/Math.PI),26f));
        }
    }

    private static void BuildLighting(Transform p)
    {
        GameObject sun=new GameObject("Directional Light - Matahari Pagi");
        sun.transform.SetParent(p,false);
        sun.transform.rotation=Quaternion.Euler(38f,-34f,0f);
        Light sunLight=sun.AddComponent<Light>();
        sunLight.type=LightType.Directional;
        sunLight.color=RGB(255,244,225);
        sunLight.intensity=1.15f;
        sunLight.shadows=LightShadows.Soft;
        sunLight.shadowStrength=.58f;

        GameObject fill=new GameObject("Area Lamp - Pantulan jendela");
        fill.transform.SetParent(p,false);
        fill.transform.position=new Vector3(0,3.2f,3.3f);
        Light fillLight=fill.AddComponent<Light>();
        fillLight.type=LightType.Point;
        fillLight.color=RGB(229,243,255);
        fillLight.intensity=5.8f;
        fillLight.range=7.0f;
        fillLight.shadows=LightShadows.None;

        GameObject deskLight=new GameObject("Lampu kerja - warm glow");
        deskLight.transform.SetParent(p,false);
        deskLight.transform.position=new Vector3(0f,3.30f,2.70f);
        Light light=deskLight.AddComponent<Light>();
        light.type=LightType.Point;
        light.color=RGB(255,216,163);
        light.intensity=1.3f;
        light.range=3.0f;
        deskLight.AddComponent<VRSuratDeskGlow>();
    }
}
#endif
