#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu bantuan untuk add-on VR-SURAT Scene 2 dan 3.
/// Tidak membangun ulang Scene 1, dan tidak menimpa Scene 2/3 yang sudah dibuat.
/// </summary>
public static class VRSuratScene23Setup
{
    private const string Root = "Assets/VRSurat";
    private const string Scene1 = Root + "/Scenes/Scene01_MainMenu.unity";
    private const string Scene2 = Root + "/Scenes/Scene02_PilihGame.unity";
    private const string Scene3 = Root + "/Scenes/Scene03_PilihLevel.unity";

    [MenuItem("VR-SURAT/09 - PASANG Scene 2 dan Scene 3 (berurutan)")]
    public static void Pasang()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play Mode", "Matikan Play Mode, lalu jalankan menu 09 lagi.", "OK");
            return;
        }
        if (!Periksa(false)) return;
        if (!File.Exists(Scene2))
        {
            VRSuratScene2Builder.InstallScene2();
            AssetDatabase.Refresh();
        }
        if (!File.Exists(Scene2))
        {
            EditorUtility.DisplayDialog("Scene 2 belum dibuat", "Periksa error di Console. Scene 3 tidak akan dibuat sebelum Scene 2 berhasil.", "OK");
            return;
        }
        if (!File.Exists(Scene3))
        {
            VRSuratScene3Builder.Install();
            AssetDatabase.Refresh();
        }
        if (File.Exists(Scene3))
        {
            EditorUtility.DisplayDialog("Scene 1 - 3 tersedia",
                "Scene 1: " + Scene1 + "\nScene 2: " + Scene2 + "\nScene 3: " + Scene3 +
                "\n\nKlik dua kali nama file .unity pada folder Assets/VRSurat/Scenes untuk mengeditnya di Scene Mode.", "OK");
        }
    }

    [MenuItem("VR-SURAT/10 - CEK lokasi file Scene 1-3")]
    public static void PeriksaManual() { Periksa(true); }

    private static bool Periksa(bool showSuccess)
    {
        StringBuilder message = new StringBuilder();
        string[] files = {
            Scene1,
            Root + "/Editor/VRSuratScene2Builder.cs",
            Root + "/Editor/VRSuratScene3Builder.cs",
            Root + "/Textures/Scene2/s2_header.png",
            Root + "/Textures/Scene3/s3_header.png",
            Root + "/Scripts/VRSuratDesktopMovement.cs"
        };
        bool allGood = true;
        foreach (string path in files)
        {
            bool found = File.Exists(path);
            if (!found) allGood = false;
            message.AppendLine((found ? "OK    " : "BELUM ADA    ") + path);
        }
        message.AppendLine();
        message.AppendLine("Hasil scene yang sudah dibuat:");
        message.AppendLine((File.Exists(Scene2) ? "ADA    " : "BELUM DIBUAT    ") + Scene2);
        message.AppendLine((File.Exists(Scene3) ? "ADA    " : "BELUM DIBUAT    ") + Scene3);
        Debug.Log("[VR-SURAT] CEK INSTALASI:\n" + message);
        if (!allGood)
        {
            EditorUtility.DisplayDialog("Ada file yang belum di lokasi benar", message +
                "\nPasang paket ini ke folder utama proyek dengan menggunakan PASANG_SCENE_2_3.bat.", "OK");
            return false;
        }
        if (showSuccess) EditorUtility.DisplayDialog("Berkas add-on lengkap", message +
            "\nJika scene belum dibuat, pilih VR-SURAT > 09.", "OK");
        return true;
    }
}
#endif
