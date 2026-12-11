
using UnityEngine;

public class VRSuratPopupAudioTrigger : MonoBehaviour
{
    [Header("AUDIO MANAGER")]
    public VRSuratScene4FeedbackAudio audioManager;

    [Header("JENIS POPUP")]
    public bool jawabanBenar;

    private void OnEnable()
    {
        if (audioManager == null)
        {
            Debug.LogWarning("Audio Manager belum diisi!");
            return;
        }

        if (jawabanBenar)
        {
            audioManager.PutarBenar();
        }
        else
        {
            audioManager.PutarSalah();
        }
    }
}
