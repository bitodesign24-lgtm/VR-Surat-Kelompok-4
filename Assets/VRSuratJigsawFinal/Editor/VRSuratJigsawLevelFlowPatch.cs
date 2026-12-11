#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Menyederhanakan UI Scene 8: pilihan level hanya di Scene 3 (sebelum gameplay),
/// bukan di papan puzzle. Membuat backup scene sebelum mengubahnya.
/// Tidak menyentuh Scene 1,2,3,4,7,9 atau script VRSuratJigsawGame.
/// </summary>
public static class VRSuratJigsawLevelFlowPatch
{
    private const string SceneDir = "Assets/VRSurat/Scenes/";
    private const string FinalScene = SceneDir + "Scene08_Puzzle_Jigsaw_Final.unity";
    private const string ActivatedScene = SceneDir + "Scene08_Puzzle.unity";

    [MenuItem("VR-SURAT/34 - PINDAHKAN Pilih Level ke SEBELUM Puzzle (BACKUP)")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play", "Hentikan Play Mode sebelum menjalankan menu 34.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string target = System.IO.File.Exists(FinalScene) ? FinalScene : ActivatedScene;
        if (!System.IO.File.Exists(target))
        {
            EditorUtility.DisplayDialog("Scene Puzzle tidak ditemukan",
                "Scene08_Puzzle_Jigsaw_Final.unity / Scene08_Puzzle.unity tidak ditemukan. Pastikan proyek VR-SURAT yang tepat sudah dibuka.", "OK");
            return;
        }

        try
        {
            Scene scene = EditorSceneManager.OpenScene(target, OpenSceneMode.Single);
            VRSuratJigsawGame game = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<VRSuratJigsawGame>(true))
                .FirstOrDefault();
            if (game == null)
            {
                EditorUtility.DisplayDialog("Belum memakai Scene Jigsaw Baru",
                    "Scene ini tidak memiliki VRSuratJigsawGame. Buat Scene 8 Jigsaw melalui menu 32 dahulu.", "OK");
                return;
            }

            RectTransform canvas = game.GetComponent<RectTransform>();
            if (canvas == null)
                throw new InvalidOperationException("Canvas Jigsaw tidak ditemukan pada objek VRSuratJigsawGame.");

            if (canvas.Find("STATUS - LEVEL DIPILIH DI SCENE 3") != null)
            {
                EditorUtility.DisplayDialog("Sudah diperbaiki",
                    "Tombol level di papan sudah dipindahkan. Uji alur Scene 3 > Pilih Level > Mulai > Puzzle.", "OK");
                return;
            }

            string folder = SceneDir + "Backups";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(SceneDir.TrimEnd('/'), "Backups");
            string backup = AssetDatabase.GenerateUniqueAssetPath(folder + "/Scene08_Jigsaw_SEBELUM_PILIH_LEVEL.unity");
            if (!AssetDatabase.CopyAsset(target, backup))
                throw new InvalidOperationException("Gagal membuat cadangan scene. Tidak ada UI yang diubah.");

            // Tombol di dalam gameplay tidak dihapus: nonaktifkan supaya aman dan tetap editable.
            if (game.levelButtons != null)
            {
                foreach (Button btn in game.levelButtons)
                    if (btn != null) btn.gameObject.SetActive(false);
            }

            Transform levelLabel = canvas.Find("LABEL - Pilih Level");
            if (levelLabel != null)
            {
                // Alih fungsi judul kecil, bukan lagi pilihan level.
                levelLabel.gameObject.name = "STATUS - LEVEL DIPILIH DI SCENE 3";
                Text t = levelLabel.GetComponent<Text>();
                if (t != null)
                {
                    t.text = "LEVEL DIPILIH SEBELUM PERMAINAN";
                    t.fontSize = 21;
                    t.alignment = TextAnchor.MiddleCenter;
                }
                RectTransform r = levelLabel as RectTransform;
                if (r != null)
                {
                    r.anchoredPosition = new Vector2(350, 266);
                    r.sizeDelta = new Vector2(720, 35);
                }
            }
            else
            {
                // Penanda agar patch idempoten jika label sebelumnya sudah berganti nama.
                GameObject marker = new GameObject("STATUS - LEVEL DIPILIH DI SCENE 3", typeof(RectTransform));
                marker.transform.SetParent(canvas, false);
                marker.SetActive(false);
            }

            // Latar tempat tombol sebelumnya dipakai menjadi panel status level aktif.
            Transform zone = canvas.Find("Zona Pilihan Level");
            if (zone != null) zone.gameObject.name = "PANEL STATUS LEVEL AKTIF";

            // Script permainan sudah mengisi documentText sesuai level dari PlayerPrefs Scene 3.
            if (game.documentText != null)
            {
                RectTransform r = game.documentText.rectTransform;
                r.anchoredPosition = new Vector2(350, 215);
                r.sizeDelta = new Vector2(708, 58);
                game.documentText.fontSize = 27;
                game.documentText.alignment = TextAnchor.MiddleCenter;
            }

            // Tombol "KEMBALI" sudah mengarah ke Scene03_PilihLevel. Ubah label agar jelas.
            Transform back = canvas.Find("TOMBOL - KEMBALI LEVEL");
            if (back != null)
            {
                Text label = back.GetComponentsInChildren<Text>(true).FirstOrDefault();
                if (label != null)
                {
                    label.text = "GANTI LEVEL";
                    label.fontSize = 16;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, target))
                throw new InvalidOperationException("Gagal menyimpan Scene Jigsaw yang sudah diperbarui.");

            Debug.Log("[VR-SURAT] Menu level di papan disembunyikan. Level dipilih di Scene03_PilihLevel. Backup: " + backup);
            EditorUtility.DisplayDialog("ALUR LEVEL SUDAH DIPINDAHKAN",
                "Berhasil!\n\nSekarang level dipilih di Scene 3 sebelum permainan dimulai. " +
                "Tombol Mudah / Sedang / Sulit tidak lagi tampil di papan puzzle.\n\n" +
                "Backup: " + backup + "\n\n" +
                (target == FinalScene ? "Setelah dicek, jalankan menu 33 untuk mengaktifkan Jigsaw sebagai Scene08_Puzzle." : "Scene08_Puzzle aktif sudah diperbarui.") +
                "\n\nUji dari Scene03_PilihLevel, bukan langsung Play di Scene08.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT] Gagal memindahkan level: " + ex);
            EditorUtility.DisplayDialog("Perbaikan gagal", ex.Message + "\nCek Console Unity.", "OK");
        }
    }
}
#endif
