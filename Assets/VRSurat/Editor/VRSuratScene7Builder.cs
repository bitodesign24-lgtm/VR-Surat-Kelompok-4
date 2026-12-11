#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Scene 7 Game Over untuk proyek VR-SURAT Unity 6.
/// Menu 20 hanya MEMBUAT Scene07, bukan membangun ulang Scene01-04/08.
/// Menu 21 opsional: menambah Watcher pada scene gameplay dengan backup scene.
/// Semua panel/tombol adalah GameObject 3D nyata di Hierarchy.
/// </summary>
public static class VRSuratScene7Builder
{
    private const string Root = "Assets/VRSurat";
    private const string Scene7 = Root + "/Scenes/Scene07_GameOver.unity";
    private const string Scene4 = Root + "/Scenes/Scene04_AnalisisSurat.unity";
    private const string Scene8 = Root + "/Scenes/Scene08_Puzzle.unity";
    private const string Scene1 = Root + "/Scenes/Scene01_MainMenu.unity";
    private const string TexDir = Root + "/Textures/Scene7/";
    private const string MatDir = Root + "/Generated/Scene07_Materials/";
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    [MenuItem("VR-SURAT/20 - BUAT Scene 7 Game Over")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play", "Matikan Play Mode terlebih dahulu.", "OK"); return;
        }
        if (!File.Exists(TexDir + "s7_panel.png") || !File.Exists(TexDir + "s7_quiz.png"))
        {
            EditorUtility.DisplayDialog("File belum masuk", "Aset Scene 7 belum ditemukan. Jalankan PASANG_SCENE7_GAMEOVER.bat, pilih folder UTAMA proyek (berisi Assets, Packages, ProjectSettings).", "OK"); return;
        }
        if (File.Exists(Scene7))
        {
            RegisterScene();
            EditorUtility.DisplayDialog("Scene 7 sudah ada", "Scene07_GameOver.unity sudah ada dan tidak ditimpa. Gunakan menu nomor 22 untuk membukanya.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            materials.Clear();

            string sourcePath = File.Exists(Scene4) ? Scene4 : Scene1;
            Scene source = default(Scene);
            bool hasSource = File.Exists(sourcePath);
            if (hasSource) source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Single);

            Scene destination = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                hasSource ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(destination);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.75f,.79f,.84f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            bool hasRoom = false;
            bool hasXR = false;
            if (hasSource)
            {
                foreach (GameObject root in source.GetRootGameObjects())
                {
                    string name = root.name.ToLowerInvariant();
                    bool copy = false;
                    if (name.StartsWith("environment") && !hasRoom) { hasRoom = true; copy = true; }
                    else if (name.StartsWith("xr origin") && !hasXR) { hasXR = true; copy = true; }
                    else if (name == "xr interaction manager" || name == "xrinteractionmanager" ||
                             name.StartsWith("xr device simulator") || name == "eventsystem") copy = true;
                    if (!copy) continue;
                    GameObject instance = UnityEngine.Object.Instantiate(root);
                    instance.name = root.name;
                    SceneManager.MoveGameObjectToScene(instance, destination);
                }
                EditorSceneManager.CloseScene(source, true);
                SceneManager.SetActiveScene(destination);
            }
            if (!hasRoom) AddBasicRoom();
            if (hasXR && !ContainsInteractionManager(destination))
            {
                Type t = FindXRType("XRInteractionManager");
                if (t != null) new GameObject("XR Interaction Manager").AddComponent(t);
            }

            Camera cam = FindXRMainCamera(destination);
            if (cam != null)
            {
                Transform rigRoot = cam.transform;
                while (rigRoot.parent != null) rigRoot = rigRoot.parent;
                rigRoot.rotation = Quaternion.identity;
                rigRoot.position += new Vector3(0f,1.70f,-3.4f) - cam.transform.position;
                cam.tag = "MainCamera";
                cam.gameObject.SetActive(true);
                // Pastikan tidak ada lebih dari satu Audio Listener.
                foreach(AudioListener al in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (al.gameObject.scene == destination && al.gameObject != cam.gameObject) al.enabled = false;
            }
            else cam = CreateCamera();

            BuildMenu(cam);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(destination);
            if (!EditorSceneManager.SaveScene(destination, Scene7)) throw new IOException("Gagal menyimpan scene ke " + Scene7);
            RegisterScene();
            EditorSceneManager.OpenScene(Scene7, OpenSceneMode.Single);
            FocusScene();
            Debug.Log("[VR-SURAT S7] Scene07_GameOver berhasil dibuat. Scene lain tidak diubah. XR: " + (hasXR ? "menggunakan XR Origin Scene 4" : "kamera desktop"));
            EditorUtility.DisplayDialog("Scene 7 Game Over BERHASIL",
                "Scene07_GameOver telah dibuat dan masuk Scene List. Semua objek dapat diedit di Hierarchy tanpa Play.\n\n" +
                "Tombol: Mulai Kuis, Menu Utama, Ulangi Level.\n" +
                "Mulai Kuis menunggu Scene09_Quiz, sehingga tidak akan berpindah ke scene yang belum ada.\n\n" +
                "Untuk Game Over otomatis saat kesalahan habis, jalankan menu nomor 21 (opsional).", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT S7] GAGAL: " + ex);
            EditorUtility.DisplayDialog("Gagal membuat Scene 7", ex.Message + "\n\nPeriksa error merah pertama di Console.", "OK");
        }
    }

