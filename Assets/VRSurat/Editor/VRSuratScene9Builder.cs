#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// VR-SURAT Scene 9 builder. Creates one editable .unity scene and registers it.
/// Non-destructive: never saves or regenerates Scene 1-4, 7 or 8.
/// The existing Scene 7 button already navigates to Scene09_Quiz by name.
/// </summary>
public static class VRSuratScene9Builder
{
    private const string Root = "Assets/VRSurat";
    private const string Scene9 = Root + "/Scenes/Scene09_Quiz.unity";
    private const string Scene7 = Root + "/Scenes/Scene07_GameOver.unity";
    private const string Scene4 = Root + "/Scenes/Scene04_AnalisisSurat.unity";
    private const string Scene1 = Root + "/Scenes/Scene01_MainMenu.unity";
    private const string TexDir = Root + "/Textures/Scene9/";
    private const string MatDir = Root + "/Generated/Scene09_Materials/";
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    [MenuItem("VR-SURAT/24 - BUAT Scene 9 Kuis")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Matikan Play Mode", "Scene 9 harus dibuat pada Edit Mode.", "OK");
            return;
        }
        if (!File.Exists(TexDir + "s9_frame.png") || !File.Exists(TexDir + "s9_option.png"))
        {
            EditorUtility.DisplayDialog("Aset Scene 9 belum ada",
                "Jalankan PASANG_SCENE9_KUIS.bat dahulu, pilih folder UTAMA proyek Unity.", "OK");
            return;
        }
        if (File.Exists(Scene9))
        {
            RegisterScene();
            EditorUtility.DisplayDialog("Scene 9 sudah ada",
                "Scene09_Quiz.unity sudah ada, jadi tidak ditimpa. Gunakan menu 25 untuk membuka scene.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            materials.Clear();

            string sourcePath = File.Exists(Scene7) ? Scene7 : (File.Exists(Scene4) ? Scene4 : Scene1);
            bool hasSource = File.Exists(sourcePath);
            Scene source = default(Scene);
            if (hasSource) source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Single);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                hasSource ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.80f, .82f, .87f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            bool copiedRoom = false;
            bool copiedXR = false;
            if (hasSource)
            {
                foreach (GameObject original in source.GetRootGameObjects())
                {
                    string name = original.name.ToLowerInvariant();
                    bool copy = false;
                    if (name.StartsWith("environment") && !copiedRoom)
                    { copiedRoom = true; copy = true; }
                    else if (name.StartsWith("xr origin") && !copiedXR)
                    { copiedXR = true; copy = true; }
                    else if (name == "xr interaction manager" || name == "xrinteractionmanager" ||
                        name.StartsWith("xr device simulator") || name == "eventsystem")
                        copy = true;
                    if (!copy) continue;
                    GameObject instance = UnityEngine.Object.Instantiate(original);
                    instance.name = original.name;
                    SceneManager.MoveGameObjectToScene(instance, scene);
                }
                EditorSceneManager.CloseScene(source, true);
                SceneManager.SetActiveScene(scene);
            }
            if (!copiedRoom) AddFallbackRoom();
            if (copiedXR && !HasXRInteractionManager(scene))
            {
                Type xrManager = FindXRIType("XRInteractionManager");
                if (xrManager != null)
                    new GameObject("XR Interaction Manager").AddComponent(xrManager);
            }

            Camera cam = FindXRMainCamera(scene);
            if (cam == null) cam = CreateDesktopCamera();
            else
            {
                Transform rigRoot = cam.transform;
                while (rigRoot.parent != null) rigRoot = rigRoot.parent;
                rigRoot.rotation = Quaternion.identity;
                rigRoot.position += new Vector3(0f, 1.70f, -3.4f) - cam.transform.position;
                cam.tag = "MainCamera";
                cam.gameObject.SetActive(true);
            }
            foreach (AudioListener listener in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (listener.gameObject.scene == scene && listener.gameObject != cam.gameObject)
                    listener.enabled = false;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.GetComponent<AudioListener>().enabled = true;

            BuildUI(cam);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene9))
                throw new IOException("Tidak dapat menyimpan scene: " + Scene9);
            RegisterScene();
            EditorSceneManager.OpenScene(Scene9, OpenSceneMode.Single);
            FocusSceneView();
            Debug.Log("[VR-SURAT S9] Scene09_Quiz dibuat, terdaftar di Build Profiles, 15 soal tersedia. Scene 1-4, 7, 8 tidak dimodifikasi.");
            EditorUtility.DisplayDialog("Scene 9 Kuis BERHASIL",
                "Scene09_Quiz dibuat dalam proyek yang sama.\n\n" +
                "15 soal pilihan ganda (+5 benar / -5 salah).\n" +
                "Tombol Mulai Kuis dari Scene 7 sudah mengarah ke Scene 9.\n" +
                "Objeknya dapat diedit lewat Scene Mode dan Hierarchy.\n\n" +
                "Scene 10 belum dibuat, sehingga hasil sementara ditampilkan di Scene 9.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT S9] ERROR: " + ex);
            EditorUtility.DisplayDialog("Gagal membuat Scene 9", ex.Message + "\nPeriksa Console merah pertama.", "OK");
        }
    }

    [MenuItem("VR-SURAT/25 - BUKA Scene 9 Kuis")]
    public static void Open()
    {
        if (!File.Exists(Scene9))
        {
            EditorUtility.DisplayDialog("Scene 9 belum ada", "Jalankan menu nomor 24 dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Scene9, OpenSceneMode.Single);
        FocusSceneView();
    }

    [MenuItem("VR-SURAT/26 - CEK Scene 7 ke Scene 9")]
    public static void Check()
    {
        bool scene9List = EditorBuildSettings.scenes.Any(s => s.path == Scene9 && s.enabled);
        bool scene7List = EditorBuildSettings.scenes.Any(s => s.path == Scene7 && s.enabled);
        EditorUtility.DisplayDialog("Status Scene 9",
            "Scene 7 Game Over: " + (File.Exists(Scene7) ? "ADA" : "BELUM ADA") + "\n" +
            "Scene 9 Kuis: " + (File.Exists(Scene9) ? "ADA" : "BELUM DIBUAT") + "\n" +
            "Scene 7 di Build Profiles: " + (scene7List ? "YA" : "BELUM") + "\n" +
            "Scene 9 di Build Profiles: " + (scene9List ? "YA" : "BELUM") + "\n\n" +
            "Koneksi Game Over -> Kuis memakai tombol existing Scene 7.\n" +
            "Tidak perlu membuat ulang atau mengubah Scene 7.", "OK");
    }

    private static void RegisterScene()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        int index = scenes.FindIndex(s => s.path == Scene9);
        if (index >= 0) scenes[index] = new EditorBuildSettingsScene(Scene9, true);
        else scenes.Add(new EditorBuildSettingsScene(Scene9, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void BuildUI(Camera cam)
    {
        Transform all = Group("UI - SCENE 9 KUIS (SEMUA EDITABLE)", null);
        VRSuratQuizController controller = all.gameObject.AddComponent<VRSuratQuizController>();
        controller.playerCamera = cam;
        Transform quiz = Group("KUIS - 15 SOAL PILIHAN GANDA", all);
        Transform results = Group("HASIL KUIS - SELESAI", all);
        controller.questionPanel = quiz.gameObject;
        controller.resultPanel = results.gameObject;

        // Blue outer frame and card. Text is a real editable TextMesh, not baked into image.
        Quad("PANEL BIRU - Frame Kuis", "s9_frame.png", new Vector3(0f, 1.68f, -.78f), new Vector2(3.92f, 2.84f), quiz);
        Quad("KARTU PUTIH - Isi Pertanyaan", "s9_white.png", new Vector3(0f, 1.50f, -.87f), new Vector2(3.58f, 2.25f), quiz);
        Quad("HEADER BIRU", "s9_header.png", new Vector3(0f, 2.87f, -1.02f), new Vector2(3.62f, .29f), quiz);
        controller.questionCounter = Text("Kuis X dari 15", "KUIS 1/15", new Vector3(-1.09f, 2.86f, -1.10f), .065f, 84, Color.white, TextAnchor.MiddleCenter, quiz);
        controller.scoreCounter = Text("Skor selama kuis", "SKOR: 0", new Vector3(1.15f, 2.86f, -1.10f), .065f, 84, Color.white, TextAnchor.MiddleCenter, quiz);
        controller.questionText = Text("PERTANYAAN (berubah otomatis)", "Pilih jenis surat yang paling sesuai.", new Vector3(0f, 2.40f, -1.09f), .062f, 84, new Color(.12f,.20f,.31f), TextAnchor.UpperCenter, quiz);
        controller.options = new VRSuratQuizButton[4];
        float[] y = {1.89f, 1.51f, 1.13f, .75f};
        for(int i = 0; i < 4; i++)
        {
            VRSuratQuizButton option = Button("JAWABAN " + (char)('A' + i), "s9_option.png",
                new Vector3(0f, y[i], -1.04f), new Vector2(3.18f, .31f), quiz,
                controller, VRSuratQuizButton.Command.Answer, i);
            option.SetLabel("" + (char)('A' + i) + ". Pilihan jawaban " + (i + 1));
            controller.options[i] = option;
        }
        controller.feedbackText = Text("FEEDBACK benar atau salah", "Pilih satu jawaban.",
            new Vector3(0f, .43f, -1.09f), .052f, 76, new Color(.18f,.38f,.65f), TextAnchor.MiddleCenter, quiz);
        controller.timerText = Text("Waktu dinamis", "WAKTU 00:00",
            new Vector3(0f, .18f, -1.10f), .040f, 72, new Color(.84f,.91f,1f), TextAnchor.MiddleCenter, quiz);
        VRSuratQuizButton back = Button("KEMBALI KE GAME OVER", "s9_back.png",
            new Vector3(0f, -.08f, -1.04f), new Vector2(1.62f, .23f), quiz,
            controller, VRSuratQuizButton.Command.GameOver, 0);
        back.SetLabel("KEMBALI GAME OVER");

        Quad("HASIL - Frame", "s9_result.png", new Vector3(0f, 1.68f, -.78f), new Vector2(3.92f, 2.84f), results);
        controller.resultTitle = Text("KUIS SELESAI", "KUIS SELESAI!", new Vector3(0f, 2.66f, -1.08f), .124f, 96,
            new Color(.12f,.37f,.74f), TextAnchor.MiddleCenter, results);
        controller.resultSummary = Text("Skor akhir", "SKOR AKHIR  0", new Vector3(0f, 2.15f, -1.08f), .100f, 88,
            new Color(.10f,.18f,.30f), TextAnchor.MiddleCenter, results);
        controller.resultDetails = Text("Benar salah dan waktu", "BENAR 0  SALAH 0", new Vector3(0f, 1.66f, -1.08f), .067f, 80,
            new Color(.18f,.29f,.44f), TextAnchor.MiddleCenter, results);
        controller.resultInfo = Text("Info lanjut scene 10", "Rekap nilai kuis.", new Vector3(0f, 1.18f, -1.08f), .041f, 73,
            new Color(.30f,.35f,.40f), TextAnchor.MiddleCenter, results);
        VRSuratQuizButton retry = Button("HASIL - ULANGI KUIS", "s9_retry.png", new Vector3(0f, .83f, -1.04f), new Vector2(2.15f, .28f), results,
            controller, VRSuratQuizButton.Command.RetryQuiz, 0);
        retry.SetLabel("ULANGI KUIS");
        VRSuratQuizButton home = Button("HASIL - MENU UTAMA", "s9_home.png", new Vector3(0f, .49f, -1.04f), new Vector2(2.15f, .28f), results,
            controller, VRSuratQuizButton.Command.MenuUtama, 0);
        home.SetLabel("MENU UTAMA");
        VRSuratQuizButton next = Button("HASIL - LANJUT SCENE 10", "s9_next.png", new Vector3(0f, .15f, -1.04f), new Vector2(2.15f, .28f), results,
            controller, VRSuratQuizButton.Command.HasilSesi, 0);
        next.SetLabel("LIHAT HASIL SESI");
        results.gameObject.SetActive(false);
    }

    private static VRSuratQuizButton Button(string name, string image, Vector3 pos, Vector2 size,
        Transform parent, VRSuratQuizController controller, VRSuratQuizButton.Command command, int answerIndex)
    {
        GameObject panel = Quad(name, image, pos, size, parent);
        BoxCollider collider = panel.AddComponent<BoxCollider>();
        collider.size = new Vector3(1f, 1f, .10f);
        VRSuratQuizButton button = panel.AddComponent<VRSuratQuizButton>();
        button.controller = controller;
        button.command = command;
        button.answerIndex = answerIndex;
        button.panelRenderer = panel.GetComponent<MeshRenderer>();
        button.normalMaterial = GetMaterial(image);
        button.hoverMaterial = GetMaterial(image == "s9_option.png" ? "s9_hover.png" : "s9_navhover.png");
        button.correctMaterial = GetMaterial("s9_correct.png");
        button.wrongMaterial = GetMaterial("s9_wrong.png");
        button.textLabel = Text("Label Tombol", name, new Vector3(0f, 0f, -.07f), .061f, 85,
            image == "s9_option.png" ? new Color(.11f,.22f,.35f) : Color.white,
            TextAnchor.MiddleCenter, panel.transform, true);
        // Undo the parent quad's aspect-ratio scale so glyphs stay undistorted.
        button.textLabel.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
        // All labels are real editable child objects in the Hierarchy.
        Type simple = FindXRIType("XRSimpleInteractable");
        if (simple != null)
        {
            panel.AddComponent(simple);
            panel.AddComponent<VRSuratQuizXRSelect>();
        }
        return button;
    }

    private static GameObject Quad(string name, string texture, Vector3 world, Vector2 size, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = GetMaterial(texture);
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    private static TextMesh Text(string name, string value, Vector3 position, float characterSize,
        int fontSize, Color color, TextAnchor anchor, Transform parent, bool local = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (local) go.transform.localPosition = position;
        else go.transform.position = position;
        go.transform.localRotation = Quaternion.identity;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = value;
        tm.fontSize = fontSize;
        tm.characterSize = characterSize;
        tm.anchor = anchor;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.richText = false;
        return tm;
    }

    private static Transform Group(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static Camera FindXRMainCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name.StartsWith("XR Origin", StringComparison.OrdinalIgnoreCase))
            {
                Camera camera = root.GetComponentsInChildren<Camera>(true).FirstOrDefault();
                if (camera != null) return camera;
            }
        return null;
    }

    private static Camera CreateDesktopCamera()
    {
        Transform player = Group("PLAYER - Desktop Preview", null);
        GameObject go = new GameObject("Main Camera - Scene 9");
        go.transform.SetParent(player, false);
        go.transform.position = new Vector3(0f, 1.7f, -3.4f);
        go.transform.rotation = Quaternion.identity;
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.fieldOfView = 65f;
        cam.nearClipPlane = .025f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    private static void AddFallbackRoom()
    {
        Transform env = Group("ENVIRONMENT - Kantor Arsip Sederhana", null);
        Cube("Lantai", new Vector3(0f, -.05f, 0f), new Vector3(5f, .1f, 8f), new Color(.72f,.60f,.45f), env);
        Cube("Dinding Belakang", new Vector3(0f, 2.1f, 2.1f), new Vector3(5f, 4.2f, .1f), new Color(.92f,.94f,.96f), env);
        Cube("Dinding Kiri", new Vector3(-2.5f,2.1f,-1f),new Vector3(.1f,4.2f,6f),new Color(.94f,.94f,.91f),env);
        Cube("Dinding Kanan", new Vector3(2.5f,2.1f,-1f),new Vector3(.1f,4.2f,6f),new Color(.89f,.94f,.94f),env);
        GameObject light = new GameObject("Directional Light");
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.0f;
        light.transform.rotation = Quaternion.Euler(45f,-30f,0f);
    }

    private static void Cube(string name, Vector3 pos, Vector3 size, Color color, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = size;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static bool HasXRInteractionManager(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
                if (component != null && component.GetType().Name == "XRInteractionManager") return true;
        return false;
    }

    private static Type FindXRIType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!assembly.FullName.Contains("XR.Interaction.Toolkit")) continue;
            Type type = assembly.GetType("UnityEngine.XR.Interaction.Toolkit.Interactables." + name) ??
                assembly.GetType("UnityEngine.XR.Interaction.Toolkit." + name);
            if (type != null && typeof(Component).IsAssignableFrom(type)) return type;
        }
        return null;
    }

    private static Material GetMaterial(string file)
    {
        Material result;
        if (materials.TryGetValue(file, out result)) return result;
        string dest = MatDir + "S9_" + Path.GetFileNameWithoutExtension(file) + ".mat";
        result = AssetDatabase.LoadAssetAtPath<Material>(dest);
        if (result == null)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + file);
            if (tex == null) throw new FileNotFoundException("Tekstur Scene 9 tidak ada: " + TexDir + file);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new Exception("Shader UI tidak ditemukan.");
            result = new Material(shader);
            result.name = "S9_" + Path.GetFileNameWithoutExtension(file);
            if (urp && result.HasProperty("_Surface"))
            {
                result.SetFloat("_Surface", 1f);
                result.SetFloat("_Blend", 0f);
                result.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                result.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                result.SetFloat("_ZWrite", 0f);
                result.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                result.renderQueue = 3000;
            }
            if (result.HasProperty("_Cull")) result.SetFloat("_Cull", 0f);
            if (result.HasProperty("_MainTex")) result.SetTexture("_MainTex", tex);
            if (result.HasProperty("_BaseMap")) result.SetTexture("_BaseMap", tex);
            result.color = Color.white;
            AssetDatabase.CreateAsset(result, dest);
        }
        materials[file] = result;
        return result;
    }

    private static void FocusSceneView()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null) return;
        view.pivot = new Vector3(0f, 1.7f, -.65f);
        view.rotation = Quaternion.Euler(4f, 0f, 0f);
        view.size = 4.6f;
        view.Repaint();
    }
}
#endif
