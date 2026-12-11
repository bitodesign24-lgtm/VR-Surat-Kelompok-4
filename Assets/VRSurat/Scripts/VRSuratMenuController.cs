using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Scene 1 menu: works immediately in Unity 6 without XR packages.
/// Editable 3D buttons are raycast from the Main Camera using the desktop mouse.
/// A real XRI/XR Origin controller can be integrated after OpenXR is installed.
/// </summary>
[DisallowMultipleComponent]
public class VRSuratMenuController : MonoBehaviour
{
    public enum MenuCommand
    {
        Start, Settings, Help, Back, Sorter, Puzzle, ToggleAudio, Exit
    }

    [Header("Panel di Hierarchy - bisa dibuka dan diedit tanpa Play")]
    public GameObject homePanel;
    public GameObject overlays;
    public GameObject selectGamePanel;
    public GameObject settingsPanel;
    public GameObject helpPanel;
    public GameObject comingSoonPanel;
    public GameObject audioOnButton;
    public GameObject audioOffButton;

    [Header("Input desktop untuk pengujian tombol")]
    public Camera playerCamera;
    public Transform xrRig; // Reserved for future XR Origin integration
    public float maxRayDistance = 15f;
    public bool showControllerLasers = false; // Reserved for the XR stage

    private VRSuratMenuTarget currentHover;
    private bool audioEnabled = true;

    private void Awake()
    {
        OpenHome();
        AudioListener.volume = audioEnabled ? 1f : 0f;
    }

    private void Update()
    {
        if (playerCamera == null) return;

        // Ray from the center lets a user inspect the menu even without an input device.
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool click = false;
        bool escape = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        click = Input.GetMouseButtonDown(0);
        escape = Input.GetKeyDown(KeyCode.Escape);
#endif

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            click = click || Mouse.current.leftButton.wasPressedThisFrame;
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            escape = true;
#endif

        if (escape) OpenHome();
        VRSuratMenuTarget hovered = HitMenu(ray);
        if (hovered != currentHover)
        {
            if (currentHover != null) currentHover.SetHovered(false);
            currentHover = hovered;
            if (currentHover != null) currentHover.SetHovered(true);
        }

        if (click && hovered != null) hovered.Press();
    }

    private VRSuratMenuTarget HitMenu(Ray ray)
    {
        VRSuratMenuTarget nearest = null;
        float closest = maxRayDistance;
        RaycastHit[] hits = Physics.RaycastAll(ray, maxRayDistance, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            VRSuratMenuTarget candidate = hit.collider.GetComponent<VRSuratMenuTarget>();
            if (candidate != null && candidate.isActiveAndEnabled && hit.distance < closest)
            {
                closest = hit.distance;
                nearest = candidate;
            }
        }
        return nearest;
    }

    public void Activate(MenuCommand command)
    {
        switch (command)
        {
            case MenuCommand.Start:
                // Scene 2 adalah scene terpisah. Fallback ke panel lama jika belum dipasang.
                if (Application.CanStreamedLevelBeLoaded("Scene02_PilihGame"))
                    SceneManager.LoadScene("Scene02_PilihGame");
                else
                    OpenOverlay(selectGamePanel);
                break;
            case MenuCommand.Settings: OpenOverlay(settingsPanel); break;
            case MenuCommand.Help: OpenOverlay(helpPanel); break;
            case MenuCommand.Back: OpenHome(); break;
            case MenuCommand.Sorter:
            case MenuCommand.Puzzle:
                // Later scenes are not yet part of this Scene 1 project.
                OpenOverlay(comingSoonPanel);
                break;
            case MenuCommand.ToggleAudio:
                audioEnabled = !audioEnabled;
                AudioListener.volume = audioEnabled ? 1f : 0f;
                RefreshAudioButtons();
                break;
            case MenuCommand.Exit:
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                break;
        }
    }

    public void OpenHome()
    {
        if (homePanel != null) homePanel.SetActive(true);
        if (overlays != null) overlays.SetActive(false);
    }

    private void OpenOverlay(GameObject panel)
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (overlays == null) return;
        overlays.SetActive(true);
        if (selectGamePanel != null) selectGamePanel.SetActive(panel == selectGamePanel);
        if (settingsPanel != null) settingsPanel.SetActive(panel == settingsPanel);
        if (helpPanel != null) helpPanel.SetActive(panel == helpPanel);
        if (comingSoonPanel != null) comingSoonPanel.SetActive(panel == comingSoonPanel);
        RefreshAudioButtons();
    }

    private void RefreshAudioButtons()
    {
        if (audioOnButton != null) audioOnButton.SetActive(audioEnabled);
        if (audioOffButton != null) audioOffButton.SetActive(!audioEnabled);
    }
}