    [MenuItem("VR-SURAT/21 - HUBUNGKAN Game Over ke Scene 4 dan Puzzle")]
    public static void ConnectGameOver()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Hentikan Play", "Matikan Play Mode dahulu", "OK"); return; }
        if (!File.Exists(Scene7)) { EditorUtility.DisplayDialog("Scene 7 belum ada", "Jalankan menu 20 dahulu", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string originallyOpened = SceneManager.GetActiveScene().path;
        string result = "";
        try
        {
            result += InstallWatcher(Scene4, "VRSuratScene4Controller", VRSuratGameOverWatcher.GameMode.Sorter, 3);
            result += InstallWatcher(Scene8, "VRSuratPuzzleController", VRSuratGameOverWatcher.GameMode.Puzzle, 6);
            RegisterScene();
            Debug.Log("[VR-SURAT S7] Penghubung Game Over:\n" + result);
            EditorUtility.DisplayDialog("Game Over terhubung", result + "\nBatas awal: Sorter 3 jawaban salah, Puzzle 6 potongan salah. Angka dapat diubah di Inspector komponen VR Surat Game Over Watcher.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT S7] Gagal menyambung gameplay: " + ex);
            EditorUtility.DisplayDialog("Gagal menyambungkan", ex.Message, "OK");
        }
        finally
        {
            if (!string.IsNullOrEmpty(originallyOpened) && File.Exists(originallyOpened))
                EditorSceneManager.OpenScene(originallyOpened, OpenSceneMode.Single);
            else EditorSceneManager.OpenScene(Scene7, OpenSceneMode.Single);
        }
    }

    private static string InstallWatcher(string path, string controllerClass, VRSuratGameOverWatcher.GameMode game, int limit)
    {
        if (!File.Exists(path)) return Path.GetFileName(path) + ": belum tersedia, dilewati.\n";
        Scene opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        MonoBehaviour controller = null;
        foreach (GameObject root in opened.GetRootGameObjects())
            foreach (MonoBehaviour b in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (b != null && b.GetType().Name == controllerClass) { controller = b; break; }
        if (controller == null) return Path.GetFileName(path) + ": script " + controllerClass + " tidak ditemukan, dilewati.\n";
        VRSuratGameOverWatcher watcher = controller.GetComponent<VRSuratGameOverWatcher>();
        if (watcher != null)
        {
            watcher.gameplayController = controller;
            EditorUtility.SetDirty(watcher);
            EditorSceneManager.MarkSceneDirty(opened);
            EditorSceneManager.SaveScene(opened);
            return Path.GetFileName(path) + ": sudah terhubung, tidak dibuat ganda.\n";
        }
        string backups = Root + "/Scenes/Backups";
        Directory.CreateDirectory(backups);
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        AssetDatabase.Refresh();
        string backup = backups + "/" + Path.GetFileNameWithoutExtension(path) + "_SebelumGameOver_" + stamp + ".unity";
        if (!AssetDatabase.CopyAsset(path, backup)) throw new IOException("Tidak bisa membuat backup " + path);
        watcher = controller.gameObject.AddComponent<VRSuratGameOverWatcher>();
        watcher.mode = game;
        watcher.gameplayController = controller;
        watcher.maxMistakes = limit;
        EditorSceneManager.MarkSceneDirty(opened);
        if (!EditorSceneManager.SaveScene(opened)) throw new IOException("Tidak bisa menyimpan " + path);
        return Path.GetFileName(path) + ": penghubung terpasang. Backup: " + backup + "\n";
    }

    [MenuItem("VR-SURAT/22 - BUKA Scene 7 Game Over")]
    public static void Open()
    {
        if (!File.Exists(Scene7)) { EditorUtility.DisplayDialog("Scene 7 belum ada", "Jalankan menu 20 dahulu", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Scene7, OpenSceneMode.Single);
        FocusScene();
    }

    [MenuItem("VR-SURAT/23 - CEK Scene 7 dan Penghubung")]
    public static void Check()
    {
        bool registered = EditorBuildSettings.scenes.Any(s => s.path == Scene7 && s.enabled);
        string msg = "Scene 1: " + (File.Exists(Scene1)?"ADA":"BELUM ADA") +
            "\nScene 4: " + (File.Exists(Scene4)?"ADA":"BELUM ADA") +
            "\nScene 7: " + (File.Exists(Scene7)?"ADA":"BELUM DIBUAT") +
            "\nScene 8: " + (File.Exists(Scene8)?"ADA":"BELUM ADA") +
            "\nScene 7 dicentang di Scene List: " + (registered?"YA":"BELUM") +
            "\nMulai Kuis: menunggu Scene09_Quiz";
        EditorUtility.DisplayDialog("Status Game Over", msg, "OK");
    }

    private static void RegisterScene()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        int index = scenes.FindIndex(s => s.path == Scene7);
        if (index >= 0) scenes[index] = new EditorBuildSettingsScene(Scene7, true);
        else scenes.Add(new EditorBuildSettingsScene(Scene7, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void BuildMenu(Camera cam)
    {
        Transform ui = NewGroup("UI - SCENE 7 GAME OVER (SEMUA EDITABLE)", null);
        VRSuratGameOverController controller = ui.gameObject.AddComponent<VRSuratGameOverController>();
        controller.playerCamera = cam;
        Transform panel = NewGroup("PANEL GAME OVER", ui);
        Transform scores = NewGroup("SKOR DAN REKAP", ui);
        Transform buttons = NewGroup("TOMBOL NAVIGASI", ui);
        SpriteQuad("Bingkai merah - GAME OVER", "s7_panel.png", new Vector3(0f,1.65f,-.80f), new Vector2(3.8f,2.76f), panel);
        controller.scoreText = MakeText("Skor Anda (dinamis)", "Skor Anda: 0", new Vector3(0f,1.96f,-.91f), .099f, 82, Color.white, scores);
        controller.detailText = MakeText("Info benar salah waktu (dinamis)", "Mode Sorter  |  Mudah  |  Benar 0  |  Salah 0", new Vector3(0f,1.68f,-.91f), .030f, 72, new Color(.87f,.88f,.94f), scores);
        controller.infoText = MakeText("Status kuis dan game over", "Pratinjau Scene 7", new Vector3(0f,1.35f,-.91f), .031f, 70, new Color(1f,.85f,.52f), scores);
        CreateButton("TOMBOL 1 - MULAI KUIS", "s7_quiz.png", new Vector3(0f,1.01f,-.98f), new Vector2(1.72f,.29f), buttons, controller, VRSuratGameOverButton.Action.Quiz);
        CreateButton("TOMBOL 2 - MENU UTAMA", "s7_home.png", new Vector3(0f,.67f,-.98f), new Vector2(1.72f,.29f), buttons, controller, VRSuratGameOverButton.Action.Home);
        CreateButton("TOMBOL 3 - ULANGI LEVEL", "s7_retry.png", new Vector3(0f,.33f,-.98f), new Vector2(1.72f,.29f), buttons, controller, VRSuratGameOverButton.Action.Retry);
    }

    private static GameObject CreateButton(string title,string file,Vector3 pos,Vector2 scale,Transform parent,VRSuratGameOverController owner,VRSuratGameOverButton.Action action)
    {
        GameObject button = SpriteQuad(title, file, pos, scale, parent);
        BoxCollider collider = button.AddComponent<BoxCollider>();
        collider.size = new Vector3(1f,1f,.07f);
        VRSuratGameOverButton behaviour = button.AddComponent<VRSuratGameOverButton>();
        behaviour.controller = owner;
        behaviour.action = action;
        // Komponen XR hanya ditambahkan jika XRI terpasang di proyek.
        Type xrType = FindXRType("XRSimpleInteractable");
        if (xrType != null)
        {
            try
            {
                button.AddComponent(xrType);
                button.AddComponent<VRSuratGameOverXRSelect>();
            }
            catch (Exception e) { Debug.LogWarning("[VR-SURAT S7] Tombol XR " + title + ": " + e.Message); }
        }
        return button;
    }

    private static GameObject SpriteQuad(string name,string file,Vector3 pos,Vector2 size,Transform parent)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.name = name;
        g.transform.SetParent(parent,false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.identity;
        g.transform.localScale = new Vector3(size.x,size.y,1f);
        Collider old = g.GetComponent<Collider>();
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        g.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(file);
        return g;
    }

    private static TextMesh MakeText(string name,string text,Vector3 pos,float size,int fontSize,Color color,Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.position = pos;
        TextMesh t = go.AddComponent<TextMesh>();
        t.text = text;
        t.fontSize = fontSize;
        t.characterSize = size;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.color = color;
        return t;
    }

    private static Transform NewGroup(string name,Transform parent)
    {
        GameObject go = new GameObject(name);
        if(parent != null) go.transform.SetParent(parent,false);
        return go.transform;
    }

    private static Camera FindXRMainCamera(Scene scene)
    {
        foreach(GameObject root in scene.GetRootGameObjects())
            if (root.name.StartsWith("XR Origin", StringComparison.OrdinalIgnoreCase))
            {
                Camera c = root.GetComponentsInChildren<Camera>(true).FirstOrDefault();
                if (c != null) return c;
            }
        return null;
    }

    private static Camera CreateCamera()
    {
        Transform player = NewGroup("PLAYER - Desktop Preview",null);
        GameObject go = new GameObject("Main Camera - Scene 7");
        go.transform.SetParent(player,false);
        go.transform.position = new Vector3(0f,1.70f,-3.4f);
        go.transform.rotation = Quaternion.identity;
        go.tag = "MainCamera";
        Camera cam = go.AddComponent<Camera>();
        cam.fieldOfView = 65f;
        cam.nearClipPlane = .03f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    private static void AddBasicRoom()
    {
        Transform env = NewGroup("ENVIRONMENT - Ruang Kantor Fallback",null);
        MakeCube("Lantai",new Vector3(0f,-.05f,0f),new Vector3(5f,.1f,8f),new Color(.73f,.57f,.40f),env);
        MakeCube("Dinding belakang",new Vector3(0f,2.15f,2f),new Vector3(5f,4.3f,.1f),new Color(.93f,.93f,.90f),env);
        MakeCube("Dinding kiri",new Vector3(-2.5f,2.15f,-1f),new Vector3(.1f,4.3f,6f),new Color(.95f,.94f,.89f),env);
        MakeCube("Dinding kanan",new Vector3(2.5f,2.15f,-1f),new Vector3(.1f,4.3f,6f),new Color(.89f,.92f,.91f),env);
        GameObject light = new GameObject("Directional Light");
        Light l = light.AddComponent<Light>(); l.type=LightType.Directional; l.intensity=1f;
        light.transform.rotation = Quaternion.Euler(45f,-30f,0f);
    }

    private static void MakeCube(string name,Vector3 pos,Vector3 scale,Color color,Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent,false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(s);
        mat.color = color;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static bool ContainsInteractionManager(Scene scene)
    {
        foreach(GameObject root in scene.GetRootGameObjects())
            foreach(Component c in root.GetComponentsInChildren<Component>(true))
                if (c != null && c.GetType().Name == "XRInteractionManager") return true;
        return false;
    }

    private static Type FindXRType(string typeName)
    {
        foreach(Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!assembly.FullName.Contains("XR.Interaction.Toolkit")) continue;
            Type type = assembly.GetType("UnityEngine.XR.Interaction.Toolkit.Interactables." + typeName) ??
                        assembly.GetType("UnityEngine.XR.Interaction.Toolkit." + typeName);
            if (type != null && typeof(Component).IsAssignableFrom(type)) return type;
        }
        return null;
    }

    private static Material GetMaterial(string file)
    {
        if (materials.TryGetValue(file,out Material existing)) return existing;
        string path = MatDir + "S7_" + Path.GetFileNameWithoutExtension(file) + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + file);
            if (texture == null) throw new FileNotFoundException("Tekstur Game Over tidak ada: " + TexDir + file);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new Exception("Shader Unlit tidak ditemukan dalam proyek.");
            mat = new Material(shader);
            if (urp && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface",1f);
                mat.SetFloat("_Blend",0f);
                mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite",0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",texture);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",texture);
            mat.color = Color.white;
            AssetDatabase.CreateAsset(mat,path);
        }
        materials[file] = mat;
        return mat;
    }

    private static void FocusScene()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.pivot = new Vector3(0f,1.65f,-.65f);
            view.rotation = Quaternion.Euler(6f,0f,0f);
            view.size = 4.6f;
            view.Repaint();
        }
    }
}
#endif
