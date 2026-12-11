#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Membuat Scene09_Quiz_Baru.unity yang benar-benar editable: Canvas World Space
/// dengan empat tombol Unity UI, dan data 15 pertanyaan di Inspector.
/// Tidak mengganti file Scene 9 lama sampai pengguna menjalankan menu AKTIFKAN.
/// </summary>
public static class VRSuratQuizBaruBuilder
{
    private const string ExistingScene = "Assets/VRSurat/Scenes/Scene09_Quiz.unity";
    private const string Scene7 = "Assets/VRSurat/Scenes/Scene07_GameOver.unity";
    private const string Scene4 = "Assets/VRSurat/Scenes/Scene04_AnalisisSurat.unity";
    private const string Scene1 = "Assets/VRSurat/Scenes/Scene01_MainMenu.unity";
    private const string NewScene = "Assets/VRSurat/Scenes/Scene09_Quiz_Baru.unity";
    private const string Textures = "Assets/VRSuratQuizBaru/Textures/";

    private static readonly Color Navy = new Color32(22, 41, 70, 255);
    private static readonly Color White = Color.white;
    private static readonly Color Quiet = new Color32(204, 224, 248, 255);
    private static Font selectedFont;

    [MenuItem("VR-SURAT/29 - BUAT Scene 9 BARU (UI sesuai referensi)")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Edit Mode", "Hentikan Play Mode terlebih dahulu.", "OK");
            return;
        }
        if (!File.Exists(Textures + "Panel_Biru.png"))
        {
            EditorUtility.DisplayDialog("File belum ada", "Ekstrak dan pasang ZIP ke folder utama proyek Unity terlebih dahulu.", "OK");
            return;
        }
        if (File.Exists(NewScene))
        {
            EditorUtility.DisplayDialog("Scene baru sudah ada", "Scene09_Quiz_Baru.unity sudah dibuat dan tidak akan ditimpa. Buka file tersebut dari folder Scenes.\n\nJika ingin ulangi, simpan salinan dulu dan hapus Scene09_Quiz_Baru secara manual.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            Directory.CreateDirectory("Assets/VRSurat/Scenes");
            PrepareSprites();
            selectedFont = FindFont();

            string sourcePath = new[] { ExistingScene, Scene7, Scene4, Scene1 }.FirstOrDefault(File.Exists);
            Scene source = default(Scene);
            bool hasSource = !string.IsNullOrEmpty(sourcePath);
            if (hasSource) source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Single);
            Scene created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, hasSource ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(created);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.86f, .88f, .92f);
            RenderSettings.fog = false;

            bool env = false, xr = false, eventSystemCopied = false, managerCopied = false;
            if (hasSource)
            {
                foreach (GameObject old in source.GetRootGameObjects())
                {
                    string n = old.name.ToLowerInvariant();
                    bool copy = false;
                    if (!env && n.StartsWith("environment")) { copy = true; env = true; }
                    else if (!xr && n.StartsWith("xr origin")) { copy = true; xr = true; }
                    else if (!managerCopied && (n == "xr interaction manager" || n == "xrinteractionmanager")) { copy = true; managerCopied = true; }
                    else if (!eventSystemCopied && n == "eventsystem") { copy = true; eventSystemCopied = true; }
                    else if (n.StartsWith("xr device simulator")) copy = true;
                    if (!copy) continue;
                    GameObject fresh = UnityEngine.Object.Instantiate(old);
                    fresh.name = old.name;
                    SceneManager.MoveGameObjectToScene(fresh, created);
                }
                EditorSceneManager.CloseScene(source, true);
                SceneManager.SetActiveScene(created);
            }
            if (!env) CreateOffice();
            if (!xr) xr = TryAddXROriginPrefab(created);
            if (xr && !managerCopied && FindRoot(created, "XR Interaction Manager") == null)
                AddOptionalXRComponent(created, "XRInteractionManager", "XR Interaction Manager");

            Camera mainCam = SetupCamera(created);
            EnsureEventSystem(created);
            BuildUI(mainCam);

