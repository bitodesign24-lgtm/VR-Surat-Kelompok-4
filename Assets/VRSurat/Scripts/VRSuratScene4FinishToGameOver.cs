using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Add-on non-destruktif: buka Scene 7 ketika semua surat di Scene 4 sudah benar.
/// Dipasang pada GameObject yang sama dengan VRSuratScene4Controller.
/// Tidak mengubah penilaian, XR, maupun objek surat/kategori.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene4FinishToGameOver : MonoBehaviour
{
    [Header("Scene 4")]
    public MonoBehaviour sorterController;

    [Header("Tujuan")]
    public string gameOverScene = "Scene07_GameOver";

    private FieldInfo completedField;
    private bool moved;
    private bool warningShown;

    private void Awake()
    {
        if (sorterController == null)
        {
            foreach (MonoBehaviour candidate in GetComponents<MonoBehaviour>())
            {
                if (candidate != null && candidate.GetType().Name == "VRSuratScene4Controller")
                {
                    sorterController = candidate;
                    break;
                }
            }
        }
        if (sorterController != null)
            completedField = sorterController.GetType().GetField("completed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        // Reset penanda untuk sesi baru; tidak menghapus data skor sebelumnya.
        PlayerPrefs.SetString("VRSurat_GO_Reason", "");
    }

    private void LateUpdate()
    {
        if (moved) return;
        if (sorterController == null || completedField == null)
        {
            if (!warningShown)
            {
                Debug.LogWarning("[VR-SURAT] Controller Scene 4 / field completed tidak ditemukan pada penghubung Scene 7.");
                warningShown = true;
            }
            return;
        }

        object completion = completedField.GetValue(sorterController);
        if (!(completion is bool) || !(bool)completion) return;

        if (!Application.CanStreamedLevelBeLoaded(gameOverScene))
        {
            if (!warningShown)
            {
                Debug.LogError("[VR-SURAT] Scene07_GameOver belum terdaftar pada File > Build Profiles > Scene List.");
                warningShown = true;
            }
            return;
        }

        // SaveResults() pada controller Scene 4 sudah dipanggil saat completed menjadi true.
        moved = true;
        int correct = PlayerPrefs.GetInt("VRSurat_S4_Correct", 0);
        int wrong = PlayerPrefs.GetInt("VRSurat_S4_Wrong", 0);
        int score = PlayerPrefs.GetInt("VRSurat_S4_Score", correct * 10);
        float seconds = PlayerPrefs.GetFloat("VRSurat_S4_Seconds", 0f);

        PlayerPrefs.SetInt("VRSurat_GO_Valid", 1);
        PlayerPrefs.SetString("VRSurat_GO_Reason", "Completed");
        PlayerPrefs.SetString("VRSurat_GO_Mode", "Sorter");
        PlayerPrefs.SetString("VRSurat_GO_Level", PlayerPrefs.GetString("VRSurat_SelectedLevel", "Mudah"));
        PlayerPrefs.SetInt("VRSurat_GO_Correct", correct);
        PlayerPrefs.SetInt("VRSurat_GO_Wrong", wrong);
        PlayerPrefs.SetInt("VRSurat_GO_Score", score);
        PlayerPrefs.SetFloat("VRSurat_GO_Seconds", seconds);
        PlayerPrefs.Save();

        Debug.Log("[VR-SURAT] Semua surat selesai. Skor " + score + ". Membuka " + gameOverScene);
        SceneManager.LoadScene(gameOverScene, LoadSceneMode.Single);
    }
}
