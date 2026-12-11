using UnityEngine;

/// <summary>A physical (raycastable) button in the 3D VR-SURAT main menu.</summary>
[DisallowMultipleComponent]
public class VRSuratMenuTarget : MonoBehaviour
{
    public VRSuratMenuController controller;
    public VRSuratMenuController.MenuCommand command;
    private Vector3 normalSize;
    private bool hovering;

    private void Awake() { normalSize = transform.localScale; }

    public void SetHovered(bool value)
    {
        hovering = value;
    }

    private void Update()
    {
        if (normalSize == Vector3.zero) normalSize = transform.localScale;
        Vector3 target = hovering ? normalSize * 1.085f : normalSize;
        transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * 15f);
    }

    public void Press()
    {
        if (controller != null && gameObject.activeInHierarchy)
            controller.Activate(command);
    }
}
