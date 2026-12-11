using UnityEngine;

/// <summary>
/// Tombol 3D Scene 2. Press() bersifat publik agar kelak bisa dipanggil
/// dari XR Simple Interactable Select Entered tanpa mengubah Scene 2.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene2Button : MonoBehaviour
{
    public VRSuratScene2Controller controller;
    public VRSuratScene2Controller.Action action;

    private bool isHovered;
    private Vector3 baseScale;

    private void Awake() { baseScale = transform.localScale; }

    private void OnDisable() { isHovered = false; }

    private void Update()
    {
        if (baseScale == Vector3.zero) baseScale = transform.localScale;
        Vector3 target = baseScale * (isHovered ? 1.055f : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * 13f);
    }

    public void SetHover(bool value) { isHovered = value; }

    public void Press()
    {
        if (controller != null && isActiveAndEnabled && gameObject.activeInHierarchy)
            controller.Run(action);
    }
}
