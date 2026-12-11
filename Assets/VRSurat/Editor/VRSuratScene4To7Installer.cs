#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VRSuratScene4To7Installer
{
    private const string Scene4Path = "Assets/VRSurat/Scenes/Scene04_AnalisisSurat.unity";
    private const string Scene7Path = "Assets/VRSurat/Scenes/Scene07_GameOver.unity";

    [MenuItem("VR-SURAT/25 - HUBUNGKAN surat selesai ke Scene 7")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play", "Matikan Play Mode lebih dulu.", "OK");
            return;
        }
        if (!File.Exists(Scene4Path) || !File.Exists(Scene7Path))
        {
            EditorUtility.DisplayDialog("Scene belum lengkap", "Scene04_AnalisisSurat dan Scene07_GameOver harus sudah tersedia di Assets/VRSurat/Scenes.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string oldScenePath = SceneManager.GetActiveScene().path;
        try
        {
            string backups = "Assets/VRSurat/Scenes/Backups";
            Directory.CreateDirectory(backups);
            AssetDatabase.Refresh();
            string backupName = backups + "/Scene04_AnalisisSurat_SebelumFinishLink_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".unity";
            if (!AssetDatabase.CopyAsset(Scene4Path, backupName))
                throw new IOException("Backup Scene 4 gagal dibuat. Proses dibatalkan.");

            Scene scene4 = EditorSceneManager.OpenScene(Scene4Path, OpenSceneMode.Single);
            VRSuratScene4Controller controller = null;
            foreach (GameObject root in scene4.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<VRSuratScene4Controller>(true);
                if (controller != null) break;
            }
            if (controller == null) throw new InvalidOperationException("VRSuratScene4Controller tidak ditemukan di Scene 4.");

            var bridge = controller.GetComponent<VRSuratScene4FinishToGameOver>();
            if (bridge == null) bridge = controller.gameObject.AddComponent<VRSuratScene4FinishToGameOver>();
            bridge.sorterController = controller;
            bridge.gameOverScene = "Scene07_GameOver";
            EditorUtility.SetDirty(bridge);
            EditorSceneManager.MarkSceneDirty(scene4);
            if (!EditorSceneManager.SaveScene(scene4)) throw new IOException("Scene 4 gagal disimpan.");

            Scene scene7 = EditorSceneManager.OpenScene(Scene7Path, OpenSceneMode.Single);
            VRSuratGameOverController gameOver = null;
            foreach (GameObject root in scene7.GetRootGameObjects())
            {
                gameOver = root.GetComponentInChildren<VRSuratGameOverController>(true);
                if (gameOver != null) break;
            }
            if (gameOver != null)
            {
                if (gameOver.GetComponent<VRSuratGameOverResultCaption>() == null)
                    gameOver.gameObject.AddComponent<VRSuratGameOverResultCaption>();
                EditorSceneManager.MarkSceneDirty(scene7);
                if (!EditorSceneManager.SaveScene(scene7)) throw new IOException("Scene 7 gagal disimpan.");
            }

            // Daftarkan kedua scene tanpa mengganti daftar yang lain.
            var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (string path in new[] { Scene4Path, Scene7Path })
            {
                int index = buildScenes.FindIndex(s => s.path == path);
                if (index < 0) buildScenes.Add(new EditorBuildSettingsScene(path, true));
                else buildScenes[index].enabled = true;
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            Debug.Log("[VR-SURAT] Penghubung selesai: Scene 4 -> Scene 7 ketika surat terakhir benar. Backup: " + backupName);
            EditorUtility.DisplayDialog("Terhubung!", "Scene 4 akan membuka Scene 7 setelah semua surat selesai. Skor/benar/salah/waktu ikut ditampilkan.\n\nBackup Scene 4: " + backupName + "\n\nUji dari Scene 4 dengan menjawab semua surat dengan benar.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[VR-SURAT] Gagal menghubungkan Scene 4 dan Scene 7: " + ex);
            EditorUtility.DisplayDialog("Pemasangan belum berhasil", ex.Message, "OK");
        }
        finally
        {
            if (!string.IsNullOrEmpty(oldScenePath) && File.Exists(oldScenePath))
                EditorSceneManager.OpenScene(oldScenePath, OpenSceneMode.Single);
            else
                EditorSceneManager.OpenScene(Scene4Path, OpenSceneMode.Single);
        }
    }
}
#endif
