using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// XR Interaction Toolkit 3.0.11. Menjembatani Select Entered pada tombol
/// dengan Press(), sehingga controller Meta Quest dapat memilih jawaban.
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
[DisallowMultipleComponent]
public sealed class VRSuratGameOverXRSelect : MonoBehaviour
{
    private XRSimpleInteractable interactable;
    private VRSuratGameOverButton button;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
        button = GetComponent<VRSuratGameOverButton>();
    }

    private void OnEnable()
    {
        if (interactable == null) interactable = GetComponent<XRSimpleInteractable>();
        if (interactable != null) interactable.selectEntered.AddListener(OnSelected);
    }
    private void OnDisable()
    {
        if (interactable != null) interactable.selectEntered.RemoveListener(OnSelected);
    }
    private void OnSelected(SelectEnterEventArgs args)
    {
        if (button == null) button = GetComponent<VRSuratGameOverButton>();
        if (button != null) button.Press();
    }
}
