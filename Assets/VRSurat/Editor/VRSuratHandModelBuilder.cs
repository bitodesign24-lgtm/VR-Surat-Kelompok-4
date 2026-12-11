#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Membuat dua tangan low-poly langsung di Hierarchy Scene 4.
/// Aman dijalankan ulang: tidak menghapus objek yang sudah dibuat.
/// </summary>
public static class VRSuratHandModelBuilder
{
    private const string MaterialFolder = "Assets/VRSurat/Generated/VRHands";

    [MenuItem("VR-SURAT/16 - BUAT Model Tangan VR Kiri dan Kanan")]
    public static void BuildHands()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.name.Contains("Scene04"))
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Buka Scene04_AnalisisSurat terlebih dahulu, lalu jalankan menu ini di luar Play Mode.", "OK");
            return;
        }
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Hentikan Play Mode dulu.", "OK");
            return;
        }

        Transform xrRig = FindInActiveScene(scene, "XR Origin (XR Rig)");
        if (xrRig == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "XR Origin (XR Rig) tidak ditemukan. Jangan membuat XR Origin kedua. Periksa Hierarchy.", "OK");
            return;
        }
        Transform leftController = FindChildRecursive(xrRig, "Left Controller");
        Transform rightController = FindChildRecursive(xrRig, "Right Controller");
        if (leftController == null || rightController == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Left Controller atau Right Controller tidak ditemukan di dalam XR Origin.", "OK");
            return;
        }

        CreateFolderIfMissing("Assets", "VRSurat");
        CreateFolderIfMissing("Assets/VRSurat", "Generated");
        CreateFolderIfMissing("Assets/VRSurat/Generated", "VRHands");

        Material skin = GetOrCreateMaterial("VRHand_Glove_Teal.mat", new Color(0.28f, 0.69f, 0.65f));
        Material cuff = GetOrCreateMaterial("VRHand_Cuff_Navy.mat", new Color(0.11f, 0.23f, 0.33f));
        bool madeLeft = BuildOneHand(leftController, true, skin, cuff);
        bool madeRight = BuildOneHand(rightController, false, skin, cuff);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("VR-SURAT - Tangan VR",
            "Selesai. Tangan kiri: " + (madeLeft ? "dibuat" : "sudah ada") +
            ". Tangan kanan: " + (madeRight ? "dibuat" : "sudah ada") +
            ".\n\nBuka Hierarchy pada Left/Right Controller > Hand Model. Tekan Ctrl+S untuk menyimpan.\n\nIni visual tangan low-poly. Fungsi mengambil surat akan dihubungkan pada tahap berikutnya.", "OK");
    }

    [MenuItem("VR-SURAT/17 - NONAKTIFKAN Audio Listener Kamera Desktop (Scene 4)")]
    public static void DisableOldAudioListener()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.name.Contains("Scene04"))
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Buka Scene04_AnalisisSurat lebih dahulu.", "OK");
            return;
        }
        Transform oldCam = FindInActiveScene(scene, "Main Camera - Scene 4");
        if (oldCam == null)
        {
            EditorUtility.DisplayDialog("VR-SURAT", "Kamera desktop lama tidak ditemukan. Periksa Audio Listener secara manual di Hierarchy.", "OK");
            return;
        }
        AudioListener listener = oldCam.GetComponent<AudioListener>();
        if (listener != null && listener.enabled)
        {
            Undo.RecordObject(listener, "Nonaktifkan Audio Listener Desktop");
            listener.enabled = false;
            EditorSceneManager.MarkSceneDirty(scene);
        }
        EditorUtility.DisplayDialog("VR-SURAT", "Audio Listener kamera desktop sudah dinonaktifkan (atau memang tidak aktif). Kamera tidak dihapus. Tekan Ctrl+S.", "OK");
    }

    private static bool BuildOneHand(Transform controller, bool isLeft, Material skin, Material cuff)
    {
        Transform visual = FindChildRecursive(controller, isLeft ? "Left Controller Visual" : "Right Controller Visual");
        if (visual != null) visual.gameObject.SetActive(false);

        string correctName = isLeft ? "Left Hand Model" : "Right Hand Model";
        Transform hand = controller.Find(correctName);
        if (hand == null)
        {
            // Menangani nama yang keliru dari langkah sebelumnya, mis. "Right Left Model".
            foreach (Transform child in controller)
            {
                string n = child.name.ToLowerInvariant();
                if (n.Contains("model") && !n.Contains("controller") && !n.Contains("visual"))
                {
                    hand = child;
                    hand.name = correctName;
                    break;
                }
            }
        }
        if (hand == null)
        {
            GameObject root = new GameObject(correctName);
            Undo.RegisterCreatedObjectUndo(root, "Create VR Hand Model");
            root.transform.SetParent(controller, false);
            hand = root.transform;
        }
        else if (hand.name != correctName)
        {
            hand.name = correctName;
        }

        // Jangan mengganti transform hasil edit user pada placeholder lama.
        if (hand.Find("VRHand_Geometry") != null) return false;

        GameObject geo = new GameObject("VRHand_Geometry");
        Undo.RegisterCreatedObjectUndo(geo, "Create VR Hand Geometry");
        geo.transform.SetParent(hand, false);
        geo.transform.localPosition = new Vector3(0, -0.025f, 0.095f);
        geo.transform.localRotation = Quaternion.identity;
        geo.transform.localScale = Vector3.one;

        Part("Telapak", PrimitiveType.Cube, geo.transform, new Vector3(0, 0, 0),
            new Vector3(0.094f, 0.030f, 0.107f), skin);
        Part("PunggungTangan", PrimitiveType.Sphere, geo.transform, new Vector3(0, -0.005f, -0.008f),
            new Vector3(0.083f, 0.034f, 0.088f), skin);
        Part("Pergelangan", PrimitiveType.Cube, geo.transform, new Vector3(0, 0, -0.067f),
            new Vector3(0.071f, 0.039f, 0.048f), cuff);

        List<Transform> roots = new List<Transform>();
        List<Transform> tips = new List<Transform>();
        float[] offsets = {-0.034f, -0.011f, 0.012f, 0.034f};
        float[] first = {0.049f, 0.059f, 0.056f, 0.045f};
        float[] second = {0.034f, 0.036f, 0.034f, 0.030f};
        for (int i = 0; i < 4; i++)
        {
            GameObject baseJoint = new GameObject("Jari_" + (i + 1) + "_Pangkal");
            baseJoint.transform.SetParent(geo.transform, false);
            baseJoint.transform.localPosition = new Vector3(offsets[i], 0f, 0.052f);
            Part("Ruas_1", PrimitiveType.Capsule, baseJoint.transform,
                new Vector3(0, 0, first[i] / 2f), new Vector3(0.013f, first[i] / 2f, 0.013f), skin,
                Quaternion.Euler(90f, 0, 0));
            GameObject tipJoint = new GameObject("Jari_" + (i + 1) + "_Ujung");
            tipJoint.transform.SetParent(baseJoint.transform, false);
            tipJoint.transform.localPosition = new Vector3(0, 0, first[i]);
            Part("Ruas_2", PrimitiveType.Capsule, tipJoint.transform,
                new Vector3(0, 0, second[i] / 2f), new Vector3(0.011f, second[i] / 2f, 0.011f), skin,
                Quaternion.Euler(90f, 0, 0));
            roots.Add(baseJoint.transform);
            tips.Add(tipJoint.transform);
        }

        float side = isLeft ? 1f : -1f;
        GameObject thumbRoot = new GameObject("IbuJari_Pangkal");
        thumbRoot.transform.SetParent(geo.transform, false);
        thumbRoot.transform.localPosition = new Vector3(0.046f * side, 0, -0.020f);
        thumbRoot.transform.localRotation = Quaternion.Euler(0, side * 52f, 0);
        Part("IbuJari_Ruas1", PrimitiveType.Capsule, thumbRoot.transform,
            new Vector3(0, 0, 0.023f), new Vector3(0.019f, 0.023f, 0.019f), skin,
            Quaternion.Euler(90f, 0, 0));
        GameObject thumbTip = new GameObject("IbuJari_Ujung");
        thumbTip.transform.SetParent(thumbRoot.transform, false);
        thumbTip.transform.localPosition = new Vector3(0, 0, 0.044f);
        Part("IbuJari_Ruas2", PrimitiveType.Capsule, thumbTip.transform,
            new Vector3(0, 0, 0.015f), new Vector3(0.017f, 0.015f, 0.017f), skin,
            Quaternion.Euler(90f, 0, 0));
        roots.Add(thumbRoot.transform);
        tips.Add(thumbTip.transform);

        VRSuratHandGripVisual animator = hand.GetComponent<VRSuratHandGripVisual>();
        if (animator == null) animator = Undo.AddComponent<VRSuratHandGripVisual>(hand.gameObject);
        animator.Configure(isLeft, roots.ToArray(), tips.ToArray());
        EditorUtility.SetDirty(animator);
        return true;
    }

    private static GameObject Part(string name, PrimitiveType primitive, Transform parent,
        Vector3 pos, Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject go = GameObject.CreatePrimitive(primitive);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rotation ?? Quaternion.identity;
        go.transform.localScale = scale;
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider); // visual saja
        return go;
    }

    private static Material GetOrCreateMaterial(string fileName, Color color)
    {
        string path = MaterialFolder + "/" + fileName;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void CreateFolderIfMissing(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static Transform FindInActiveScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform result = FindChildRecursive(root.transform, name);
            if (result != null) return result;
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform result = FindChildRecursive(child, name);
            if (result != null) return result;
        }
        return null;
    }
}
#endif
