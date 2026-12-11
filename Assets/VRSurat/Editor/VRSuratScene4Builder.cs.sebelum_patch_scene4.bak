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
/// Generator add-on Scene 4 untuk proyek VR-SURAT Unity 6.
/// Scene 1-3 tidak dibuka untuk edit, tidak dibuat ulang, tidak ditimpa.
/// ENVIRONMENT disalin dari Scene 3 ke Scene 4 baru, lalu disimpan .unity.
/// </summary>
public static class VRSuratScene4Builder
{
    private const string Root = "Assets/VRSurat";
    private const string Scenes = Root + "/Scenes/";
    private const string Scene1 = Scenes + "Scene01_MainMenu.unity";
    private const string Scene2 = Scenes + "Scene02_PilihGame.unity";
    private const string Scene3 = Scenes + "Scene03_PilihLevel.unity";
    private const string Scene4 = Scenes + "Scene04_AnalisisSurat.unity";
    private const string Tex = Root + "/Textures/Scene4/";
    private const string Mat = Root + "/Generated/Scene4_Materials/";
    private static readonly Dictionary<string,Material> Mats = new Dictionary<string,Material>();

    [MenuItem("VR-SURAT/12 - BUAT Scene 4 (Analisis Surat) + Hubungkan Scene 3")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play Mode", "Hentikan Play Mode lebih dahulu, lalu jalankan menu 12.", "OK");
            return;
        }
        if (!File.Exists(Scene3))
        {
            EditorUtility.DisplayDialog("Scene 3 belum ditemukan",
                "Pastikan Scene03_PilihLevel.unity ada di Assets/VRSurat/Scenes.\n" + Scene3, "OK");
            return;
        }
        if (!File.Exists(Tex + "s4_header.png") || !File.Exists(Tex + "s4_letter_09.png") ||
            !File.Exists(Tex + "s4_category_07.png"))
        {
            EditorUtility.DisplayDialog("Aset Scene 4 belum lengkap",
                "Salin SELURUH folder Assets dari paket Scene 4 ke folder UTAMA proyek Unity, bukan ke Assets/VRSurat/Assets Scene 4.", "OK");
            return;
        }
        if (File.Exists(Scene4))
        {
            RegisterScene4();
            EditorUtility.DisplayDialog("Scene 4 sudah ada",
                "Scene04_AnalisisSurat.unity sudah ditemukan.\n\n" +
                "Agar edit manualmu tidak hilang, pembuat scene TIDAK menimpanya. " +
                "Gunakan VR-SURAT > 13 untuk membuka scene yang sudah ada.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            Directory.CreateDirectory(Scenes);
            Directory.CreateDirectory(Mat);
            AssetDatabase.Refresh();
            Mats.Clear();

            // Hanya baca Scene 3 sebagai sumber environment. Scene 3 asli tidak diedit.
            Scene source = EditorSceneManager.OpenScene(Scene3, OpenSceneMode.Single);
            Scene target = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(target);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.79f,.82f,.84f,1f);
            RenderSettings.fog = false;

            bool copied = false;
            foreach (GameObject rootObj in source.GetRootGameObjects())
            {
                if (!rootObj.name.StartsWith("ENVIRONMENT",StringComparison.OrdinalIgnoreCase)) continue;
                GameObject clone = UnityEngine.Object.Instantiate(rootObj);
                clone.name = "ENVIRONMENT - Kantor Arsip (salinan editable Scene 3)";
                SceneManager.MoveGameObjectToScene(clone,target);
                copied = true;
                break;
            }
            if (!copied) CreateFallbackRoom();
            EditorSceneManager.CloseScene(source,true);
            SceneManager.SetActiveScene(target);

            BuildScene4();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(target);
            if (!EditorSceneManager.SaveScene(target,Scene4))
                throw new IOException("Gagal menyimpan file " + Scene4);

            RegisterScene4();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Scene4,OpenSceneMode.Single);
            FocusView();
            Debug.Log("[VR-SURAT Scene 4] BERHASIL dibuat: " + Scene4 +
                      " | Scene 1, 2, dan 3 tidak diubah. " +
                      "Mode Sorter dari Scene 3 sekarang langsung menuju Scene 4.");
            EditorUtility.DisplayDialog("Scene 4 selesai dibuat",
                "Scene04_AnalisisSurat.unity telah disimpan.\n\n" +
                "Hierarchynya dapat diedit tanpa Play Mode.\n" +
                "Scene 1, Scene 2, Scene 3 TIDAK dibangun ulang.\n\n" +
                "Uji: Scene 1 > Mulai Game > Sorter > Lanjut Pilih Level > Mudah > Mulai Level.\n" +
                "Catatan: mode Puzzle menunggu Scene 8.", "OK");
        }
        catch (Exception e)
        {
            Debug.LogError("[VR-SURAT Scene 4] Gagal membuat Scene 4: " + e);
            EditorUtility.DisplayDialog("Gagal membuat Scene 4",
                "Periksa ERROR MERAH pertama di Console.\n\n" + e.Message, "OK");
        }
    }

    [MenuItem("VR-SURAT/13 - Buka Scene 4 (Analisis Surat)")]
    public static void Open()
    {
        if (!File.Exists(Scene4))
        {
            EditorUtility.DisplayDialog("Belum ada Scene 4", "Klik VR-SURAT > 12 terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Scene4,OpenSceneMode.Single);
        FocusView();
    }

    [MenuItem("VR-SURAT/14 - CEK Scene 4 dan Build Profiles")]
    public static void Check()
    {
        bool s3=File.Exists(Scene3), s4=File.Exists(Scene4);
        bool registered=false;
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            if (entry.path == Scene4 && entry.enabled) {registered=true; break;}
        string message="Scene 3: " + (s3?"ADA":"BELUM ADA") + "\n" +
                       "Scene 4: " + (s4?"ADA":"BELUM DIBUAT") + "\n" +
                       "Scene 4 terdaftar di Scene List: " + (registered?"YA":"BELUM") + "\n\n" +
                       "Lokasi: " + Scene4;
        Debug.Log("[VR-SURAT] CEK Scene 4: " + message);
        EditorUtility.DisplayDialog("Cek Scene 4",message,"OK");
    }

    private static void BuildScene4()
    {
        Transform rig = Group("PLAYER - Desktop Preview (VR belum diaktifkan)",null);
        rig.position = new Vector3(0f,0f,-3.35f);
        GameObject cameraGo = new GameObject("Main Camera - Scene 4");
        cameraGo.tag = "MainCamera";
        cameraGo.transform.SetParent(rig,false);
        cameraGo.transform.localPosition = new Vector3(0f,1.64f,0f);
        cameraGo.transform.localRotation = Quaternion.identity;
        Camera cam = cameraGo.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = .03f;
        cam.farClipPlane = 100f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cameraGo.AddComponent<AudioListener>();

        // Komponen ini sudah ada di proyek Scene 1-3; tidak ada script ganda.
        VRSuratDesktopMovement desktop = rig.gameObject.AddComponent<VRSuratDesktopMovement>();
        desktop.playerCamera = cam;
        desktop.limitToRoom = true;

        Transform ui = Group("UI - Scene 4 (semua objek editable)",null);
        VRSuratScene4Controller manager = ui.gameObject.AddComponent<VRSuratScene4Controller>();
        manager.playerCamera = cam;
        manager.maxClickDistance = 25f;
        manager.letterCategoryIds = new [] {0,1,2,0,2,3,4,5,6,7};

        Transform gameplay = Group("GAMEPLAY - Surat, kotak, dan tombol",ui);
        Transform categories = Group("KOTAK KATEGORI - aktif sesuai level",gameplay);
        Transform letters = Group("DOKUMEN SURAT - 10 surat editable",gameplay);
        Transform header = Group("PAPAN INFORMASI - Judul & instruksi",gameplay);
        Transform buttons = Group("NAVIGASI - Kembali / Ulangi",gameplay);
        Transform feedback = Group("FEEDBACK - Benar dan Salah",ui);
        Transform result = Group("HASIL SESI - tampil setelah semua benar",ui);
        manager.gameplayPanel = gameplay.gameObject;
        manager.categoryParent = categories;
        manager.resultsPanel = result.gameObject;

        Quad("Papan Judul Scene 4", "s4_header.png",new Vector3(0f,3.21f,-.25f),
             new Vector2(4.45f,.61f),header);
        Quad("Instruksi klik atau drag", "s4_instructions.png",new Vector3(0f,2.79f,-.27f),
             new Vector2(4.48f,.29f),header);

        manager.categoryBoxes = new GameObject[8];
        for (int i=0; i<8; i++)
        {
            GameObject g = Button("Kategori " + (i+1) + " - " + CategoryName(i),
                "s4_category_" + i.ToString("00") + ".png",
                new Vector3(0f,2.38f,-.38f),new Vector2(1.2f,.37f),categories,
                manager,VRSuratScene4Interactable.TargetType.Category,i);
            manager.categoryBoxes[i]=g;
        }

        manager.letterCards = new GameObject[10];
        for (int i=0; i<10; i++)
        {
            GameObject g = Button("SURAT " + (i+1).ToString("00") + " - " + LetterName(i),
                "s4_letter_" + i.ToString("00") + ".png",
                new Vector3(0f,1.00f,-.33f),new Vector2(2.58f,1.72f),letters,
                manager,VRSuratScene4Interactable.TargetType.Document,i);
            manager.letterCards[i]=g;
            if (i>0) g.SetActive(false); // Surat pertama terlihat saat Scene Mode
        }

        Button("KEMBALI - Scene 3 Pilih Level", "s4_back.png",
            new Vector3(-1.15f,.20f,-.45f),new Vector2(1.73f,.41f),buttons,
            manager,VRSuratScene4Interactable.TargetType.BackToLevel);
        Button("ULANGI - Reset semua surat", "s4_restart.png",
            new Vector3(1.15f,.20f,-.45f),new Vector2(1.73f,.41f),buttons,
            manager,VRSuratScene4Interactable.TargetType.Retry);

        GameObject good=Quad("Feedback BENAR - centang hijau", "s4_feedback_ok.png",
            new Vector3(0f,1.83f,-.66f),new Vector2(2.65f,.31f),feedback);
        GameObject bad=Quad("Feedback SALAH - silang merah", "s4_feedback_no.png",
            new Vector3(0f,1.83f,-.67f),new Vector2(2.65f,.31f),feedback);
        manager.feedbackCorrect=good;
        manager.feedbackWrong=bad;
        good.SetActive(false); bad.SetActive(false);

        Quad("Papan HASIL SESI", "s4_finished.png",
            new Vector3(0f,1.68f,-.72f),new Vector2(4.12f,2.28f),result);
        Button("Hasil - ULANGI level", "s4_restart.png",
            new Vector3(-1.26f,.33f,-.77f),new Vector2(1.77f,.43f),result,
            manager,VRSuratScene4Interactable.TargetType.Retry);
        Button("Hasil - MENU UTAMA", "s4_home.png",
            new Vector3(1.26f,.33f,-.77f),new Vector2(1.77f,.43f),result,
            manager,VRSuratScene4Interactable.TargetType.BackToHome);
        result.gameObject.SetActive(false);
    }

    private static string CategoryName(int i)
    {
        string[] c = {"Surat Dinas", "Surat Pribadi", "Surat Niaga", "Surat Sosial",
                      "Surat Lamaran", "Surat Undangan", "Surat Kuasa", "Surat Perjanjian"};
        return c[i];
    }
    private static string LetterName(int i)
    {
        string[] l = {"Pemberitahuan Rapat", "Kabar Sahabat", "Penawaran Produk", "Surat Tugas",
                      "Permintaan Harga", "Donasi Buku", "Lamaran Kerja", "Undangan Seminar",
                      "Surat Kuasa", "Perjanjian Kerja Sama"};
        return l[i];
    }

    private static Transform Group(string name,Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent,false);
        return go.transform;
    }

    private static GameObject Quad(string name,string textureName,Vector3 position,Vector2 size,Transform parent)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=position;
        go.transform.localRotation=Quaternion.identity;
        go.transform.localScale=new Vector3(size.x,size.y,1f);
        go.GetComponent<Renderer>().sharedMaterial=MaterialFor(textureName);
        Collider original=go.GetComponent<Collider>();
        if (original!=null) UnityEngine.Object.DestroyImmediate(original);
        return go;
    }

    private static GameObject Button(string name,string textureName,Vector3 pos,Vector2 size,
        Transform parent,VRSuratScene4Controller manager,
        VRSuratScene4Interactable.TargetType type,int categoryId=0)
    {
        GameObject go=Quad(name,textureName,pos,size,parent);
        BoxCollider collider=go.AddComponent<BoxCollider>();
        collider.size=new Vector3(1f,1f,.05f);
        VRSuratScene4Interactable interactable=go.AddComponent<VRSuratScene4Interactable>();
        interactable.controller=manager;
        interactable.type=type;
        interactable.categoryId=categoryId;
        return go;
    }

    private static Material MaterialFor(string filename)
    {
        Material found;
        if (Mats.TryGetValue(filename,out found) && found!=null) return found;
        Directory.CreateDirectory(Mat);
        string path = Mat + "S4_UI_" + Path.GetFileNameWithoutExtension(filename) + ".mat";
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat==null)
        {
            Texture2D texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+filename);
            if (texture==null)
            {
                AssetDatabase.ImportAsset(Tex+filename,ImportAssetOptions.ForceUpdate);
                texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+filename);
            }
            if (texture==null) throw new FileNotFoundException("Aset tekstur belum ada: " + Tex+filename);
            bool urp=GraphicsSettings.currentRenderPipeline!=null;
            Shader shader=Shader.Find(urp?"Universal Render Pipeline/Unlit":"Unlit/Transparent");
            if (shader==null) shader=Shader.Find("Unlit/Transparent");
            if (shader==null) shader=Shader.Find("Sprites/Default");
            if (shader==null) throw new InvalidOperationException("Shader unlit transparan tidak ditemukan.");
            mat=new Material(shader);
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
                mat.renderQueue=3000;
            }
            mat.color=Color.white;
            AssetDatabase.CreateAsset(mat,path);
        }
        Mats[filename]=mat;
        return mat;
    }

    private static void RegisterScene4()
    {
        List<EditorBuildSettingsScene> list=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        Ensure(list,Scene1);
        Ensure(list,Scene2);
        Ensure(list,Scene3);
        Ensure(list,Scene4);
        EditorBuildSettings.scenes=list.ToArray();
    }
    private static void Ensure(List<EditorBuildSettingsScene> list,string path)
    {
        if (!File.Exists(path)) return;
        for (int i=0;i<list.Count;i++)
        {
            if (list[i].path!=path) continue;
            if (!list[i].enabled) list[i]=new EditorBuildSettingsScene(path,true);
            return;
        }
        list.Add(new EditorBuildSettingsScene(path,true));
    }

    private static void FocusView()
    {
        SceneView view=EditorWindow.GetWindow<SceneView>();
        if (view==null) return;
        view.pivot=new Vector3(0f,1.58f,-.12f);
        view.rotation=Quaternion.Euler(5f,0f,0f);
        view.size=4.9f;
        view.Repaint();
    }

    private static void CreateFallbackRoom()
    {
        Transform env=Group("ENVIRONMENT - Kantor Arsip (ruang cadangan)",null);
        Cube("Lantai",new Vector3(0f,-.09f,.5f),new Vector3(8f,.18f,9f),env,new Color(.80f,.71f,.56f));
        Cube("Dinding belakang",new Vector3(0f,2f,4.9f),new Vector3(8f,4f,.16f),env,new Color(.93f,.92f,.89f));
        Cube("Dinding kiri",new Vector3(-4f,2f,.4f),new Vector3(.16f,4f,9f),env,new Color(.90f,.91f,.91f));
        Cube("Dinding kanan",new Vector3(4f,2f,.4f),new Vector3(.16f,4f,9f),env,new Color(.90f,.91f,.91f));
        Cube("Rak arsip",new Vector3(-2.7f,1.4f,3.4f),new Vector3(.6f,2.8f,.65f),env,new Color(.50f,.37f,.31f));
        Cube("Meja arsip",new Vector3(1.7f,.72f,3.5f),new Vector3(2.2f,.16f,1.0f),env,new Color(.49f,.38f,.32f));
        GameObject sun=new GameObject("Directional Light - Ruangan");
        sun.transform.SetParent(env,false);
        sun.transform.rotation=Quaternion.Euler(52f,-30f,0f);
        Light light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.0f;
    }
    private static void Cube(string name,Vector3 p,Vector3 size,Transform parent,Color color)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
        go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=size;
        Collider col=go.GetComponent<Collider>();if (col!=null) UnityEngine.Object.DestroyImmediate(col);
        string path=Mat+"S4_ROOM_"+ColorUtility.ToHtmlStringRGB(color)+".mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material==null)
        {
            Shader shader=Shader.Find(GraphicsSettings.currentRenderPipeline!=null?"Universal Render Pipeline/Lit":"Standard");
            if (shader==null) shader=Shader.Find("Standard");
            if (shader==null) throw new InvalidOperationException("Shader ruangan tidak ditemukan.");
            material=new Material(shader);material.color=color;
            AssetDatabase.CreateAsset(material,path);
        }
        go.GetComponent<Renderer>().sharedMaterial=material;
    }
}
#endif
