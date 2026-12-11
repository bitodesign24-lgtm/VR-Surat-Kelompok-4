#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Patch tata letak Scene08 yang SUDAH ADA: tidak mengubah game logic, 30 surat,
/// prefab XR, Scene 1-4/7/9, atau membuat ulang Scene08.
/// Menu 27 membuat backup Scene08.unity sebelum mengubah posisi/tekstur UI.
/// </summary>
public static class VRSuratScene8UIRefiner
{
    private const string SceneFile = "Assets/VRSurat/Scenes/Scene08_Puzzle.unity";
    private const string TexturePath = "Assets/VRSurat/Textures/Scene8_Rapi/";
    private const string MaterialPath = "Assets/VRSurat/Generated/Scene08_UI_Rapi_Materials/";
    private const string BackupFolder = "Assets/VRSurat/Backups/Scene08_UI";

    [MenuItem("VR-SURAT/27 - RAPIKAN UI Scene 8 Puzzle (backup otomatis)")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play Mode", "Klik Stop dahulu sebelum merapikan Scene 8.", "OK");
            return;
        }
        if (!File.Exists(SceneFile))
        {
            EditorUtility.DisplayDialog("Scene 8 belum ditemukan",
                "Scene08_Puzzle.unity belum ada di Assets/VRSurat/Scenes. Buat Scene 8 dari menu VR-SURAT nomor 17 terlebih dahulu.", "OK");
            return;
        }
        if (!File.Exists(TexturePath + "ui_header.png") || !File.Exists(TexturePath + "ui_boardbg.png"))
        {
            EditorUtility.DisplayDialog("Paket UI belum terpasang",
                "File tekstur Scene8_Rapi belum ditemukan. Salin folder Assets dari paket ke folder UTAMA proyek Unity terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            // Selalu backup sebelum perubahan. Jangan overwrite backup lama.
            Directory.CreateDirectory(BackupFolder);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string backup = BackupFolder + "/Scene08_Puzzle_SEBELUM_RAPI_" + stamp + ".unity";
            File.Copy(SceneFile, backup, false);
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.OpenScene(SceneFile, OpenSceneMode.Single);
            VRSuratPuzzleController controller = FindComponentInScene<VRSuratPuzzleController>(scene);
            if (controller == null)
            {
                throw new InvalidOperationException("VRSuratPuzzleController tidak ditemukan pada Scene 8. Tidak ada UI yang diubah; backup tetap tersedia.");
            }
            Directory.CreateDirectory(MaterialPath);
            Dictionary<string, Material> mats = new Dictionary<string, Material>();
            int updated = 0;

            // Header: pisahkan informasi sesi, judul, instruksi, dan kepala dua kolom.
            updated += SetQuad(scene, mats, "Kotak Informasi Progres", "ui_status.png", 0f, 3.115f, -.35f, 4.00f, .265f);
            updated += SetQuad(scene, mats, "Papan Judul Puzzle", "ui_header.png", 0f, 2.815f, -.35f, 3.73f, .42f);
            updated += SetQuad(scene, mats, "Petunjuk Controller Mouse", "ui_help.png", 0f, 2.52f, -.36f, 3.69f, .205f);
            updated += SetQuad(scene, mats, "Judul Baki", "ui_tray.png", -.965f, 2.304f, -.375f, 1.72f, .23f);
            updated += SetQuad(scene, mats, "Judul Papan", "ui_board.png", .965f, 2.304f, -.375f, 1.72f, .23f);
            updated += SetQuad(scene, mats, "Latar Baki", "ui_traybg.png", -.965f, 1.452f, -.26f, 1.73f, 1.73f);
            updated += SetQuad(scene, mats, "Latar Papan", "ui_boardbg.png", .965f, 1.452f, -.26f, 1.73f, 1.73f);

            // Feedback dan navigasi di bagian bawah, jauh dari potongan dan papan.
            updated += SetQuad(scene, mats, "Kotak Feedback", "ui_notice.png", 0f, .443f, -.34f, 3.84f, .235f);
            updated += SetQuad(scene, mats, "KEMBALI - Scene 3", "ui_back.png", -1.28f, .158f, -.46f, 1.18f, .253f);
            updated += SetQuad(scene, mats, "LIHAT SURAT - zoom", "ui_preview.png", 0f, .158f, -.46f, 1.18f, .253f);
            updated += SetQuad(scene, mats, "LANJUT SURAT - setelah lengkap", "ui_next.png", 1.28f, .158f, -.46f, 1.18f, .253f);

            // Posisi papan, baki, slot, dan potongan dipindahkan SEKALIGUS.
            // Variabel controller disesuaikan agar BeginLetter() tidak mengembalikan layout lama saat Play.
            controller.boardCenter = new Vector3(.965f, 1.455f, -.445f);
            controller.trayCenter = new Vector3(-.965f, 1.455f, -.445f);
            controller.boardWidth = 1.27f;
            controller.boardHeight = 1.48f;
            controller.snapDistance = .43f;

            int[] shuffle4 = {2, 0, 3, 1};
            for (int i = 0; i < Mathf.Min(9, controller.slotTransforms.Length); i++)
            {
                Transform slot = controller.slotTransforms[i];
                if (slot == null) continue;
                // Preview dalam Edit Mode menggunakan layout Mudah; saat Play layout berubah mengikuti level.
                int col = i % 2;
                int row = i / 2;
                if (i < 4)
                {
                    slot.position = controller.boardCenter + new Vector3((col - .5f) * controller.boardWidth / 2f,
                        (.5f - row) * controller.boardHeight / 2f, 0f);
                    slot.rotation = Quaternion.identity;
                    slot.localScale = new Vector3(controller.boardWidth / 2f * .985f,
                        controller.boardHeight / 2f * .985f, 1f);
                }
                var meshRenderer = slot.GetComponent<MeshRenderer>();
                if (meshRenderer != null)
                    meshRenderer.sharedMaterial = GetMaterial("ui_slot.png", mats);
            }
            for (int i = 0; i < Mathf.Min(4, controller.pieces.Length); i++)
            {
                VRSuratPuzzlePiece piece = controller.pieces[i];
                if (piece == null) continue;
                int slotInTray = Array.IndexOf(shuffle4, i);
                int col = slotInTray % 2;
                int row = slotInTray / 2;
                float pw = controller.boardWidth / 2f;
                float ph = controller.boardHeight / 2f;
                piece.transform.position = controller.trayCenter + new Vector3(
                    (col - .5f) * pw * 1.03f, (.5f - row) * ph * 1.03f, 0f);
                piece.transform.rotation = Quaternion.identity;
                piece.transform.localScale = new Vector3(pw * .97f, ph * .97f, 1f);
            }

            // Teks dinamis tetap diupdate oleh script puzzle ASLI; hanya skala dan posisi UI berubah.
            SetText(controller.progressText, new Vector3(.16f, 3.104f, -.515f), .015f, TextAnchor.MiddleCenter, TextAlignment.Center);
            SetText(controller.noticeText, new Vector3(0f, .435f, -.54f), .019f, TextAnchor.MiddleCenter, TextAlignment.Center);

            // Zoom surat dan panel hasil: dipisahkan dari area gameplay, tidak mengubah fungsinya.
            Transform previewRoot = Find(scene, "PREVIEW SURAT UTUH (BUKA TUTUP)");
            if (previewRoot != null && Find(scene, "UI8 - Backdrop Preview") == null)
            {
                GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
                backdrop.name = "UI8 - Backdrop Preview";
                backdrop.transform.SetParent(previewRoot, false);
                backdrop.transform.position = new Vector3(0f, 1.56f, -.54f);
                backdrop.transform.localScale = new Vector3(3.79f, 3.20f, 1f);
                backdrop.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial("ui_preview_back.png", mats);
                Collider col = backdrop.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            updated += SetQuad(scene, mats, "Judul Preview", "ui_preview_title.png", 0f, 2.83f, -.81f, 2.60f, .26f);
            MoveQuad(scene, "SURAT LENGKAP - zoom 30 dokumen", 0f, 1.53f, -.83f, 1.72f, 2.39f);
            updated += SetQuad(scene, mats, "TUTUP SURAT - kembali ke Puzzle", "ui_close.png", 1.10f, .18f, -.88f, 1.16f, .25f);

            updated += SetQuad(scene, mats, "Papan Hasil", "ui_result.png", 0f, 1.52f, -.58f, 3.18f, 3.05f);
            SetText(controller.resultText, new Vector3(-1.17f, 2.14f, -.69f), .021f,
                TextAnchor.UpperLeft, TextAlignment.Left);
            updated += SetQuad(scene, mats, "ULANGI - Puzzle", "ui_restart.png", -.82f, .39f, -.70f, 1.32f, .28f);
            updated += SetQuad(scene, mats, "MENU UTAMA - Scene 1", "ui_home.png", .82f, .39f, -.70f, 1.32f, .28f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Gagal menyimpan perubahan Scene 8.");
            Debug.Log("[VR-SURAT Puzzle UI] Layout dirapikan; " + updated + " elemen UI diperbarui. Backup: " + backup);
            EditorUtility.DisplayDialog("UI Puzzle berhasil dirapikan",
                "Scene 8 sudah disimpan dengan layout baru.\n\n" +
                "- Judul dan progres terpisah\n- Papan dan baki simetris\n" +
                "- Tombol di bagian bawah\n- Preview surat dan hasil lebih rapi\n\n" +
                "Puzzle dan 30 surat tetap sama.\n\nCadangan scene:\n" + backup, "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT Puzzle UI] " + ex);
            EditorUtility.DisplayDialog("Gagal merapikan Scene 8", ex.Message +
                "\n\nScene asli telah dicadangkan jika proses backup selesai. Lihat Console untuk detail.", "OK");
        }
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        foreach (var go in scene.GetRootGameObjects())
        {
            var component = go.GetComponentInChildren<T>(true);
            if (component != null) return component;
        }
        return null;
    }
    private static Transform Find(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
    private static int SetQuad(Scene scene, Dictionary<string, Material> mats, string name,
        string asset, float x, float y, float z, float w, float h)
    {
        Transform t = Find(scene, name);
        if (t == null) { Debug.LogWarning("[Puzzle UI] Objek UI tidak ditemukan: " + name); return 0; }
        t.position = new Vector3(x,y,z);
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(w,h,1f);
        MeshRenderer renderer = t.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sharedMaterial = GetMaterial(asset, mats);
        return 1;
    }
    private static void MoveQuad(Scene scene, string name, float x, float y, float z, float w, float h)
    {
        Transform t = Find(scene, name);
        if (t == null) return;
        t.position = new Vector3(x,y,z);
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(w,h,1f);
    }
    private static void SetText(TextMesh text, Vector3 position, float scale, TextAnchor anchor, TextAlignment alignment)
    {
        if (text == null) return;
        text.transform.position = position;
        text.transform.rotation = Quaternion.identity;
        text.transform.localScale = Vector3.one;
        text.fontSize = 66;
        text.characterSize = scale;
        text.anchor = anchor;
        text.alignment = alignment;
        text.color = Color.white;
        MeshRenderer renderer = text.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 25;
    }
    private static Material GetMaterial(string texName, Dictionary<string, Material> cache)
    {
        if (cache.TryGetValue(texName, out var cached)) return cached;
        Directory.CreateDirectory(MaterialPath);
        string path = MaterialPath + "UI8_" + Path.GetFileNameWithoutExtension(texName) + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath + texName);
            if (texture == null) throw new FileNotFoundException("Tekstur UI tidak ditemukan: " + texName);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("Shader Unlit untuk material UI tidak ditemukan.");
            mat = new Material(shader);
            mat.name = "UI8_" + Path.GetFileNameWithoutExtension(texName);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (urp && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            mat.color = Color.white;
            AssetDatabase.CreateAsset(mat, path);
        }
        cache[texName] = mat;
        return mat;
    }
}
#endif
