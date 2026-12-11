
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class VRSuratScene4Interactable : MonoBehaviour
{
    public enum TargetType
    {
        Document, Category, BackToLevel, Retry, BackToHome
    }

    public TargetType type = TargetType.Document;
    public int categoryId;
    public VRSuratScene4Controller controller;

    private Vector3 startScale;
    private XRSimpleInteractable xr;

    private void Awake()
    {
        startScale = transform.localScale;
    }

    private void OnEnable()
    {
        xr = GetComponent<XRSimpleInteractable>();

        if (xr != null)
        {
            xr.hoverEntered.AddListener(OnXRHover);
            xr.selectEntered.AddListener(OnXRSelect);
        }
    }

    private void OnXRHover(HoverEnterEventArgs args)
    {
        Debug.Log("[XR TEST] HOVER: " + name);
    }

    private void OnXRSelect(SelectEnterEventArgs args)
    {
        Debug.Log("[XR TEST] SELECT: " + name);
    }

    public void CaptureScale()
    {
        startScale = transform.localScale;
    }

    public void Highlight(bool on)
    {
        if (startScale == Vector3.zero)
            startScale = transform.localScale;

        transform.localScale = startScale * (on ? 1.035f : 1f);
    }

    private void OnDisable()
    {
        if (xr != null)
        {
            xr.hoverEntered.RemoveListener(OnXRHover);
            xr.selectEntered.RemoveListener(OnXRSelect);
        }

        if (startScale != Vector3.zero)
            transform.localScale = startScale;
    }

    public void Press()
    {
        Debug.Log("[XR TEST] PRESS: " + name);

        if (controller == null)
        {
            Debug.LogWarning(
                "[XR TEST] Controller belum terpasang: " + name
            );
            return;
        }

        if (isActiveAndEnabled && gameObject.activeInHierarchy)
            controller.Press(this);
    }
}
