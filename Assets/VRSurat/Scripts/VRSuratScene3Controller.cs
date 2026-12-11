using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Scene 3 - Pilih Level. Data persisten:
/// VRSurat_SelectedMode (Sorter/Puzzle) berasal dari Scene 2.
/// VRSurat_SelectedLevel (Mudah/Sedang/Sulit), VRSurat_CategoryCount (3/5/8),
/// VRSurat_LetterCount (5/7/10) disimpan untuk scene gameplay berikutnya.
/// Tanpa XR Toolkit: mouse untuk preview PC, tombol Press() bisa dihubungkan XR nantinya.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene3Controller : MonoBehaviour
{
    public enum Action
    {
        PilihMudah, PilihSedang, PilihSulit,
        KembaliPilihGame, KembaliPilihLevel, MulaiLevel
    }

    [Header("Panel Scene 3 yang dapat diedit di Hierarchy")]
    public GameObject panelPilihLevel;
    public GameObject panelRingkasan;
    public GameObject panelBelumTersedia;
    public GameObject gambarMudah;
    public GameObject gambarSedang;
    public GameObject gambarSulit;
    public GameObject labelModeSorter;
    public GameObject labelModePuzzle;

    [Header("Kamera Desktop / Input")]
    public Camera playerCamera;
    [Min(1f)] public float clickDistance = 20f;

    private VRSuratScene3Button hover;
    private string selectedLevel = "";

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        string mode = PlayerPrefs.GetString("VRSurat_SelectedMode", "Sorter");
        if (labelModeSorter != null) labelModeSorter.SetActive(mode != "Puzzle");
        if (labelModePuzzle != null) labelModePuzzle.SetActive(mode == "Puzzle");
        ShowLevelOptions();
    }

    private void Update()
    {
        if (playerCamera == null) return;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool clicked = false;
        bool esc = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        clicked = Input.GetMouseButtonDown(0);
        esc = Input.GetKeyDown(KeyCode.Escape);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            clicked |= Mouse.current.leftButton.wasPressedThisFrame;
        }
        if (Keyboard.current != null)
            esc |= Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
        if (esc)
        {
            if ((panelRingkasan != null && panelRingkasan.activeSelf) ||
                (panelBelumTersedia != null && panelBelumTersedia.activeSelf))
                ShowLevelOptions();
            else
                GoScene2();
            return;
        }

        VRSuratScene3Button target = RayButton(ray);
        if (target != hover)
        {
            if (hover != null) hover.SetHover(false);
            hover = target;
            if (hover != null) hover.SetHover(true);
        }
        if (clicked && target != null) target.Press();
    }

    private VRSuratScene3Button RayButton(Ray ray)
    {
        VRSuratScene3Button closestButton = null;
        float nearest = clickDistance;
        RaycastHit[] hits = Physics.RaycastAll(ray, clickDistance, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            VRSuratScene3Button candidate = hit.collider.GetComponent<VRSuratScene3Button>();
            if (candidate == null || !candidate.isActiveAndEnabled || !candidate.gameObject.activeInHierarchy)
                continue;
            if (hit.distance >= nearest) continue;
            closestButton = candidate;
            nearest = hit.distance;
        }
        return closestButton;
    }

    public void Run(Action action)
    {
        switch (action)
        {
            case Action.PilihMudah: ChooseLevel("Mudah", 3, 5); break;
            case Action.PilihSedang: ChooseLevel("Sedang", 5, 7); break;
            case Action.PilihSulit: ChooseLevel("Sulit", 8, 10); break;
            case Action.KembaliPilihGame: GoScene2(); break;
            case Action.KembaliPilihLevel: ShowLevelOptions(); break;
            case Action.MulaiLevel: StartChosenGame(); break;
        }
    }

    private void ChooseLevel(string level, int categories, int letters)
    {
        selectedLevel = level;
        PlayerPrefs.SetString("VRSurat_SelectedLevel", level);
        PlayerPrefs.SetInt("VRSurat_CategoryCount", categories);
        PlayerPrefs.SetInt("VRSurat_LetterCount", letters);
        PlayerPrefs.Save();
        if (panelPilihLevel != null) panelPilihLevel.SetActive(false);
        if (panelRingkasan != null) panelRingkasan.SetActive(true);
        if (panelBelumTersedia != null) panelBelumTersedia.SetActive(false);
        if (gambarMudah != null) gambarMudah.SetActive(level == "Mudah");
        if (gambarSedang != null) gambarSedang.SetActive(level == "Sedang");
        if (gambarSulit != null) gambarSulit.SetActive(level == "Sulit");
        hover = null;
        Debug.Log("[VR-SURAT Scene 3] Mode=" + PlayerPrefs.GetString("VRSurat_SelectedMode", "Sorter") +
            ", Level=" + level + ", Kategori=" + categories + ", Surat=" + letters);
    }

    private void ShowLevelOptions()
    {
        if (panelPilihLevel != null) panelPilihLevel.SetActive(true);
        if (panelRingkasan != null) panelRingkasan.SetActive(false);
        if (panelBelumTersedia != null) panelBelumTersedia.SetActive(false);
        hover = null;
    }

    private void StartChosenGame()
    {
        if (string.IsNullOrEmpty(selectedLevel))
        {
            ShowLevelOptions();
            return;
        }
        string mode = PlayerPrefs.GetString("VRSurat_SelectedMode", "Sorter");
        string nextScene = (mode == "Puzzle") ? "Scene08_Puzzle_Ruangan" : "Scene04_AnalisisSurat";
        if (Application.CanStreamedLevelBeLoaded(nextScene))
        {
            if (mode == "Puzzle")
            {
                int difficulty = selectedLevel == "Sulit" ? 2 : selectedLevel == "Sedang" ? 1 : 0;
                PlayerPrefs.SetInt("VRSurat.Puzzle.Difficulty", difficulty);
                PlayerPrefs.Save();
            }
            SceneManager.LoadScene(nextScene);
        }
        else
        {
            if (panelRingkasan != null) panelRingkasan.SetActive(false);
            if (panelBelumTersedia != null) panelBelumTersedia.SetActive(true);
            hover = null;
            Debug.Log("[VR-SURAT Scene 3] Level tersimpan. " + nextScene + " belum tersedia. Scene 1-3 tetap dapat dimainkan.");
        }
    }

    private void GoScene2()
    {
        if (Application.CanStreamedLevelBeLoaded("Scene02_PilihGame"))
            SceneManager.LoadScene("Scene02_PilihGame");
        else
            Debug.LogError("[VR-SURAT Scene 3] Scene02_PilihGame belum didaftarkan di File > Build Profiles > Scene List.");
    }
}
