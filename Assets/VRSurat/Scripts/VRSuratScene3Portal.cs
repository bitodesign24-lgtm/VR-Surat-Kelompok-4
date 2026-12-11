using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Tombol 'Lanjut Pilih Level' pada panel info Scene 2.
/// Tidak perlu mengubah VRSuratScene2Controller atau membuat ulang Scene 2.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene3Portal : MonoBehaviour
{
    public Camera playerCamera;
    [Min(1f)] public float maxRayDistance = 18f;
    private bool hovering;
    private Vector3 originalScale;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        originalScale = transform.localScale;
    }
    private void OnDisable()
    {
        hovering = false;
        if (originalScale != Vector3.zero) transform.localScale = originalScale;
    }
    private void Update()
    {
        if (playerCamera == null) return;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        pressed = Input.GetMouseButtonDown(0);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            pressed |= Mouse.current.leftButton.wasPressedThisFrame;
        }
#endif
        bool isOver = false;
        RaycastHit[] hits = Physics.RaycastAll(ray, maxRayDistance, ~0, QueryTriggerInteraction.Ignore);
        float nearest = maxRayDistance;
        foreach (RaycastHit hit in hits)
        {
            if (hit.distance >= nearest) continue;
            if (hit.collider.GetComponent<VRSuratScene3Portal>() == this)
            {
                isOver = true;
                nearest = hit.distance;
            }
        }
        hovering = isOver;
        if (originalScale == Vector3.zero) originalScale = transform.localScale;
        transform.localScale = Vector3.Lerp(transform.localScale,
            originalScale * (hovering ? 1.04f : 1f), Time.unscaledDeltaTime * 12f);
        if (pressed && hovering) Press();
    }
    public void Press()
    {
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;
        if (Application.CanStreamedLevelBeLoaded("Scene03_PilihLevel"))
            SceneManager.LoadScene("Scene03_PilihLevel");
        else
            Debug.LogError("[VR-SURAT] Scene03_PilihLevel belum ada di Build Profiles > Scene List. Jalankan VR-SURAT > 06.");
    }
}
