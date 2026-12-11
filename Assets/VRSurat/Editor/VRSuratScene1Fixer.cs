#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Memperbaiki SCENE YANG SEDANG TERBUKA tanpa membuat ulang objek kantor.
/// Dipakai oleh pengguna V3 yang sudah mengedit objek di Hierarchy.
/// </summary>
public static class VRSuratScene1Fixer
{
    [MenuItem("VR-SURAT/03 - PERBAIKI Scene Aktif (UI + WASD)")]
    public static void RepairSceneInPlace()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Matikan Play Mode terlebih dahulu, lalu ulangi menu ini.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Buka Scene01_MainMenu.unity dari Assets/VRSurat/Scenes terlebih dahulu.", "OK");
            return;
        }

        VRSuratMenuController menu = Object.FindFirstObjectByType<VRSuratMenuController>();
        if (menu == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Tidak menemukan UI - Menu 3D di scene ini. Buka Scene01_MainMenu dulu.", "OK");
            return;
        }
        Camera camera = menu.playerCamera != null ? menu.playerCamera : Camera.main;
        if (camera == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Main Camera belum ditemukan di scene.", "OK");
            return;
        }

        // Bug V3: Quad face mengarah -Z, tetapi semua Quad diputar 180 derajat,
        // sehingga kamera yang berada di -Z hanya melihat sisi belakang (culled).
        // Perbaiki rotasi hanya pada Quad milik UI, bukan dekorasi atau furniture.
        int fixedCount = 0;
        foreach (MeshFilter mesh in menu.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mesh.sharedMesh == null) continue;
            Undo.RecordObject(mesh.transform, "VR-SURAT UI hadap pemain");
            mesh.transform.rotation = Quaternion.identity;
            EditorUtility.SetDirty(mesh.transform);
            fixedCount++;
        }

        Transform rig = menu.xrRig != null ? menu.xrRig : camera.transform.parent;
        if (rig == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Rig player tidak ditemukan. Pastikan Player memiliki Main Camera sebagai anak.", "OK");
            return;
        }
        VRSuratDesktopMovement movement = rig.GetComponent<VRSuratDesktopMovement>();
        if (movement == null) movement = Undo.AddComponent<VRSuratDesktopMovement>(rig.gameObject);
        Undo.RecordObject(movement, "VR-SURAT aktifkan gerakan desktop");
        movement.playerCamera = camera;
        EditorUtility.SetDirty(movement);

        if (menu.homePanel != null) menu.homePanel.SetActive(true);
        if (menu.overlays != null) menu.overlays.SetActive(false);
        if (menu.audioOffButton != null) menu.audioOffButton.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = menu.gameObject;
        Debug.Log("[VR-SURAT V4] Scene diperbaiki: " + fixedCount + " panel UI menghadap pemain; WASD + mouse kanan aktif. Semua objek Hierarchy tetap bisa diedit.");
        EditorUtility.DisplayDialog("VR-SURAT - Sukses", "Panel UI diperbaiki (" + fixedCount + " Quad). WASD dan putar kamera aktif. Scene telah disimpan. Tekan Play untuk mencoba.", "OK");
    }
}
#endif
