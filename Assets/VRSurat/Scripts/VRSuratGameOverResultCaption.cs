using UnityEngine;

/// <summary>Perbaiki pesan Game Over ketika pemain menyelesaikan seluruh surat.</summary>
[DisallowMultipleComponent]
public sealed class VRSuratGameOverResultCaption : MonoBehaviour
{
    private void Start()
    {
        if (PlayerPrefs.GetInt("VRSurat_GO_Valid", 0) != 1 ||
            PlayerPrefs.GetString("VRSurat_GO_Reason", "") != "Completed") return;

        VRSuratGameOverController gameOver = GetComponent<VRSuratGameOverController>();
        if (gameOver != null && gameOver.infoText != null)
            gameOver.infoText.text = "Semua surat berhasil dikelompokkan!";
    }
}
