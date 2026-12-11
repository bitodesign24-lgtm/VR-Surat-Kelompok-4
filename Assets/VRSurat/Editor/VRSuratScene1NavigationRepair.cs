using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Memperbaiki referensi controller dan tombol 3D Scene01_MainMenu yang hilang
/// setelah penyalinan add-on. Tidak membangun ulang objek atau lingkungan.
/// Menu: VR-SURAT > 11 - PERBAIKI tombol Mulai (Scene 1 aman)
/// </summary>
public static class VRSuratScene1NavigationRepair
{
    [MenuItem("VR-SURAT/11 - PERBAIKI tombol Mulai (Scene 1 aman)")]
    public static void Repair()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Hentikan Play Mode sebelum menjalankan perbaikan.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Scene01_MainMenu" || string.IsNullOrEmpty(scene.path))
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Buka dulu Assets/VRSurat/Scenes/Scene01_MainMenu.unity di tab Scene. Patch ini sengaja tidak mengubah Scene 2 atau 3.", "OK");
            return;
        }

        Transform uiRoot = FindRoot(scene, "UI - Menu 3D");
        Transform playerRoot = FindRoot(scene, "PLAYER - ");
        if (uiRoot == null || playerRoot == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Kelompok UI atau PLAYER tidak ditemukan. Tidak ada objek yang diubah. Periksa Hierarchy Scene 1.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveScene(scene))
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Scene 1 tidak bisa disimpan. Perbaikan dibatalkan.", "OK");
            return;
        }

        const string backupFolder = "Assets/VRSurat/Scenes/Backups";
        if (!AssetDatabase.IsValidFolder(backupFolder))
        {
            AssetDatabase.CreateFolder("Assets/VRSurat/Scenes", "Backups");
        }
        string backup = AssetDatabase.GenerateUniqueAssetPath(
            backupFolder + "/Scene01_MainMenu_SebelumPerbaikan.unity");
        if (!AssetDatabase.CopyAsset(scene.path, backup))
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Gagal membuat salinan cadangan Scene 1. Perbaikan dibatalkan.", "OK");
            return;
        }

        int missingScriptsRemoved = RemoveMissingComponents(uiRoot) + RemoveMissingComponents(playerRoot);

        Camera camera = playerRoot.GetComponentInChildren<Camera>(true);
        if (camera == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Backup dibuat, tetapi Camera dalam PLAYER tidak ditemukan. Silakan periksa Hierarchy.", "OK");
            return;
        }

        if (camera.gameObject.tag != "MainCamera") camera.gameObject.tag = "MainCamera";

        VRSuratMenuController controller = uiRoot.GetComponent<VRSuratMenuController>();
        if (controller == null) controller = Undo.AddComponent<VRSuratMenuController>(uiRoot.gameObject);
        Undo.RecordObject(controller, "Perbaiki referensi menu Scene 1");
        controller.playerCamera = camera;
        controller.xrRig = playerRoot;
        controller.maxRayDistance = 30f;

        Transform home = FindDescendant(uiRoot, "HOME - Menu Utama");
        Transform overlay = FindDescendant(uiRoot, "OVERLAY - Panel Lanjutan");
        controller.homePanel = home != null ? home.gameObject : null;
        controller.overlays = overlay != null ? overlay.gameObject : null;
        controller.selectGamePanel = AsGameObject(FindDescendant(uiRoot, "Pilih Game (mockup Scene 2)"));
        controller.settingsPanel = AsGameObject(FindDescendant(uiRoot, "Pengaturan Audio"));
        controller.helpPanel = AsGameObject(FindDescendant(uiRoot, "Tutorial / Cara Main"));
        controller.comingSoonPanel = AsGameObject(FindDescendant(uiRoot, "Lanjutan Scene 2"));
        controller.audioOnButton = AsGameObject(FindDescendant(uiRoot, "Matikan Audio"));
        controller.audioOffButton = AsGameObject(FindDescendant(uiRoot, "Nyalakan Audio"));
        EditorUtility.SetDirty(controller);

        int count = 0;
        count += Bind(uiRoot, "01 - Mulai Game", controller, VRSuratMenuController.MenuCommand.Start);
        count += Bind(uiRoot, "02 - Pengaturan", controller, VRSuratMenuController.MenuCommand.Settings);
        count += Bind(uiRoot, "03 - Cara Main", controller, VRSuratMenuController.MenuCommand.Help);
        count += Bind(uiRoot, "Keluar / Exit (opsional)", controller, VRSuratMenuController.MenuCommand.Exit);
        count += Bind(uiRoot, "Sorter", controller, VRSuratMenuController.MenuCommand.Sorter);
        count += Bind(uiRoot, "Puzzle", controller, VRSuratMenuController.MenuCommand.Puzzle);
        count += Bind(uiRoot, "Kembali dari Pilih Game", controller, VRSuratMenuController.MenuCommand.Back);
        count += Bind(uiRoot, "Matikan Audio", controller, VRSuratMenuController.MenuCommand.ToggleAudio);
        count += Bind(uiRoot, "Nyalakan Audio", controller, VRSuratMenuController.MenuCommand.ToggleAudio);
        count += Bind(uiRoot, "Kembali dari Pengaturan", controller, VRSuratMenuController.MenuCommand.Back);
        count += Bind(uiRoot, "Kembali dari Tutorial", controller, VRSuratMenuController.MenuCommand.Back);
        count += Bind(uiRoot, "Menu Utama", controller, VRSuratMenuController.MenuCommand.Back);

        if (home != null) home.gameObject.SetActive(true);
        if (overlay != null) overlay.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        string scene2State = Application.CanStreamedLevelBeLoaded("Scene02_PilihGame")
            ? "Scene 2 terdaftar dan bisa dimuat."
            : "Scene 2 BELUM terdaftar di Scene List.";
        Debug.Log("[VR-SURAT FIX 11] Komponen script hilang yang dibersihkan: " + missingScriptsRemoved +
                  ". Tombol 3D dihubungkan ulang: " + count + ". " + scene2State +
                  " Backup: " + backup);
        Selection.activeGameObject = uiRoot.gameObject;
        EditorUtility.DisplayDialog("VR-SURAT - Perbaikan Scene 1",
            "Perbaikan tersimpan tanpa membangun ulang ruangan.\n\n" +
            "Script hilang dibersihkan: " + missingScriptsRemoved + "\n" +
            "Tombol dihubungkan ulang: " + count + "\n" +
            scene2State + "\n\n" +
            "Cadangan: " + backup + "\n\n" +
            "Buka tab Game, tekan Play, lalu klik Mulai Game.", "OK");
    }

    private static int Bind(Transform root, string buttonName, VRSuratMenuController controller,
        VRSuratMenuController.MenuCommand command)
    {
        Transform t = FindDescendant(root, buttonName);
        if (t == null)
        {
            Debug.LogWarning("[VR-SURAT FIX 11] Tombol tidak ditemukan: " + buttonName);
            return 0;
        }
        GameObject go = t.gameObject;
        VRSuratMenuTarget target = go.GetComponent<VRSuratMenuTarget>();
        if (target == null) target = Undo.AddComponent<VRSuratMenuTarget>(go);
        BoxCollider box = go.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(go);
        Undo.RecordObject(box, "Perbaiki collider tombol");
        box.center = Vector3.zero;
        box.size = new Vector3(1f, 1f, 0.09f);
        box.enabled = true;
        box.isTrigger = false;
        EditorUtility.SetDirty(box);
        Undo.RecordObject(target, "Perbaiki fungsi tombol");
        target.controller = controller;
        target.command = command;
        target.enabled = true;
        EditorUtility.SetDirty(target);
        return 1;
    }

    private static Transform FindRoot(Scene scene, string startsWith)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name.StartsWith(startsWith, StringComparison.Ordinal)) return root.transform;
        return null;
    }

    private static Transform FindDescendant(Transform parent, string exactName)
    {
        if (parent.name == exactName) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDescendant(child, exactName);
            if (found != null) return found;
        }
        return null;
    }

    private static GameObject AsGameObject(Transform transform)
    {
        return transform != null ? transform.gameObject : null;
    }

    private static int RemoveMissingComponents(Transform root)
    {
        int result = 0;
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
        {
            int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (n <= 0) continue;
            result += n;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }
        return result;
    }
}
