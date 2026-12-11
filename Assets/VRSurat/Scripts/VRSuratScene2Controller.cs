using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Scene02_PilihGame: pilih mode, simpan pilihan, dan kembali ke Scene 1.
/// UI menggunakan Mesh Quad + BoxCollider supaya bisa diedit di Scene Mode.
/// Input mouse disediakan untuk pengujian desktop, tanpa dependensi XRI.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene2Controller : MonoBehaviour
{
    [Header("Objek Scene 2 - terlihat di Hierarchy")]
    public GameObject panelPilihMode;
    public GameObject panelInfoSorter;
    public GameObject panelInfoPuzzle;

    [Header("Input Desktop")]
    public Camera playerCamera;
    [Min(1f)] public float clickDistance = 20f;

    private VRSuratScene2Button hover;
    private bool showingDetails;

    public enum Action { PilihSorter, PilihPuzzle, KembaliMenuUtama, KembaliPilihMode }

    private void Awake() { ShowChoices(); }

    private void Update()
    {
        bool click = false;
        bool escape = false;
        Ray ray = default(Ray);
        if (playerCamera != null)
            ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

#if ENABLE_LEGACY_INPUT_MANAGER
        click = Input.GetMouseButtonDown(0);
        escape = Input.GetKeyDown(KeyCode.Escape);
        if (playerCamera != null) ray = playerCamera.ScreenPointToRay(Input.mousePosition);
#endif

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            click |= Mouse.current.leftButton.wasPressedThisFrame;
            if (playerCamera != null)
                ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        }
        if (Keyboard.current != null)
            escape |= Keyboard.current.escapeKey.wasPressedThisFrame;
#endif

        if (escape)
        {
            if (showingDetails) ShowChoices();
            else GoHome();
        }
        if (playerCamera == null) return;

        VRSuratScene2Button current = HitButton(ray);
        if (current != hover)
        {
            if (hover != null) hover.SetHover(false);
            hover = current;
            if (hover != null) hover.SetHover(true);
        }
        if (click && current != null) current.Press();
    }

    private VRSuratScene2Button HitButton(Ray ray)
    {
        RaycastHit[] hits = Physics.RaycastAll(ray, clickDistance, ~0, QueryTriggerInteraction.Ignore);
        VRSuratScene2Button target = null;
        float nearest = clickDistance;
        foreach (RaycastHit hit in hits)
        {
            VRSuratScene2Button candidate = hit.collider.GetComponent<VRSuratScene2Button>();
            if (candidate == null || !candidate.isActiveAndEnabled || !candidate.gameObject.activeInHierarchy)
                continue;
            if (hit.distance >= nearest) continue;
            nearest = hit.distance;
            target = candidate;
        }
        return target;
    }

    public void Run(Action action)
    {
        switch (action)
        {
            case Action.PilihSorter:
                PlayerPrefs.SetString("VRSurat_SelectedMode", "Sorter");
                PlayerPrefs.Save();
                ShowDetails(true);
                Debug.Log("[VR-SURAT] Mode SORTER dipilih. Siap diteruskan ke Scene 3.");
                break;
            case Action.PilihPuzzle:
                PlayerPrefs.SetString("VRSurat_SelectedMode", "Puzzle");
                PlayerPrefs.Save();
                ShowDetails(false);
                Debug.Log("[VR-SURAT] Mode PUZZLE dipilih. Siap diteruskan ke Scene 3.");
                break;
            case Action.KembaliMenuUtama: GoHome(); break;
            case Action.KembaliPilihMode: ShowChoices(); break;
        }
    }

    private void ShowDetails(bool sorter)
    {
        showingDetails = true;
        if (panelPilihMode != null) panelPilihMode.SetActive(false);
        if (panelInfoSorter != null) panelInfoSorter.SetActive(sorter);
        if (panelInfoPuzzle != null) panelInfoPuzzle.SetActive(!sorter);
    }

    private void ShowChoices()
    {
        showingDetails = false;
        if (panelPilihMode != null) panelPilihMode.SetActive(true);
        if (panelInfoSorter != null) panelInfoSorter.SetActive(false);
        if (panelInfoPuzzle != null) panelInfoPuzzle.SetActive(false);
        hover = null;
    }

    private void GoHome()
    {
        if (Application.CanStreamedLevelBeLoaded("Scene01_MainMenu"))
            SceneManager.LoadScene("Scene01_MainMenu");
        else Debug.LogError("[VR-SURAT] Scene01_MainMenu tidak ada di Build Profiles/Scene List. Jalankan menu VR-SURAT > 04 untuk memasangnya.");
    }
}
