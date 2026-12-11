
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VRSuratScene4FeedbackAudio : MonoBehaviour
{
    [Header("AUDIO SOURCE")]
    public AudioSource audioFeedback;

    [Header("SUARA JAWABAN")]
    public AudioClip suaraBenar;
    public AudioClip suaraSalah;

    private void Awake()
    {
        if (audioFeedback == null)
            audioFeedback = GetComponent<AudioSource>();

        audioFeedback.playOnAwake = false;
        audioFeedback.loop = false;
        audioFeedback.spatialBlend = 0f;
    }

    public void PutarBenar()
    {
        if (suaraBenar != null)
            audioFeedback.PlayOneShot(suaraBenar);
    }

    public void PutarSalah()
    {
        if (suaraSalah != null)
            audioFeedback.PlayOneShot(suaraSalah);
    }
}
