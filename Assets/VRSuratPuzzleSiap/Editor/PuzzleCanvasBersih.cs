using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

public static class PuzzleCanvasBersih
{
    [MenuItem("VR-SURAT/35 - Rapikan Canvas Puzzle")]
    private static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        RawImage panel = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != "VR-SURAT Puzzle") continue;
            var child = root.transform.Find("Panel Referensi");
            if (child) panel = child.GetComponent<RawImage>();
        }
        if (!panel || EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Canvas Puzzle", "Stop Play dan buka Scene08_Puzzle_Ruangan dahulu.", "OK");
            return;
        }

        const string art = "Assets/VRSuratPuzzleSiap/Art/";
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(art + "Panel.png")) || source.width != 1000 || source.height != 563)
                throw new IOException("Ukuran Panel.png harus 1000 x 563.");
            var pixels = source.GetPixels32();
            for (int y = 0; y < source.height; y++)
            for (int x = 0; x < source.width; x++)
            {
                // Rounded UI silhouette, in source pixel coordinates.
                float dx = Mathf.Abs(x + .5f - 500f) - (440f - 19f);
                float dy = Mathf.Abs(source.height - y - .5f - 280f) - (249f - 19f);
                float distance = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude
                    + Mathf.Min(Mathf.Max(dx, dy), 0) - 19f;
                pixels[y * source.width + x].a = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(.5f - distance));
            }
            source.SetPixels32(pixels);
            source.Apply();
            var path = art + "Panel_Canvas_Transparan.png";
            File.WriteAllBytes(path, source.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            Undo.RecordObject(panel.gameObject, "Aktifkan panel puzzle");
            Undo.RecordObject(panel, "Pasang tekstur canvas");
            panel.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            panel.gameObject.SetActive(true);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        finally { Object.DestroyImmediate(source); }
    }
}
