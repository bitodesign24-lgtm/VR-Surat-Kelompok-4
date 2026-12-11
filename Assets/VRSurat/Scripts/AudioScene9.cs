
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VRSuratQuizAudio : MonoBehaviour
{
    public static VRSuratQuizAudio Instance { get; private set; }

    [Header("AUDIO KUIS")]
    public AudioClip suaraKlik;
    public AudioClip suaraBenar;
    public AudioClip suaraSalah;

    [Range(0f, 1f)]
    public float volume = 0.8f;

    private AudioSource audioSource;

    private void Awake()
    {
        Instance = this;

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    public void PutarKlik()
    {
        Putar(suaraKlik);
    }

    public void PutarBenar()
    {
        Putar(suaraBenar);
    }

    public void PutarSalah()
    {
        Putar(suaraSalah);
    }

    private void Putar(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
