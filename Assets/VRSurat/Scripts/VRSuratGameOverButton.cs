
using UnityEngine;

/// <summary>
/// Tombol 3D Game Over yang dapat diklik
/// menggunakan mouse maupun XR Controller.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratGameOverButton : MonoBehaviour
{
    public enum Action
    {
        Quiz,
        Home,
        Retry
    }

    public VRSuratGameOverController controller;
    public Action action;

    private Vector3 baseScale;
    private bool saved;
    private bool hover;

    private void Awake()
    {
        baseScale = transform.localScale;
        saved = true;
    }

    public void SetHover(bool state)
    {
        if (!saved)
        {
            baseScale = transform.localScale;
            saved = true;
        }

        if (hover == state)
            return;

        hover = state;

        transform.localScale = baseScale *
            (state ? 1.045f : 1f);
    }

    public void Press()
    {
        Debug.Log(
            "[XR GAME OVER] PRESS: " +
            gameObject.name +
            " | Action: " + action
        );

        if (controller == null)
        {
            Debug.LogError(
                "[XR GAME OVER] Controller masih NULL!"
            );
            return;
        }

        Debug.Log(
            "[XR GAME OVER] Menjalankan: " + action
        );

        controller.Run(action);
    }
}
