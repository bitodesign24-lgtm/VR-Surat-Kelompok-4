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
/// PAKET TAMBAHAN untuk proyek Scene 1 yang sudah ada.
/// Tidak membangun ulang/menimpa Scene01_MainMenu. Membuat file .unity BARU
/// berisi objek yang bisa diedit dari tab Scene/Hierarchy, tanpa menekan Play.
/// </summary>
public static class VRSuratScene2Builder
{
    private const string Base = "Assets/VRSurat";
    private const string Scene1 = Base + "/Scenes/Scene01_MainMenu.unity";
    private const string Scene2 = Base + "/Scenes/Scene02_PilihGame.unity";
    private const string Textures = Base + "/Textures/Scene2/";
    private const string Materials = Base + "/Generated/Scene2_Materials/";
    private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("VR-SURAT/04 - BUAT Scene 2 + Hubungkan Scene 1")]
    public static void InstallScene2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Hentikan Play Mode sebelum memasang Scene 2.", "OK");
            return;
        }
        if (!File.Exists(Scene1))
        {
            EditorUtility.DisplayDialog("Scene 1 belum tersedia",
                "Tidak menemukan Assets/VRSurat/Scenes/Scene01_MainMenu.unity. " +
                "Buka proyek V3/V4 yang sudah berisi Scene 1, lalu salin patch ke proyek tersebut.", "OK");
            return;
        }
        if (!File.Exists(Textures + "s2_header.png"))
        {
            EditorUtility.DisplayDialog("Tekstur belum lengkap",
                "Salin SELURUH folder Assets dari ZIP patch ke folder utama proyek Unity, bukan hanya file C#.", "OK");
            return;
        }
        if (File.Exists(Scene2) &&
            !EditorUtility.DisplayDialog("Scene 2 sudah ada",
                "Scene02_PilihGame.unity sudah ada. Membuat ulang akan mengganti semua edit manual pada Scene 2. Lanjutkan?",
                "Ya, buat ulang", "Batal")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            Directory.CreateDirectory(Base + "/Scenes");
            Directory.CreateDirectory(Materials);
            mats.Clear();
            AssetDatabase.Refresh();

            // Membuka Scene 1 hanya untuk MENYALIN lingkungan kantor dan lampunya.
            // Tidak ada perubahan/SaveScene ke file Scene 1.
            Scene source = EditorSceneManager.OpenScene(Scene1, OpenSceneMode.Single);
            Scene target = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(target);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.70f, .76f, .80f, 1f);
            RenderSettings.fog = false;
            QualitySettings.shadowDistance = 18f;

            bool copied = false;
            foreach (GameObject go in source.GetRootGameObjects())
            {
                if (!go.name.StartsWith("ENVIRONMENT", StringComparison.OrdinalIgnoreCase)) continue;
                GameObject duplicate = UnityEngine.Object.Instantiate(go);
                duplicate.name = "ENVIRONMENT - Arsip dan Kantor (salinan EDITABLE Scene 1)";
                if (duplicate.scene != target) SceneManager.MoveGameObjectToScene(duplicate, target);
                copied = true;
                break;
            }
            if (!copied) BuildFallbackOffice();

            // Menutup Scene 1 di editor, tanpa menyentuh file Scene01_MainMenu.unity.
            EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(target);

            BuildPlayerAndMenu();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(target);
            if (!EditorSceneManager.SaveScene(target, Scene2))
                throw new IOException("Gagal menyimpan Scene02_PilihGame.unity");
            RegisterScenes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Scene2, OpenSceneMode.Single);
            SceneView view = EditorWindow.GetWindow<SceneView>();
            if (view != null)
            {
                view.pivot = new Vector3(0f, 1.75f, -.12f);
                view.rotation = Quaternion.Euler(7f, 0f, 0f);
                view.size = 5.2f;
                view.Repaint();
            }
            Debug.Log("[VR-SURAT Scene 2] BERHASIL: Scene baru tersimpan, Scene 1 tetap utuh, navigasi dua arah tersedia. Hierarchy dapat diedit di tab Scene.");
            EditorUtility.DisplayDialog("VR-SURAT Scene 2 berhasil",
                "Scene 2 dibuat di Assets/VRSurat/Scenes/Scene02_PilihGame.unity.\n\n" +
                "Scene 1 tidak dibangun ulang.\n" +
                "Scene 1 dan Scene 2 sudah didaftarkan untuk navigasi.\n\n" +
                "Buka Scene01_MainMenu, tekan Play, lalu klik Mulai Game untuk menguji perpindahan.", "OK");
        }
        catch (Exception e)
        {
            Debug.LogError("[VR-SURAT Scene 2] Gagal: " + e);
            EditorUtility.DisplayDialog("Scene 2 gagal dibuat",
                "Baca error paling atas di Console, lalu kirim screenshot.\n\n" + e.Message, "OK");
        }
    }

    [MenuItem("VR-SURAT/05 - Buka Scene 2 (Pilih Game)")]
    public static void OpenScene2()
    {
        if (!File.Exists(Scene2))
        {
            EditorUtility.DisplayDialog("Scene 2 belum dibuat",
                "Klik menu VR-SURAT > 04 - BUAT Scene 2 + Hubungkan Scene 1 terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Scene2, OpenSceneMode.Single);
        RegisterScenes();
    }

    private static void RegisterScenes()
    {
        // JANGAN pernah menghapus scene-scene lain dari Scene List/Build Profiles.
        var entries = new List<EditorBuildSettingsScene>();
        bool found1 = false, found2 = false;
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
        {
            if (entry.path == Scene1)
            {
                entries.Add(new EditorBuildSettingsScene(Scene1, true)); found1 = true;
            }
            else if (entry.path == Scene2)
            {
                entries.Add(new EditorBuildSettingsScene(Scene2, true)); found2 = true;
            }
            else entries.Add(entry);
        }
        if (!found1) entries.Insert(0, new EditorBuildSettingsScene(Scene1, true));
        if (!found2) entries.Add(new EditorBuildSettingsScene(Scene2, true));
        EditorBuildSettings.scenes = entries.ToArray();
    }

    private static void BuildPlayerAndMenu()
    {
        Transform rig = Group("PLAYER - Desktop Preview (XR dapat ditambah nanti)", null);
        rig.position = new Vector3(0f, 0f, -2.90f);
        var cam = new GameObject("Main Camera - Scene 2");
        cam.tag = "MainCamera";
        cam.transform.SetParent(rig, false);
        cam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        cam.transform.localRotation = Quaternion.identity;
        Camera camera = cam.AddComponent<Camera>();
        camera.fieldOfView = 67f;
        camera.nearClipPlane = .035f;
        camera.farClipPlane = 80f;
        camera.backgroundColor = new Color(.70f,.83f,.86f);
        cam.AddComponent<AudioListener>();
        VRSuratDesktopMovement movement = rig.gameObject.AddComponent<VRSuratDesktopMovement>();
        movement.playerCamera = camera;
        movement.limitToRoom = true;

        Transform ui = Group("UI - Scene 2 (objek 3D EDITABLE)", null);
        VRSuratScene2Controller controller = ui.gameObject.AddComponent<VRSuratScene2Controller>();
        controller.playerCamera = camera;
        controller.clickDistance = 15f;
        Transform choice = Group("PILIH GAME - Panel utama", ui);
        Transform sorter = Group("INFO - Mode Sorter (muncul setelah dipilih)", ui);
        Transform puzzle = Group("INFO - Mode Puzzle (muncul setelah dipilih)", ui);
        controller.panelPilihMode = choice.gameObject;
        controller.panelInfoSorter = sorter.gameObject;
        controller.panelInfoPuzzle = puzzle.gameObject;

        Quad("Papan judul PILIH GAME", "s2_header.png", new Vector3(0, 2.77f, -.12f),
            new Vector2(3.5f, .72f), choice);
        Button("CARD SORTER - klik untuk pilih", "s2_card_sorter.png", new Vector3(-1.01f, 1.54f, -.19f),
            new Vector2(1.77f, 2.13f), choice, controller, VRSuratScene2Controller.Action.PilihSorter);
        Button("CARD PUZZLE - klik untuk pilih", "s2_card_puzzle.png", new Vector3(1.01f, 1.54f, -.19f),
            new Vector2(1.77f, 2.13f), choice, controller, VRSuratScene2Controller.Action.PilihPuzzle);
        Button("Kembali ke Scene 1 - Menu Utama", "s2_back.png", new Vector3(0, .29f, -.21f),
            new Vector2(1.77f, .36f), choice, controller, VRSuratScene2Controller.Action.KembaliMenuUtama);
        Quad("Petunjuk tombol dan WASD", "s2_hints.png", new Vector3(0, .077f, -.15f),
            new Vector2(2.85f,.27f), choice);

        BuildInfo(sorter,"s2_info_sorter.png", controller);
        BuildInfo(puzzle,"s2_info_puzzle.png", controller);
        sorter.gameObject.SetActive(false);
        puzzle.gameObject.SetActive(false);
    }

    private static void BuildInfo(Transform parent, string texture, VRSuratScene2Controller controller)
    {
        Quad("Panel Keterangan Mode Terpilih", texture, new Vector3(0f, 1.68f, -.27f),
            new Vector2(3.38f, 2.29f), parent);
        Button("Kembali ke pilihan mode", "s2_again.png", new Vector3(-.95f, .26f, -.33f),
            new Vector2(1.72f, .34f), parent, controller, VRSuratScene2Controller.Action.KembaliPilihMode);
        Button("Kembali ke Scene 1", "s2_home.png", new Vector3(.95f, .26f, -.33f),
            new Vector2(1.65f, .34f), parent, controller, VRSuratScene2Controller.Action.KembaliMenuUtama);
    }

    private static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Quad(string name, string image, Vector3 p, Vector2 size, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = p;
        // Quad menghadap kamera di Z negatif; jangan diputar 180 derajat.
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.GetComponent<MeshRenderer>().sharedMaterial = TextureMat(image);
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        return go;
    }

    private static VRSuratScene2Button Button(string name, string image, Vector3 p, Vector2 size,
        Transform parent, VRSuratScene2Controller controller, VRSuratScene2Controller.Action action)
    {
        GameObject go = Quad(name,image,p,size,parent);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(1f,1f,.07f);
        var button = go.AddComponent<VRSuratScene2Button>();
        button.controller = controller;
        button.action = action;
        return button;
    }

    private static Material TextureMat(string filename)
    {
        if (mats.TryGetValue(filename, out Material cached) && cached != null) return cached;
        string path = Materials + "S2_UI_" + Path.GetFileNameWithoutExtension(filename) + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            string texpath = Textures + filename;
            Texture2D image = AssetDatabase.LoadAssetAtPath<Texture2D>(texpath);
            if (image == null)
            {
                AssetDatabase.ImportAsset(texpath, ImportAssetOptions.ForceUpdate);
                image = AssetDatabase.LoadAssetAtPath<Texture2D>(texpath);
            }
            if (image == null) throw new FileNotFoundException("Gambar UI Scene 2 hilang: " + texpath);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new Exception("Shader untuk UI tidak ada; cek Render Pipeline.");
            mat = new Material(shader);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",image);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",image);
            if (urp && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface",1f);
                mat.SetFloat("_Blend",0f);
                mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite",0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue=3000;
            }
            mat.color=Color.white;
            AssetDatabase.CreateAsset(mat,path);
        }
        mats[filename]=mat;
        return mat;
    }

    private static void BuildFallbackOffice()
    {
        // Dipakai hanya jika pengguna telah mengganti nama grup ENVIRONMENT di Scene 1.
        Transform env=Group("ENVIRONMENT - Kantor Arsip Minimalis (EDITABLE)",null);
        Box("Lantai",new Vector3(0f,-.1f,.3f),new Vector3(8f,.2f,9f),env,new Color(.68f,.54f,.38f));
        Box("Dinding belakang",new Vector3(0f,2.0f,4.7f),new Vector3(8f,4f,.2f),env,new Color(.90f,.87f,.79f));
        Box("Dinding kiri",new Vector3(-4f,2f,.2f),new Vector3(.2f,4f,9f),env,new Color(.89f,.88f,.82f));
        Box("Dinding kanan",new Vector3(4f,2f,.2f),new Vector3(.2f,4f,9f),env,new Color(.89f,.88f,.82f));
        Box("Plafon",new Vector3(0f,4.0f,.2f),new Vector3(8f,.2f,9f),env,new Color(.96f,.96f,.91f));
        for(int j=0;j<3;j++)
        {
            Box("Lemari arsip " +(j+1),new Vector3(-3f+j*.9f,1.45f,3.9f),new Vector3(.72f,2.9f,.48f),env,new Color(.48f,.33f,.27f));
        }
        Box("Meja kantor",new Vector3(1.5f,.82f,3.4f),new Vector3(2.2f,.13f,1.1f),env,new Color(.47f,.33f,.25f));
        GameObject sun = new GameObject("Directional Light - Lampu Ruangan");
        sun.transform.SetParent(env,false);
        sun.transform.rotation = Quaternion.Euler(53f,-25f,0f);
        var li = sun.AddComponent<Light>(); li.type=LightType.Directional; li.intensity=1.0f;
    }

    private static void Box(string label,Vector3 pos,Vector3 size,Transform parent,Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=label;go.transform.SetParent(parent,false);
        go.transform.position=pos;go.transform.localScale=size;
        var col = go.GetComponent<Collider>();
        if(col!=null) UnityEngine.Object.DestroyImmediate(col);
        string key="S2_Room_"+ColorUtility.ToHtmlStringRGB(color);
        string path=Materials+key+".mat";
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null)
        {
            Shader shader=Shader.Find(GraphicsSettings.currentRenderPipeline != null ? "Universal Render Pipeline/Lit":"Standard");
            if(shader==null) shader=Shader.Find("Standard");
            if(shader==null) shader=Shader.Find("Diffuse");
            if(shader==null) throw new Exception("Shader untuk ruangan tidak ditemukan.");
            mat=new Material(shader);mat.color=color;AssetDatabase.CreateAsset(mat,path);
        }
        go.GetComponent<Renderer>().sharedMaterial=mat;
    }
}
#endif
