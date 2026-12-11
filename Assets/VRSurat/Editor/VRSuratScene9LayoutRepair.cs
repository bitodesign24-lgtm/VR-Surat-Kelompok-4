#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// VR-SURAT Scene 9 rapi: mengganti tampilan saja, bukan logika 15 soal.
/// TETAP memakai VRSuratQuizController, VRSuratQuizButton, VRSuratQuizXRSelect.
/// Tidak membangun ulang lingkungan, XR Rig, atau scene lain.
/// </summary>
public static class VRSuratScene9LayoutRepair
{
    const string ScenePath = "Assets/VRSurat/Scenes/Scene09_Quiz.unity";
    const string BackupDir = "Assets/VRSurat/Scenes/Backups";
    const string TextureDir = "Assets/VRSurat/Textures/Scene9Rapi/";
    const string MaterialDir = "Assets/VRSurat/Generated/Scene9RapiMaterials/";

    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static readonly Color Ink = Html("#193653");
    static readonly Color Muted = Html("#52708B");
    static readonly Color White = Color.white;

    [MenuItem("VR-SURAT/28 - RAPIKAN UI Scene 9 Kuis (backup otomatis)")]
    public static void Repair()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play Mode", "Jalankan perapian UI hanya dari Edit Mode.", "OK");
            return;
        }
        if (!File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Scene 9 belum ada", "Tidak ditemukan " + ScenePath + ". Buat Scene 9 dahulu melalui menu 24.", "OK");
            return;
        }
        if (!File.Exists(TextureDir + "card.png"))
        {
            EditorUtility.DisplayDialog("File patch belum lengkap", "Tekstur baru belum ditemukan. Jalankan installer PASANG_UI_KUIS_RAPI.bat terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string backupPath = "";
        try
        {
            Directory.CreateDirectory(BackupDir);
            Directory.CreateDirectory(MaterialDir);
            AssetDatabase.Refresh();
            // Backup scene ASLI sebelum ada objek UI yang diedit/dihapus.
            backupPath = BackupDir + "/Scene09_Quiz_SebelumRapi_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
            File.Copy(ScenePath, backupPath, false);
            AssetDatabase.ImportAsset(backupPath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            VRSuratQuizController controller = FindController(scene);
            if (controller == null)
                throw new InvalidOperationException("VRSuratQuizController belum ditemukan pada Scene 9. Scene tidak diubah; gunakan backup jika perlu.");

            Camera camera = controller.playerCamera != null ? controller.playerCamera : FindCamera(scene);
            if (camera == null)
                throw new InvalidOperationException("Kamera untuk menu Kuis tidak ditemukan. Periksa XR Origin / Main Camera.");

            cache.Clear();
            // Hapus HANYA dua grup UI lama, tanpa menghapus quiz controller, kamera, XR, dan lingkungan.
            if (controller.questionPanel != null) UnityEngine.Object.DestroyImmediate(controller.questionPanel);
            if (controller.resultPanel != null) UnityEngine.Object.DestroyImmediate(controller.resultPanel);

            // Bersihkan grup hasil perapian sebelumnya agar menu 28 aman dijalankan ulang.
            Transform parent = controller.transform;
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name == "UI RAPI - PERMAINAN KUIS" || parent.GetChild(i).name == "UI RAPI - HASIL KUIS")
                    UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);

            // Letakkan papan di depan kamera aktif pada saat Edit Mode.
            // Mempertahankan rig lama; hanya mengatur papan dan anak-anaknya.
            parent.position = camera.transform.position + camera.transform.forward * 2.8f;
            parent.rotation = Quaternion.LookRotation(camera.transform.forward, camera.transform.up);
            parent.localScale = Vector3.one;
            controller.playerCamera = camera;
            controller.maxClickDistance = 25f;

            Transform game = Group("UI RAPI - PERMAINAN KUIS", parent);
            Transform result = Group("UI RAPI - HASIL KUIS", parent);
            controller.questionPanel = game.gameObject;
            controller.resultPanel = result.gameObject;
            BuildQuestionUI(game, controller);
            BuildResultUI(result, controller);
            result.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Scene 9 tidak bisa disimpan.");
            AssetDatabase.Refresh();
            Selection.activeGameObject = controller.gameObject;
            SceneView.RepaintAll();
            Debug.Log("[VR-SURAT S9 UI RAPI] Sukses: 15 soal & sistem skor tetap, UI diganti, cadangan: " + backupPath);
            EditorUtility.DisplayDialog("Scene 9 UI sudah dirapikan",
                "Papan kuis, 4 jawaban, rekap nilai, dan tombol sudah ditata ulang.\n\n" +
                "15 soal dan script VRSuratQuizController tetap dipakai.\n" +
                "Scene 1-4, 7, dan 8 tidak diubah.\n\n" +
                "Cadangan Scene 9:\n" + backupPath + "\n\n" +
                "Tekan Play pada Scene 9 untuk memeriksa hasil.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT S9 UI RAPI] Gagal: " + ex);
            EditorUtility.DisplayDialog("Gagal merapikan Scene 9",
                ex.Message + "\n\nCadangan bila sudah dibuat: " + backupPath + "\nPeriksa error merah pertama di Console.", "OK");
        }
    }

    static void BuildQuestionUI(Transform root, VRSuratQuizController c)
    {
        // Z negatif berarti makin dekat ke kamera. Semua posisi lokal terhadap papan.
        Panel("01 - FRAME KUIS", "card.png", root, 0f, 0f, 0f, 3.70f, 2.74f);
        Panel("02 - HEADER BIRU", "header.png", root, 0f, 1.145f, -.012f, 3.60f, .36f);
        Label("03 - JUDUL KUIS", "KUIS SURAT", root, -.98f, 1.15f, -.076f, 1.27f, .20f, White, TextAnchor.MiddleLeft);
        c.questionCounter = Label("04 - PROGRES SOAL", "KUIS 1/15", root, -.93f, .885f, -.076f, 1.15f, .155f, Ink, TextAnchor.MiddleLeft);
        c.scoreCounter = Label("05 - SKOR", "SKOR: 0", root, .92f, .885f, -.076f, 1.12f, .155f, Ink, TextAnchor.MiddleRight);

        Panel("06 - KARTU PERTANYAAN", "question.png", root, 0f, .477f, -.018f, 3.35f, .62f);
        c.questionText = Label("07 - PERTANYAAN OTOMATIS", "Pilih jenis surat yang tepat.", root,
            0f, .474f, -.081f, 3.12f, .465f, Ink, TextAnchor.MiddleCenter);
        c.options = new VRSuratQuizButton[4];

        float[] ys = { .015f, -.325f, -.665f, -1.005f };
        for (int i = 0; i < 4; i++)
        {
            char letter = (char)('A' + i);
            VRSuratQuizButton button = Button("JAWABAN " + letter, "option.png", root, 0f, ys[i],
                3.32f, .282f, c, VRSuratQuizButton.Command.Answer, i, Ink, 2.84f, .175f);
            button.SetLabel(letter + ". Pilihan jawaban " + (i+1));
            c.options[i] = button;
        }
        Panel("08 - GARIS INFO", "line.png", root, 0f, -1.218f, -.019f, 3.20f, .014f);
        c.feedbackText = Label("09 - FEEDBACK JAWABAN", "Pilih satu jawaban yang paling tepat.", root,
            0f, -1.293f, -.073f, 3.12f, .115f, Muted, TextAnchor.MiddleCenter);

        c.timerText = Label("10 - WAKTU", "WAKTU 00:00", root, -1.22f, -1.515f, -.072f,
            1.05f, .15f, White, TextAnchor.MiddleLeft);
        Button("11 - KEMBALI GAME OVER", "nav.png", root, .97f, -1.515f,
            1.75f, .235f, c, VRSuratQuizButton.Command.GameOver, 0, White, 1.56f, .15f)
            .SetLabel("KEMBALI GAME OVER");
    }

    static void BuildResultUI(Transform root, VRSuratQuizController c)
    {
        Panel("01 - FRAME HASIL", "card.png", root, 0f, 0f, 0f, 3.70f, 2.74f);
        Panel("02 - HEADER HASIL", "header.png", root, 0f, 1.14f, -.016f, 3.60f, .36f);
        Label("03 - HEADER TEKS", "REKAP KUIS", root, 0f, 1.14f, -.078f, 2.5f, .21f,
            White, TextAnchor.MiddleCenter);
        c.resultTitle = Label("04 - JUDUL HASIL", "KUIS SELESAI!", root,
            0f, .73f, -.079f, 2.6f, .31f, Ink, TextAnchor.MiddleCenter);
        Panel("05 - KARTU SKOR", "question.png", root, 0f, .26f, -.019f, 3.26f, .56f);
        c.resultSummary = Label("06 - SKOR AKHIR", "SKOR AKHIR 0", root,
            0f, .27f, -.080f, 3.0f, .38f, Ink, TextAnchor.MiddleCenter);
        c.resultDetails = Label("07 - DETAIL BENAR SALAH", "BENAR 0    SALAH 0", root,
            0f, -.31f, -.080f, 3.08f, .44f, Ink, TextAnchor.MiddleCenter);
        c.resultInfo = Label("08 - INFO HASIL", "Kamu dapat mengulang kuis.", root,
            0f, -.72f, -.081f, 3.06f, .30f, Muted, TextAnchor.MiddleCenter);
        Button("09 - ULANGI KUIS", "option.png", root, 0f, -1.05f, 3.1f, .27f,
            c, VRSuratQuizButton.Command.RetryQuiz, 0, Ink, 2.7f, .18f).SetLabel("ULANGI KUIS");
        Button("10 - MENU UTAMA", "nav.png", root, 0f, -1.50f, 1.76f, .24f,
            c, VRSuratQuizButton.Command.MenuUtama, 0, White, 1.55f, .16f).SetLabel("MENU UTAMA");
        // Tombol Scene 10 tidak ditambahkan karena Scene 10 belum ada. Sistem quiz tetap menyimpan skor.
    }

    static VRSuratQuizButton Button(string name, string file, Transform root, float x, float y,
        float width, float height, VRSuratQuizController controller, VRSuratQuizButton.Command command,
        int index, Color textColor, float labelWidth, float labelHeight)
    {
        GameObject panel = Panel(name, file, root, x, y, -.030f, width, height);
        BoxCollider collider = panel.AddComponent<BoxCollider>();
        collider.size = new Vector3(1f, 1f, .08f);
        VRSuratQuizButton button = panel.AddComponent<VRSuratQuizButton>();
        button.controller = controller;
        button.command = command;
        button.answerIndex = index;
        button.panelRenderer = panel.GetComponent<MeshRenderer>();
        button.normalMaterial = Material(file);
        button.hoverMaterial = Material(file == "option.png" ? "hover.png" : "navhover.png");
        button.correctMaterial = Material("correct.png");
        button.wrongMaterial = Material("wrong.png");
        // Label sengaja diletakkan sebagai sibling agar ukuran teks tidak ikut skala Quad.
        button.textLabel = Label(name + " - TEKS EDITABLE", name, root,
            x, y, -.095f, labelWidth, labelHeight, textColor, TextAnchor.MiddleCenter);
        Type simple = FindXRIType("XRSimpleInteractable");
        if (simple != null)
        {
            panel.AddComponent(simple);
            panel.AddComponent<VRSuratQuizXRSelect>();
        }
        return button;
    }

    static Transform Group(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Panel(string name, string texture, Transform parent,
        float x, float y, float z, float w, float h)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(w, h, 1f);
        Collider original = go.GetComponent<Collider>();
        if (original != null) UnityEngine.Object.DestroyImmediate(original);
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Material(texture);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    static TextMesh Label(string name, string text, Transform parent,
        float x, float y, float z, float w, float h, Color color, TextAnchor anchor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localRotation = Quaternion.identity;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 112;            // high glyph density
        tm.characterSize = .040f;     // scaled to panel bounds by TextSizer
        tm.anchor = anchor;
        tm.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left :
            anchor == TextAnchor.MiddleRight ? TextAlignment.Right : TextAlignment.Center;
        tm.color = color;
        tm.richText = false;
        MeshRenderer textRenderer = go.GetComponent<MeshRenderer>();
        if (textRenderer != null)
        {
            textRenderer.shadowCastingMode = ShadowCastingMode.Off;
            textRenderer.receiveShadows = false;
        }
        VRSuratQuizTextSizer sizer = go.AddComponent<VRSuratQuizTextSizer>();
        sizer.maxWidth = w;
        sizer.maxHeight = h;
        sizer.minScale = 0.005f;
        sizer.maxScale = 1.2f;
        return tm;
    }

    static Material Material(string file)
    {
        Material mat;
        if (cache.TryGetValue(file, out mat)) return mat;
        string path = MaterialDir + "S9R_" + Path.GetFileNameWithoutExtension(file) + ".mat";
        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + file);
            if (texture == null) throw new FileNotFoundException("Texture tidak ditemukan: " + TextureDir + file);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new Exception("Shader panel UI tidak ditemukan.");
            mat = new Material(shader);
            mat.name = "S9R_" + Path.GetFileNameWithoutExtension(file);
            if (urp && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(mat, path);
        }
        cache[file] = mat;
        return mat;
    }

    static VRSuratQuizController FindController(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            VRSuratQuizController c = root.GetComponentInChildren<VRSuratQuizController>(true);
            if (c != null) return c;
        }
        return null;
    }

    static Camera FindCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Camera cam = root.GetComponentsInChildren<Camera>(true).FirstOrDefault();
            if (cam != null) return cam;
        }
        return null;
    }

    static Type FindXRIType(string name)
    {
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (a.FullName == null || !a.FullName.Contains("XR.Interaction.Toolkit")) continue;
            Type t = a.GetType("UnityEngine.XR.Interaction.Toolkit.Interactables." + name) ??
                a.GetType("UnityEngine.XR.Interaction.Toolkit." + name);
            if (t != null && typeof(Component).IsAssignableFrom(t)) return t;
        }
        return null;
    }

    static Color Html(string hex)
    {
        Color c;
        return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.white;
    }
}
#endif
