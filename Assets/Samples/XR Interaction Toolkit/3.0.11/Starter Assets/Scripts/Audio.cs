
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VRSuratBackgroundMusic : MonoBehaviour
{
    private static VRSuratBackgroundMusic instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
