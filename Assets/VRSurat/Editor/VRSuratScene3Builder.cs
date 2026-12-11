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
/// Tambahan Scene 3 untuk proyek Scene 1+2 yang sudah dimiliki pengguna.
/// Tidak pernah meregenerasi Scene 1 atau Scene 2. Hanya menambahkan tombol
/// 'Lanjut Pilih Level' ke panel Info Scene 2 yang sudah ada.
/// Scene 3 disimpan sebagai .unity sehingga semua objek ada di Hierarchy Edit Mode.
/// </summary>
public static class VRSuratScene3Builder
{
    private const string Root = "Assets/VRSurat";
    private const string Scene1 = Root + "/Scenes/Scene01_MainMenu.unity";
    private const string Scene2 = Root + "/Scenes/Scene02_PilihGame.unity";
    private const string Scene3 = Root + "/Scenes/Scene03_PilihLevel.unity";
    private const string TexFolder = Root + "/Textures/Scene3/";
    private const string MatFolder = Root + "/Generated/Scene3_Materials/";
    private const string BackupFolder = Root + "/Backups/";
    private const string BackupScene2 = BackupFolder + "Scene02_PilihGame_sebelum_Scene3.unity";
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    [MenuItem("VR-SURAT/06 - BUAT Scene 3 + Hubungkan Scene 2")]
    public static void Install()
    {
        if (!CheckReady()) return;
        if (File.Exists(Scene3))
        {
            EditorUtility.DisplayDialog("Scene 3 sudah tersedia",
                "Scene03_PilihLevel.unity sudah ada. Untuk melindungi perubahan yang sudah kamu edit, file scene TIDAK akan ditimpa. " +
                "Jika hanya ingin memperbaiki tombol dari Scene 2, pilih menu 08.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(MatFolder);
            Materials.Clear();
            AssetDatabase.Refresh();

            // Buka scene 2 untuk MENYALIN environmental root; scene 2 asli tidak diregenerasi.
            Scene source = EditorSceneManager.OpenScene(Scene2, OpenSceneMode.Single);
            Scene target = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(target);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.75f,.79f,.83f,1f);
            RenderSettings.fog = false;

            bool copied = false;
            foreach (GameObject root in source.GetRootGameObjects())
            {
                if (!root.name.StartsWith("ENVIRONMENT", StringComparison.OrdinalIgnoreCase)) continue;
                GameObject clone = UnityEngine.Object.Instantiate(root);
                clone.name = "ENVIRONMENT - Ruang Arsip (salinan editable Scene 2)";
                SceneManager.MoveGameObjectToScene(clone, target);
                copied = true;
                break;
            }
            if (!copied) CreateMinimalRoom();
            EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(target);

            CreateScene3Content();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(target);
            if (!EditorSceneManager.SaveScene(target, Scene3))
                throw new IOException("Gagal menyimpan " + Scene3);

            // Modifikasi HANYA tambahan dua tombol di scene 2 yang sudah ada.
            // Buat backup scene 2 sebelum penambahan tombol.
            BackupScene2IfNeeded();
            int linked = AddPortalsToScene2();
            RegisterScenes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Scene3, OpenSceneMode.Single);
            FocusSceneView();
            Debug.Log("[VR-SURAT Scene 3] Berhasil. Scene 1 utuh, Scene 2 hanya ditambah " +
                      linked + " tombol lanjut, Scene 3 telah disimpan sebagai scene editable.");
            EditorUtility.DisplayDialog("Scene 3 berhasil dibuat",
                "Scene 3 sudah tersedia di:\n" + Scene3 + "\n\n" +
                "Scene 1 tidak diubah. Scene 2 ditambah " + linked + " tombol LANJUT PILIH LEVEL pada panel info Sorter dan Puzzle.\n" +
                "Backup Scene 2: Assets/VRSurat/Backups/\n\n" +
                "Tes: Scene 1 > Mulai Game > Pilih Sorter/Puzzle > Lanjut Pilih Level > Scene 3.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT Scene 3] Gagal memasang Scene 3: " + ex);
            EditorUtility.DisplayDialog("Gagal memasang Scene 3",
                ex.Message + "\n\nLihat error pertama di Console Unity.", "OK");
        }
    }

    [MenuItem("VR-SURAT/07 - Buka Scene 3 (Pilih Level)")]
    public static void OpenScene3()
    {
        if (!File.Exists(Scene3))
        {
            EditorUtility.DisplayDialog("Scene 3 belum ada",
                "Klik VR-SURAT > 06 - BUAT Scene 3 + Hubungkan Scene 2 lebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Scene3, OpenSceneMode.Single);
        RegisterScenes();
        FocusSceneView();
    }

    [MenuItem("VR-SURAT/08 - PERBAIKI Tombol Scene 2 ke Scene 3")]
    public static void RepairPortalsOnly()
    {
        if (!CheckReady()) return;
        if (!File.Exists(Scene3))
        {
            EditorUtility.DisplayDialog("Scene 3 belum ada", "Buat Scene 3 melalui menu VR-SURAT > 06 dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            BackupScene2IfNeeded();
            int count = AddPortalsToScene2();
            RegisterScenes();
            EditorUtility.DisplayDialog("Scene 2 sudah terhubung",
                "Berhasil memastikan " + count + " tombol Lanjut Pilih Level ada pada panel info Scene 2. " +
                "Tidak membuat ulang ruangan atau UI lainnya.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT Scene 3] Perbaikan navigasi gagal: " + ex);
            EditorUtility.DisplayDialog("Perbaikan gagal", ex.Message, "OK");
        }
    }

    private static bool CheckReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Matikan Play Mode sebelum memasang scene.", "OK");
            return false;
        }
        if (!File.Exists(Scene1) || !File.Exists(Scene2))
        {
            EditorUtility.DisplayDialog("Scene 1 / 2 belum terpasang",
                "Paket Scene 3 ini ditambahkan ke proyek yang sudah berisi Scene 1 dan Scene 2.\n" +
                "Pastikan ada:\n" + Scene1 + "\n" + Scene2 +
                "\n\nJika Scene 2 belum ada, pasang add-on Scene 2 dan jalankan menu VR-SURAT > 04 dahulu.", "OK");
            return false;
        }
        if (!File.Exists(TexFolder + "s3_header.png"))
        {
            EditorUtility.DisplayDialog("Aset gambar belum ditemukan",
                "Pastikan kamu menyalin seluruh folder Assets dari ZIP Scene 3 ke proyek Unity lama.", "OK");
            return false;
        }
        return true;
    }

    private static void BackupScene2IfNeeded()
    {
        Directory.CreateDirectory(BackupFolder);
        AssetDatabase.Refresh();
        if (!File.Exists(BackupScene2))
        {
            if (!AssetDatabase.CopyAsset(Scene2, BackupScene2))
                Debug.LogWarning("[VR-SURAT] Tidak bisa membuat salinan cadangan otomatis Scene 2. " +
                                 "Sebaiknya backup folder proyek secara manual.");
        }
    }

    private static int AddPortalsToScene2()
    {
        // Scene 2 diubah minimal: membuat satu tombol baru dalam panel informasi Sorter,
        // dan satu tombol baru dalam panel informasi Puzzle. Tidak mengubah script Scene 2.
        Scene s2 = EditorSceneManager.OpenScene(Scene2, OpenSceneMode.Single);
        Transform sorter = FindByPrefix(s2, "INFO - Mode Sorter");
        Transform puzzle = FindByPrefix(s2, "INFO - Mode Puzzle");
        if (sorter == null || puzzle == null)
            throw new InvalidOperationException("Panel 'INFO - Mode Sorter' / 'INFO - Mode Puzzle' tidak ditemukan. " +
                "Scene 2 mungkin belum dibuat dengan menu VR-SURAT > 04 atau nama objeknya telah diganti.");
        Camera camera = FindCamera(s2);
        if (camera == null)
            throw new InvalidOperationException("Kamera Scene 2 tidak ditemukan. Periksa objek PLAYER di Hierarchy Scene 2.");

        int count = 0;
        if (AddPortal(sorter, camera)) count++;
        if (AddPortal(puzzle, camera)) count++;
        EditorSceneManager.MarkSceneDirty(s2);
        EditorSceneManager.SaveScene(s2);
        Debug.Log("[VR-SURAT Scene 3] Scene 2 ditambah " + count + " tombol (jika sudah ada, tombol lama dipakai). ");
        return count;
    }

    private static bool AddPortal(Transform parent, Camera camera)
    {
        const string portalName = "LANJUT - Pilih Level (klik untuk Scene 3)";
        Transform old = parent.Find(portalName);
        if (old != null)
        {
            VRSuratScene3Portal existing = old.GetComponent<VRSuratScene3Portal>();
            if (existing == null) existing = old.gameObject.AddComponent<VRSuratScene3Portal>();
            existing.playerCamera = camera;
            return false;
        }
        // Posisi Y=.72 berada di bawah panel informasi, di atas tombol Back/Home Scene 2.
        GameObject button = MakeQuad(portalName,"s3_portal.png",
            new Vector3(0f, .72f, -.40f), new Vector2(2.06f,.43f), parent);
        BoxCollider collider = button.AddComponent<BoxCollider>();
        collider.size = new Vector3(1f,1f,.09f);
        VRSuratScene3Portal portal = button.AddComponent<VRSuratScene3Portal>();
        portal.playerCamera = camera;
        return true;
    }

    private static void CreateScene3Content()
    {
        Transform rig = Group("PLAYER - Desktop Preview (XR dapat ditambah nanti)",null);
        rig.position = new Vector3(0f,0f,-2.95f);
        GameObject camGo = new GameObject("Main Camera - Scene 3");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(rig,false);
        camGo.transform.localPosition = new Vector3(0f,1.64f,0f);
        camGo.transform.localRotation = Quaternion.identity;
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 74f;
        cam.nearClipPlane = .04f;
        cam.farClipPlane = 90f;
        cam.backgroundColor = new Color(.71f,.82f,.86f);
        camGo.AddComponent<AudioListener>();
        VRSuratDesktopMovement movement = rig.gameObject.AddComponent<VRSuratDesktopMovement>();
        movement.playerCamera = cam;
        movement.limitToRoom = true;

        Transform ui = Group("UI - Scene 3 (semua objek editable)", null);
        VRSuratScene3Controller controller = ui.gameObject.AddComponent<VRSuratScene3Controller>();
        controller.playerCamera = cam;
        controller.clickDistance = 18f;
        Transform options = Group("PILIH LEVEL - 3 kartu utama", ui);
        Transform summary = Group("RINGKASAN - Level terpilih", ui);
        Transform notYet = Group("INFO - Scene Gameplay belum dibuat", ui);
        Transform badges = Group("INDIKATOR - Mode dari Scene 2", ui);
        controller.panelPilihLevel = options.gameObject;
        controller.panelRingkasan = summary.gameObject;
        controller.panelBelumTersedia = notYet.gameObject;

        MakeQuad("Papan Judul PILIH LEVEL", "s3_header.png", new Vector3(0f,2.91f,-.20f),
            new Vector2(3.87f,.69f), options);
        MakeQuad("Subjudul instruksi", "s3_caption.png", new Vector3(0f,2.48f,-.21f),
            new Vector2(3.26f,.27f), options);
        MakeButton("LEVEL 1 - MUDAH - 3 kategori 5 surat", "s3_easy.png",
            new Vector3(-1.35f,1.43f,-.28f),new Vector2(1.24f,1.72f),options,
            controller,VRSuratScene3Controller.Action.PilihMudah);
        MakeButton("LEVEL 2 - SEDANG - 5 kategori 7 surat", "s3_medium.png",
            new Vector3(0f,1.43f,-.28f),new Vector2(1.24f,1.72f),options,
            controller,VRSuratScene3Controller.Action.PilihSedang);
        MakeButton("LEVEL 3 - SULIT - 8 kategori 10 surat", "s3_hard.png",
            new Vector3(1.35f,1.43f,-.28f),new Vector2(1.24f,1.72f),options,
            controller,VRSuratScene3Controller.Action.PilihSulit);
        MakeButton("Kembali - Pilih Game Scene 2", "s3_back.png",
            new Vector3(-1.04f,.28f,-.28f),new Vector2(1.65f,.39f),options,
            controller,VRSuratScene3Controller.Action.KembaliPilihGame);
        MakeQuad("Petunjuk WASD dan mouse", "s3_controls.png",
            new Vector3(1.07f,.27f,-.26f),new Vector2(1.63f,.35f),options);

        MakeQuad("Ringkasan LEVEL MUDAH", "s3_summary_easy.png",
            new Vector3(0f,1.65f,-.29f),new Vector2(3.8f,2.09f),summary);
        GameObject easy = summary.GetChild(0).gameObject;
        GameObject med = MakeQuad("Ringkasan LEVEL SEDANG", "s3_summary_medium.png",
            new Vector3(0f,1.65f,-.29f),new Vector2(3.8f,2.09f),summary);
        GameObject hard = MakeQuad("Ringkasan LEVEL SULIT", "s3_summary_hard.png",
            new Vector3(0f,1.65f,-.29f),new Vector2(3.8f,2.09f),summary);
        controller.gambarMudah = easy;
        controller.gambarSedang = med;
        controller.gambarSulit = hard;
        med.SetActive(false);
        hard.SetActive(false);
        MakeButton("Kembali - Pilih Level", "s3_choose_again.png",
            new Vector3(-1.04f,.38f,-.33f),new Vector2(1.75f,.43f),summary,
            controller,VRSuratScene3Controller.Action.KembaliPilihLevel);
        MakeButton("Mulai Level (menuju scene gameplay)", "s3_start.png",
            new Vector3(1.04f,.38f,-.33f),new Vector2(1.75f,.43f),summary,
            controller,VRSuratScene3Controller.Action.MulaiLevel);

        MakeQuad("Pesan - Scene 4 / 8 sedang dikembangkan", "s3_notready.png",
            new Vector3(0f,1.55f,-.30f),new Vector2(3.70f,2.30f),notYet);
        MakeButton("Kembali - pilih level dari pesan info", "s3_choose_again.png",
            new Vector3(0f,.24f,-.35f),new Vector2(1.84f,.42f),notYet,
            controller,VRSuratScene3Controller.Action.KembaliPilihLevel);

        GameObject modeSorter = MakeQuad("MODE SORTER - dipilih pada Scene 2", "s3_tag_sorter.png",
            new Vector3(0f,3.31f,-.21f),new Vector2(1.63f,.26f),badges);
        GameObject modePuzzle = MakeQuad("MODE PUZZLE - dipilih pada Scene 2", "s3_tag_puzzle.png",
            new Vector3(0f,3.31f,-.21f),new Vector2(1.63f,.26f),badges);
        modePuzzle.SetActive(false);
        controller.labelModeSorter = modeSorter;
        controller.labelModePuzzle = modePuzzle;

        summary.gameObject.SetActive(false);
        notYet.gameObject.SetActive(false);
    }

    private static GameObject MakeButton(string name, string filename, Vector3 pos, Vector2 scale,
        Transform parent, VRSuratScene3Controller controller, VRSuratScene3Controller.Action action)
    {
        GameObject go = MakeQuad(name,filename,pos,scale,parent);
        BoxCollider col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(1f,1f,.1f);
        VRSuratScene3Button b = go.AddComponent<VRSuratScene3Button>();
        b.controller = controller;
        b.action = action;
        return go;
    }

    private static Transform Group(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent,false);
        return go.transform;
    }

    private static GameObject MakeQuad(string name, string filename, Vector3 pos, Vector2 scale, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent,false);
        go.transform.position = pos;
        // Quad menghadap -Z, sama seperti kamera pada Z negatif. Rotasi 0, BUKAN 180.
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(scale.x,scale.y,1f);
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GetMaterial(filename);
        Collider original = go.GetComponent<Collider>();
        if (original != null) UnityEngine.Object.DestroyImmediate(original);
        return go;
    }

    private static Material GetMaterial(string filename)
    {
        if (Materials.TryGetValue(filename,out Material existing) && existing != null)
            return existing;
        Directory.CreateDirectory(MatFolder);
        string path = MatFolder + "S3_UI_" + Path.GetFileNameWithoutExtension(filename) + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexFolder + filename);
            if (texture == null)
            {
                AssetDatabase.ImportAsset(TexFolder + filename, ImportAssetOptions.ForceUpdate);
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexFolder + filename);
            }
            if (texture == null)
                throw new FileNotFoundException("Gambar Scene 3 tidak ditemukan: " + TexFolder + filename);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
                throw new InvalidOperationException("Shader transparan tidak tersedia. Periksa Render Pipeline Unity.");
            mat = new Material(shader);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",texture);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",texture);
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
            mat.color = Color.white;
            AssetDatabase.CreateAsset(mat,path);
        }
        Materials[filename] = mat;
        return mat;
    }

    private static void RegisterScenes()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            scenes.Add(entry);
        EnsureScene(scenes,Scene1,0);
        EnsureScene(scenes,Scene2,1);
        EnsureScene(scenes,Scene3,2);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
    private static void EnsureScene(List<EditorBuildSettingsScene> scenes, string path, int index)
    {
        for (int i=0; i<scenes.Count; i++)
        {
            if (scenes[i].path != path) continue;
            if (!scenes[i].enabled) scenes[i] = new EditorBuildSettingsScene(path,true);
            return;
        }
        scenes.Insert(Mathf.Min(index,scenes.Count),new EditorBuildSettingsScene(path,true));
    }

    private static Transform FindByPrefix(Scene scene, string prefix)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform tr in all)
                if (tr.name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                    return tr;
        }
        return null;
    }
    private static Camera FindCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Camera[] all = root.GetComponentsInChildren<Camera>(true);
            if (all.Length > 0) return all[0];
        }
        return null;
    }
    private static void FocusSceneView()
    {
        SceneView view = EditorWindow.GetWindow<SceneView>();
        if (view == null) return;
        view.pivot = new Vector3(0f,1.6f,-.15f);
        view.rotation = Quaternion.Euler(8f,0f,0f);
        view.size = 5f;
        view.Repaint();
    }

    private static void CreateMinimalRoom()
    {
        Transform env = Group("ENVIRONMENT - Kantor Arsip (fallback jika nama environment diubah)",null);
        RoomBox("Lantai",new Vector3(0f,-.07f,.5f),new Vector3(8f,.14f,9f),env,new Color(.69f,.53f,.38f));
        RoomBox("Dinding belakang",new Vector3(0f,2f,4.8f),new Vector3(8f,4f,.18f),env,new Color(.92f,.91f,.86f));
        RoomBox("Dinding kiri",new Vector3(-4f,2f,.4f),new Vector3(.18f,4f,9f),env,new Color(.90f,.88f,.81f));
        RoomBox("Dinding kanan",new Vector3(4f,2f,.4f),new Vector3(.18f,4f,9f),env,new Color(.90f,.88f,.81f));
        RoomBox("Rak arsip",new Vector3(-2.9f,1.35f,3.6f),new Vector3(.78f,2.7f,.64f),env,new Color(.45f,.32f,.23f));
        RoomBox("Meja kerja",new Vector3(1.2f,.78f,3.45f),new Vector3(2.2f,.16f,1.08f),env,new Color(.45f,.31f,.22f));
        GameObject go = new GameObject("Lampu Ruangan - Directional");
        go.transform.SetParent(env,false);
        go.transform.rotation = Quaternion.Euler(51f,-24f,0f);
        Light li = go.AddComponent<Light>();
        li.type = LightType.Directional;
        li.intensity = 1.1f;
    }
    private static void RoomBox(string name, Vector3 pos,Vector3 scl,Transform parent,Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent,false);
        go.transform.position = pos;
        go.transform.localScale = scl;
        Collider col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        string path = MatFolder + "S3_ROOM_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find(GraphicsSettings.currentRenderPipeline != null ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            if (shader == null) throw new InvalidOperationException("Shader untuk ruangan tidak ditemukan.");
            mat = new Material(shader); mat.color = color;
            AssetDatabase.CreateAsset(mat,path);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }
}
#endif