            EditorSceneManager.MarkSceneDirty(created);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(created, NewScene)) throw new IOException("Gagal menyimpan Scene09_Quiz_Baru.unity");
            RegisterScene(NewScene);
            EditorSceneManager.OpenScene(NewScene, OpenSceneMode.Single);
            Selection.activeGameObject = FindRoot(SceneManager.GetActiveScene(), "UI - SCENE 9 KUIS BARU");
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 1.72f, -.40f), Quaternion.identity, 4.3f);
                SceneView.lastActiveSceneView.Repaint();
            }
            Debug.Log("[VR-SURAT QUIZ BARU] Scene09_Quiz_Baru dibuat. Kuis lama tidak diganti. 15 soal tersimpan di Inspector.");
            EditorUtility.DisplayDialog("Scene Kuis Baru berhasil", "Scene09_Quiz_Baru.unity berhasil dibuat.\n\n- 15 pertanyaan, 4 tombol jawaban\n- Skor +5 benar / -5 salah\n- Canvas World Space untuk mouse dan XR\n- Objek UI dapat diedit dari Hierarchy\n\nUji Play terlebih dahulu. Jika cocok, gunakan menu 30 untuk menjadikannya Scene09_Quiz utama dengan backup otomatis.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT QUIZ BARU] " + ex);
            EditorUtility.DisplayDialog("Gagal membuat Scene baru", ex.Message + "\nPeriksa Console merah pertama.", "OK");
        }
    }

    [MenuItem("VR-SURAT/30 - AKTIFKAN Kuis Baru sebagai Scene 9 (backup)")]
    public static void Activate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Edit Mode", "Hentikan Play Mode sebelum mengganti Scene 9.", "OK"); return;
        }
        if (!File.Exists(NewScene))
        {
            EditorUtility.DisplayDialog("Scene baru belum ada", "Jalankan menu 29 terlebih dahulu.", "OK"); return;
        }
        if (!EditorUtility.DisplayDialog("Aktifkan UI Kuis Baru?", "Scene09_Quiz_Baru akan menjadi Scene09_Quiz utama.\n\nScene 9 lama dicadangkan otomatis. Scene 1,2,3,4,7,8 tidak diubah.\n\nLanjutkan hanya jika tampilan dan tombol scene baru sudah kamu uji.", "Aktifkan", "Batal")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            string backup = "(tidak ada Scene 9 lama)";
            if (File.Exists(ExistingScene))
            {
                Directory.CreateDirectory("Assets/VRSurat/Scenes/Backups");
                string path = "Assets/VRSurat/Scenes/Backups/Scene09_Quiz_SebelumKuisBaru_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
                if (!AssetDatabase.CopyAsset(ExistingScene, path)) throw new IOException("Gagal membuat backup scene lama.");
                backup = path;
            }
            // Tutup scene agar file .unity target tidak sedang dibuka ketika ditulis.
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            File.Copy(NewScene, ExistingScene, true);
            AssetDatabase.ImportAsset(ExistingScene, ImportAssetOptions.ForceUpdate);
            RegisterScene(ExistingScene);
            // Preview tetap ada tetapi tidak perlu ikut build; hanya Scene09_Quiz yang digunakan oleh tombol Scene 7.
            List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
            list.RemoveAll(s => s.path == NewScene);
            EditorBuildSettings.scenes = list.ToArray();
            EditorSceneManager.OpenScene(ExistingScene, OpenSceneMode.Single);
            Debug.Log("[VR-SURAT QUIZ BARU] Scene09_Quiz aktif. Backup lama: " + backup);
            EditorUtility.DisplayDialog("Scene 9 sudah aktif", "Scene09_Quiz sekarang memakai UI baru.\n\nBackup lama: " + backup + "\n\nTombol Mulai Kuis dari Scene 7 tetap menuju Scene09_Quiz.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT QUIZ BARU] Aktivasi gagal: " + ex);
            EditorUtility.DisplayDialog("Aktivasi gagal", ex.Message + "\nPeriksa Backup dan Console.", "OK");
        }
    }

    private static void PrepareSprites()
    {
        foreach (string fullPath in Directory.GetFiles(Textures, "*.png"))
        {
            AssetDatabase.ImportAsset(fullPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(fullPath) as TextureImporter;
            if (ti == null) continue;
            bool needsUpdate = ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != new Vector4(24f, 24f, 24f, 24f);
            if (!needsUpdate) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    private static Sprite Sprite(string name)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(Textures + name + ".png");
        if (s == null) throw new IOException("Sprite UI tidak ada: " + name);
        return s;
    }

    private static Font FindFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 26);
        return f;
    }

    private static GameObject FindRoot(Scene s, string prefix)
    {
        foreach (var go in s.GetRootGameObjects())
            if (go.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return go;
        return null;
    }

    private static bool TryAddXROriginPrefab(Scene s)
    {
        string[] guids = AssetDatabase.FindAssets("XR Origin t:Prefab");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("Starter Assets") || !path.Contains("XR Origin")) continue;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (inst == null) continue;
            inst.name = "XR Origin (XR Rig)";
            SceneManager.MoveGameObjectToScene(inst, s);
            return true;
        }
        Debug.LogWarning("[VR-SURAT QUIZ BARU] XR prefab tidak ditemukan. Scene masih dapat diuji dengan mouse. Import Starter Assets untuk XR.");
        return false;
    }

    private static Type Lookup(string typeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            foreach (Type candidate in SafeTypes(assembly))
                if (candidate.Name == typeName && typeof(Component).IsAssignableFrom(candidate)) return candidate;
        return null;
    }
    private static IEnumerable<Type> SafeTypes(System.Reflection.Assembly a)
    {
        try { return a.GetTypes(); }
        catch (System.Reflection.ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null); }
    }

    private static void AddOptionalXRComponent(Scene s, string name, string gameObjectName)
    {
        Type type = Lookup(name);
        if (type == null) return;
        GameObject go = new GameObject(gameObjectName);
        SceneManager.MoveGameObjectToScene(go, s);
        go.AddComponent(type);
    }

    private static Camera SetupCamera(Scene s)
    {
        GameObject xr = FindRoot(s, "XR Origin");
        Camera cam = null;
        if (xr != null)
        {
            var cs = xr.GetComponentsInChildren<Camera>(true);
            cam = cs.FirstOrDefault(c => c.CompareTag("MainCamera"));
            if (cam == null && cs.Length > 0) cam = cs[0];
        }
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera - Desktop Quiz");
            SceneManager.MoveGameObjectToScene(go, s);
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0f, 1.70f, -3.15f);
            cam.transform.rotation = Quaternion.identity;
        }
        else
        {
            xr.transform.rotation = Quaternion.identity;
            Vector3 desired = new Vector3(0f, 1.70f, -3.15f);
            xr.transform.position += desired - cam.transform.position;
        }
        cam.gameObject.SetActive(true);
        cam.tag = "MainCamera";
        cam.fieldOfView = 59f;
        cam.nearClipPlane = .03f;
        cam.farClipPlane = 250f;
        // Hanya satu listener aktif dalam scene.
        AudioListener[] listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var listener in listeners)
            if (listener.gameObject.scene == s && listener.gameObject != cam.gameObject) listener.enabled = false;
        AudioListener chosen = cam.GetComponent<AudioListener>();
        if (chosen == null) chosen = cam.gameObject.AddComponent<AudioListener>();
        chosen.enabled = true;
        return cam;
    }

    private static void EnsureEventSystem(Scene s)
    {
        EventSystem es = null;
        foreach (var go in s.GetRootGameObjects())
            if (go.GetComponent<EventSystem>() != null) { es = go.GetComponent<EventSystem>(); break; }
        if (es == null)
        {
            GameObject root = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(root, s);
            es = root.AddComponent<EventSystem>();
        }
        Type xrModuleType = Lookup("XRUIInputModule");
        BaseInputModule[] current = es.GetComponents<BaseInputModule>();
        if (xrModuleType != null)
        {
            foreach (var item in current)
                if (item.GetType() != xrModuleType) UnityEngine.Object.DestroyImmediate(item);
            if (es.GetComponent(xrModuleType) == null) es.gameObject.AddComponent(xrModuleType);
        }
        else if (es.GetComponents<BaseInputModule>().Length == 0)
        {
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule module = es.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.gameObject.AddComponent<StandaloneInputModule>();
#endif
        }
    }

    private static void BuildUI(Camera cam)
    {
        GameObject canvasObject = new GameObject("UI - SCENE 9 KUIS BARU", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;
        canvas.sortingOrder = 20;
        RectTransform root = canvasObject.GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(1100f, 760f);
        root.position = new Vector3(0, 1.72f, -.35f);
        root.rotation = Quaternion.identity;
        root.localScale = Vector3.one * .003f;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 40f;
        Type raycasterType = Lookup("TrackedDeviceGraphicRaycaster");
        if (raycasterType != null) canvasObject.AddComponent(raycasterType);
        else Debug.LogWarning("[VR-SURAT QUIZ BARU] TrackedDeviceGraphicRaycaster tidak ditemukan; input mouse tetap tersedia.");

        VRSuratQuizBaruController c = canvasObject.AddComponent<VRSuratQuizBaruController>();
        RectTransform quiz = Rect(root, "PANEL - 15 SOAL KUIS", new Vector2(1100, 760), Vector2.zero);
        RectTransform result = Rect(root, "PANEL - HASIL KUIS", new Vector2(1100, 760), Vector2.zero);
        c.panelPertanyaan = quiz.gameObject;
        c.panelHasil = result.gameObject;

        ImageBg(quiz, "01 - Bingkai Biru", "Panel_Biru", new Vector2(1070, 735), Vector2.zero);
        ImageBg(quiz, "02 - Kartu Putih", "Panel_Putih", new Vector2(1015, 570), new Vector2(0, -5));
        ImageBg(quiz, "03 - Header", "Header_Biru", new Vector2(1014, 79), new Vector2(0, 298));
        c.teksNomor = Label(quiz, "04 - Nomor Soal", "KUIS 1/15", new Vector2(440, 56), new Vector2(-255, 298), 34, White, TextAnchor.MiddleLeft, true);
        c.teksSkor = Label(quiz, "05 - Skor", "SKOR: 0", new Vector2(415, 56), new Vector2(255, 298), 34, White, TextAnchor.MiddleRight, true);
        c.teksPertanyaan = Label(quiz, "06 - Pertanyaan Kuis (EDITABLE)", "Pilih jenis surat yang paling tepat.", new Vector2(920, 140), new Vector2(0, 186), 35, Navy, TextAnchor.MiddleCenter, true);

        c.tombolJawaban = new Button[4];
        c.teksJawaban = new Text[4];
        float[] y = { 83f, 3f, -77f, -157f };
        for (int i = 0; i < 4; i++)
        {
            char alphabet = (char)('A' + i);
            Button btn = MakeButton(quiz, "JAWABAN " + alphabet + " - EDITABLE", "Tombol_Normal", new Vector2(900, 66), new Vector2(0, y[i]));
            c.tombolJawaban[i] = btn;
            c.teksJawaban[i] = Label(btn.transform, "TEKS JAWABAN " + alphabet, alphabet + ". Pilihan jawaban", new Vector2(830, 59), Vector2.zero, 29, Navy, TextAnchor.MiddleCenter, false);
            UnityEventTools.AddIntPersistentListener(btn.onClick, new UnityAction<int>(c.PilihJawaban), i);
        }
        c.teksFeedback = Label(quiz, "07 - Feedback Benar Salah", "Pilih satu jawaban yang paling tepat.", new Vector2(950, 40), new Vector2(0, -247), 23, Navy, TextAnchor.MiddleCenter, false);
        c.teksWaktu = Label(quiz, "08 - Waktu", "WAKTU 00:00", new Vector2(230, 40), new Vector2(-354, -323), 20, Quiet, TextAnchor.MiddleLeft, false);
        Label(quiz, "09 - Petunjuk", "Pilih jawaban menggunakan mouse atau controller VR", new Vector2(660, 40), new Vector2(144, -323), 21, White, TextAnchor.MiddleCenter, false);
        c.gambarNormal = Sprite("Tombol_Normal");
        c.gambarBenar = Sprite("Tombol_Benar");
        c.gambarSalah = Sprite("Tombol_Salah");

        ImageBg(result, "01 - Bingkai Hasil", "Panel_Biru", new Vector2(1070, 735), Vector2.zero);
        ImageBg(result, "02 - Kartu Hasil", "Panel_Putih", new Vector2(1015, 570), new Vector2(0,-5));
        ImageBg(result, "03 - Header Hasil", "Header_Biru", new Vector2(1014,79), new Vector2(0,298));
        Label(result, "04 - Nama Panel", "REKAP KUIS SURAT", new Vector2(800, 62), new Vector2(0, 296), 36, White, TextAnchor.MiddleCenter, true);
        c.teksHasilJudul = Label(result, "05 - Kuis Selesai", "KUIS SELESAI!", new Vector2(850, 90), new Vector2(0,177), 48, Navy, TextAnchor.MiddleCenter, true);
        c.teksSkorAkhir = Label(result, "06 - Skor Akhir", "SKOR AKHIR 0", new Vector2(900,90), new Vector2(0,70), 50, new Color32(27,96,174,255), TextAnchor.MiddleCenter, true);
        c.teksRincian = Label(result, "07 - Statistik", "Benar: 0     Salah: 0", new Vector2(880,160), new Vector2(0,-90), 29, Navy, TextAnchor.MiddleCenter, false);
        Button ulang = MakeButton(result, "08 - Tombol ULANGI KUIS", "Tombol_Navigasi", new Vector2(440,68), new Vector2(0,-232));
        Label(ulang.transform, "Teks Ulangi", "ULANGI KUIS", new Vector2(420,60), Vector2.zero, 27, White, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(ulang.onClick, new UnityAction(c.MulaiUlang));
        Button home = MakeButton(result, "09 - Tombol MENU UTAMA", "Tombol_Navigasi", new Vector2(420,55), new Vector2(-234,-322));
        Label(home.transform, "Teks Menu Utama", "MENU UTAMA", new Vector2(390,49), Vector2.zero, 22, White, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(home.onClick, new UnityAction(c.KembaliMenuUtama));
        Button over = MakeButton(result, "10 - Tombol GAME OVER", "Tombol_Navigasi", new Vector2(420,55), new Vector2(234,-322));
        Label(over.transform, "Teks Game Over", "GAME OVER", new Vector2(390,49), Vector2.zero, 22, White, TextAnchor.MiddleCenter, true);
        UnityEventTools.AddPersistentListener(over.onClick, new UnityAction(c.KembaliGameOver));
        FillQuestions(c);
        result.gameObject.SetActive(false);
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f,.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        return rect;
    }

    private static Image ImageBg(Transform parent, string name, string sprite, Vector2 size, Vector2 xy)
    {
        RectTransform rect = Rect(parent, name, size, xy);
        Image img = rect.gameObject.AddComponent<Image>();
        img.sprite = Sprite(sprite);
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    private static Text Label(Transform parent, string name, string text, Vector2 size, Vector2 xy,
        int fontSize, Color color, TextAnchor align, bool bold)
    {
        RectTransform rect = Rect(parent, name, size, xy);
        Text t = rect.gameObject.AddComponent<Text>();
        t.font = selectedFont;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.text = text;
        t.color = color;
        t.fontSize = fontSize;
        t.alignment = align;
        t.supportRichText = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 16;
        t.resizeTextMaxSize = fontSize;
        t.raycastTarget = false;
        return t;
    }

    private static Button MakeButton(Transform parent, string name, string sprite, Vector2 size, Vector2 xy)
    {
        RectTransform rect = Rect(parent, name, size, xy);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Sprite(sprite);
        image.type = Image.Type.Sliced;
        image.raycastTarget = true;
        Button b = rect.gameObject.AddComponent<Button>();
        b.targetGraphic = image;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.85f, 0.95f, 1f);
        cb.pressedColor = new Color(0.65f, 0.82f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = Color.white;
        cb.colorMultiplier = 1f;
        b.colors = cb;
        Navigation nav = b.navigation;
        nav.mode = Navigation.Mode.None;
        b.navigation = nav;
        return b;
    }

    private static void AddSoal(VRSuratQuizBaruController c, string prompt, string a, string b, string d, string e, int correct)
    {
        c.daftarSoal.Add(new VRSuratQuizBaruController.Soal { pertanyaan = prompt, jawaban = new[] { a, b, d, e }, kunciJawaban = correct });
    }

    private static void FillQuestions(VRSuratQuizBaruController c)
    {
        c.daftarSoal.Clear();
        // Automatically populated from the existing 15-question Scene 9 package.
        // The questions remain editable in the VRSuratQuizBaruController Inspector.
        // BANK_START
        AddSoal(c, "PT Sinar Teknologi Mandiri mengundang peserta rapat evaluasi sistem. Apa jenis suratnya?", "Surat Kuasa", "Surat Undangan Rapat", "Surat Penagihan", "Surat Pengantar", 1);
        AddSoal(c, "Pimpinan PT Arunika Logistik memberi wewenang staf mengambil dokumen. Ini termasuk...", "Surat Kuasa", "Surat Lamaran", "Surat Peringatan", "Surat Keterangan", 0);
        AddSoal(c, "PT Maju Perkasa menawarkan komputer dan daftar harga kepada perusahaan. Surat ini disebut...", "Surat Pesanan Barang", "Surat Undangan", "Surat Penawaran Barang", "Surat Tugas", 2);
        AddSoal(c, "Perusahaan mengajukan pesanan 500 kotak kemasan dan perlengkapan lain. Jenis suratnya...", "Surat Pengaduan", "Surat Dinas", "Surat Kuasa", "Surat Pesanan Barang", 3);
        AddSoal(c, "Direksi menetapkan seorang penanggung jawab proyek melalui dokumen resmi. Ini adalah...", "Surat Keputusan", "Surat Undangan", "Surat Tanggapan", "Surat Pribadi", 0);
        AddSoal(c, "Surat yang menyertai pengiriman berkas penawaran kepada bagian pengadaan disebut...", "Surat Edaran", "Surat Pengantar", "Surat Penagihan", "Surat Rekomendasi", 1);
        AddSoal(c, "Tim teknisi diperintahkan menjalankan pekerjaan pemeriksaan AC. Dokumen tersebut adalah...", "Surat Pengumuman", "Surat Penawaran", "Surat Perintah Kerja", "Surat Keterangan", 2);
        AddSoal(c, "Dua staf ditugaskan melakukan kunjungan studi oleh perusahaannya. Jenis surat yang tepat...", "Surat Pembatalan", "Surat Pengaduan", "Surat Penagihan", "Surat Tugas", 3);
        AddSoal(c, "Perusahaan mengabarkan jadwal pemeliharaan jaringan listrik kepada mitra. Ini merupakan...", "Surat Pemberitahuan", "Surat Kuasa", "Surat Pesanan", "Surat Keputusan", 0);
        AddSoal(c, "PT Data Solusi memohon rekap kebutuhan pelatihan dari mitranya. Surat ini adalah...", "Surat Rekomendasi", "Surat Permintaan Data", "Surat Konfirmasi", "Surat Apresiasi", 1);
        AddSoal(c, "Perusahaan menyampaikan keluhan tentang kursi rusak dan meja tergores. Ini termasuk...", "Surat Penawaran", "Surat Tugas", "Surat Pengaduan", "Surat Undangan", 2);
        AddSoal(c, "Perusahaan memberi penjelasan dan rencana perbaikan atas keluhan layanan. Ini adalah...", "Surat Pengumuman", "Surat Edaran", "Surat Pemberian Izin", "Surat Tanggapan Pengaduan", 3);
        AddSoal(c, "Pengirim mengingatkan pembayaran invoice yang sudah jatuh tempo. Surat tersebut termasuk...", "Surat Penagihan", "Surat Tugas", "Surat Kuasa", "Surat Undangan", 0);
        AddSoal(c, "Perubahan prosedur kunjungan diberitahukan kepada seluruh mitra kerja. Jenis suratnya...", "Surat Pribadi", "Surat Edaran", "Surat Pengantar", "Surat Penawaran", 1);
        AddSoal(c, "Perusahaan menilai dan menyarankan seorang calon tenaga administrasi. Ini disebut...", "Surat Konfirmasi", "Surat Pengumuman", "Surat Rekomendasi", "Surat Pesanan", 2);
        // BANK_END
    }

    private static void RegisterScene(string path)
    {
        List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
        int i = list.FindIndex(s => s.path == path);
        if (i < 0) list.Add(new EditorBuildSettingsScene(path, true));
        else list[i] = new EditorBuildSettingsScene(path, true);
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static void CreateOffice()
    {
        GameObject env = new GameObject("ENVIRONMENT - Ruang Arsip Minimalis");
        Cube(env.transform, "Lantai - Kayu", new Vector3(0, -.06f, 0), new Vector3(8, .12f, 8), new Color32(200,165,119,255));
        Cube(env.transform, "Dinding Belakang", new Vector3(0,2,3.4f), new Vector3(8,4,.1f), new Color32(222,230,235,255));
        Cube(env.transform, "Dinding Kiri", new Vector3(-4,2,0), new Vector3(.1f,4,8), new Color32(231,236,240,255));
        Cube(env.transform, "Dinding Kanan", new Vector3(4,2,0), new Vector3(.1f,4,8), new Color32(231,236,240,255));
        Cube(env.transform, "Rak Buku", new Vector3(-2.75f,1.12f,2.6f), new Vector3(1.15f,2.25f,.5f), new Color32(125,90,66,255));
        for (int i=0;i<4;i++)
            Cube(env.transform, "Album Arsip " + (i+1), new Vector3(-3.13f+i*.24f,1.65f,2.28f), new Vector3(.18f,.7f,.1f), new Color32(40,90,160,255));
        Cube(env.transform, "Jendela", new Vector3(2.85f,2.0f,3.31f), new Vector3(1.45f,1.50f,.06f), new Color32(151,195,203,255));
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.0f; sun.transform.rotation = Quaternion.Euler(40,-25,0);
    }

    private static void Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (sh != null)
        {
            Material material = new Material(sh);
            material.color = color;
            r.sharedMaterial = material;
        }
    }
}
#endif
