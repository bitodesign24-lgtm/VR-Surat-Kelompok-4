using UnityEngine;

/// <summary>
/// Scene 1's camera works as a normal camera in the Unity 6 editor.
/// This component is intentionally XR-package-free to prevent CS1069
/// when the developer has not installed Unity's XR modules.
/// Later, replace this camera rig with XR Origin from XR Interaction Toolkit.
/// </summary>
[DisallowMultipleComponent]
public class VRSuratHeadTracking : MonoBehaviour
{
    // Desktop preview: intentionally empty.
}
