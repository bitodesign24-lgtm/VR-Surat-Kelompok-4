using UnityEngine;

/// <summary>Tombol Quad 3D yang bisa diklik mouse; Press() tersedia untuk XR nanti.</summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene3Button : MonoBehaviour
{
    public VRSuratScene3Controller controller;
    public VRSuratScene3Controller.Action action;
    private bool hovering;
    private Vector3 originalScale;

    private void Awake() { originalScale = transform.localScale; }
    private void OnDisable()
    {
        hovering = false;
        if (originalScale != Vector3.zero) transform.localScale = originalScale;
    }
    private void Update()
    {
        if (originalScale == Vector3.zero) originalScale = transform.localScale;
        Vector3 wanted = originalScale * (hovering ? 1.045f : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, wanted, Time.unscaledDeltaTime * 11f);
    }
    public void SetHover(bool value) { hovering = value; }
    public void Press()
    {
        if (controller != null && isActiveAndEnabled && gameObject.activeInHierarchy)
            controller.Run(action);
    }
}
