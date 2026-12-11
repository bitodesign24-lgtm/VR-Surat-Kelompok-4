using UnityEngine;

/// <summary>3D clickable answer/navigation target. Works with mouse and XR Select bridge.</summary>
[DisallowMultipleComponent]
public sealed class VRSuratQuizButton : MonoBehaviour
{
    public enum Command { Answer, RetryQuiz, MenuUtama, GameOver, HasilSesi }
    public Command command;
    [Range(0, 3)] public int answerIndex;
    public VRSuratQuizController controller;
    public MeshRenderer panelRenderer;
    public TextMesh textLabel;
    public Material normalMaterial;
    public Material hoverMaterial;
    public Material correctMaterial;
    public Material wrongMaterial;
    private bool answered;
    private bool hovered;

    public void SetLabel(string value)
    {
        if (textLabel != null) textLabel.text = value;
    }

    public void SetHover(bool on)
    {
        if (answered) return;
        hovered = on;
        Apply(on ? hoverMaterial : normalMaterial);
    }

    public void MarkResult(bool correct)
    {
        answered = true;
        Apply(correct ? correctMaterial : wrongMaterial);
    }

    public void ResetView()
    {
        answered = false;
        hovered = false;
        Apply(normalMaterial);
    }

    private void Apply(Material material)
    {
        if (panelRenderer != null && material != null) panelRenderer.sharedMaterial = material;
    }

    public void Press()
    {
        if (controller != null) controller.Run(command, answerIndex);
    }
}
