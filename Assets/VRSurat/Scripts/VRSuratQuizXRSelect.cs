using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Bridge from XR Interaction Toolkit 3.x Select Entered to 3D quiz buttons.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class VRSuratQuizXRSelect : MonoBehaviour
{
    private XRSimpleInteractable target;
    private VRSuratQuizButton button;

    private void Awake()
    {
        target = GetComponent<XRSimpleInteractable>();
        button = GetComponent<VRSuratQuizButton>();
    }
    private void OnEnable()
    {
        if (target == null) target = GetComponent<XRSimpleInteractable>();
        if (target != null) target.selectEntered.AddListener(Selected);
    }
    private void OnDisable()
    {
        if (target != null) target.selectEntered.RemoveListener(Selected);
    }
    private void Selected(SelectEnterEventArgs args)
    {
        if (button == null) button = GetComponent<VRSuratQuizButton>();
        if (button != null) button.Press();
    }
}
