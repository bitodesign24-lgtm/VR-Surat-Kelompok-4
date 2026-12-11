using UnityEngine;

/// <summary>Small, optional ambient motion for an office desk lamp.</summary>
public class VRSuratDeskGlow : MonoBehaviour
{
    public float intensity = 1.3f;
    public float range = 3f;
    private Light glow;
    private void Awake()
    {
        glow = GetComponent<Light>();
        if (glow != null) glow.range = range;
    }
    private void Update()
    {
        if (glow != null) glow.intensity = intensity + 0.045f * Mathf.Sin(Time.time * 1.5f);
    }
}
