
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controller Scene 7 Game Over.
/// Mengatur skor, tombol Mulai Kuis,
/// Menu Utama, dan Ulangi Level.
/// Mendukung mouse dan XR Controller.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratGameOverController : MonoBehaviour
{
    public Camera playerCamera;
    public TextMesh scoreText;
    public TextMesh detailText;
    public TextMesh infoText;

    [Min(1f)]
    public float maxClickDistance = 24f;

    private VRSuratGameOverButton hovered;
    private string previousGame;
    private bool hasSavedResults;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        hasSavedResults =
            PlayerPrefs.GetInt("VRSurat_GO_Valid", 0) == 1;

        previousGame = PlayerPrefs.GetString(
            "VRSurat_GO_Mode",
            PlayerPrefs.GetString(
                "VRSurat_SelectedMode", "Sorter"
            )
        );

        int score = hasSavedResults
            ? PlayerPrefs.GetInt("VRSurat_GO_Score", 0)
            : 0;

        int correct = hasSavedResults
            ? PlayerPrefs.GetInt("VRSurat_GO_Correct", 0)
            : 0;

        int wrong = hasSavedResults
            ? PlayerPrefs.GetInt("VRSurat_GO_Wrong", 0)
            : 0;

        float seconds = hasSavedResults
            ? PlayerPrefs.GetFloat("VRSurat_GO_Seconds", 0f)
            : 0f;

        string level = PlayerPrefs.GetString(
            "VRSurat_GO_Level",
            PlayerPrefs.GetString(
                "VRSurat_SelectedLevel", "Mudah"
            )
        );

        if (scoreText != null)
        {
            scoreText.text = "Skor Anda: " + score;
        }

        if (detailText != null)
        {
            detailText.text =
                "Mode " + previousGame +
                "  |  " + level +
                "  |  Benar " + correct +
                "  |  Salah " + wrong +
                "  |  Waktu " +
                ((int)seconds / 60).ToString("00") +
                ":" +
                ((int)seconds % 60).ToString("00");
        }

        if (infoText != null)
        {
            infoText.text = hasSavedResults
                ? "Kesempatan bermain sudah habis."
                : "Pratinjau Scene 7 (belum ada hasil permainan).";
        }
    }

    private void Update()
    {
        if (playerCamera == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        bool clicked = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        ray = playerCamera.ScreenPointToRay(
            Input.mousePosition
        );

        clicked = Input.GetMouseButtonDown(0);
#endif

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            ray = playerCamera.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );

            clicked |=
                Mouse.current.leftButton.wasPressedThisFrame;
        }
#endif

        VRSuratGameOverButton button = null;
        float nearest = maxClickDistance;

        foreach (RaycastHit hit in Physics.RaycastAll(
            ray,
            maxClickDistance,
            ~0,
            QueryTriggerInteraction.Ignore
        ))
        {
            VRSuratGameOverButton b =
                hit.collider.GetComponent<VRSuratGameOverButton>();

            if (b == null ||
                !b.isActiveAndEnabled ||
                !b.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                button = b;
            }
        }

        if (button != hovered)
        {
            if (hovered != null)
                hovered.SetHover(false);

            hovered = button;

            if (hovered != null)
                hovered.SetHover(true);
        }

        if (clicked && button != null)
        {
            button.Press();
        }
    }

    public void Run(VRSuratGameOverButton.Action action)
    {
        Debug.Log(
            "[VR-SURAT Scene 7] Action: " + action
        );

        switch (action)
        {
            case VRSuratGameOverButton.Action.Quiz:

                Debug.Log(
                    "[VR-SURAT Scene 7] Membuka Scene 9 Kuis..."
                );

                // Nama scene sesuai Build Profiles.
                Load("Scene09_Quiz_Baru");
                break;

            case VRSuratGameOverButton.Action.Home:

                Debug.Log(
                    "[VR-SURAT Scene 7] Kembali ke Menu Utama."
                );

                Load("Scene01_MainMenu");
                break;

            case VRSuratGameOverButton.Action.Retry:

                Debug.Log(
                    "[VR-SURAT Scene 7] Mengulangi level."
                );

                PlayerPrefs.SetInt(
                    "VRSurat_GO_Valid", 0
                );

                PlayerPrefs.Save();

                Load(
                    previousGame == "Puzzle"
                        ? "Scene08_Puzzle"
                        : "Scene04_AnalisisSurat"
                );

                break;
        }
    }

    private void Load(string scene)
    {
        if (Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.Log(
                "[VR-SURAT] Berhasil menemukan scene: " + scene
            );

            SceneManager.LoadScene(scene);
        }
        else
        {
            Debug.LogError(
                "[VR-SURAT] Scene tidak ditemukan: " + scene
            );

            if (infoText != null)
            {
                infoText.text =
                    "Scene " + scene +
                    " belum ada di Scene List!";
            }
        }
    }
}
