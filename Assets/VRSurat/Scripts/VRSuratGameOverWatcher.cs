using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Penghubung NON-DESTRUKTIF ke controller Scene 4 / Scene 8 yang sudah ada.
/// Tidak mengganti script gameplay pengguna, hanya membaca hitungan kesalahan.
/// Memakai nama field controller versi VR-SURAT yang sebelumnya dibuat.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratGameOverWatcher : MonoBehaviour
{
    public enum GameMode { Sorter, Puzzle }
    public GameMode mode = GameMode.Sorter;
    public MonoBehaviour gameplayController;
    [Min(1)] public int maxMistakes = 3;
    public bool showRemainingChances = true;

    private int seenMistakes;
    private bool reportedMissing;
    private bool gameOver;
    private GUIStyle labelStyle;

    private void Start()
    {
        if (gameplayController == null)
        {
            string scriptName = mode == GameMode.Puzzle ? "VRSuratPuzzleController" : "VRSuratScene4Controller";
            foreach (MonoBehaviour b in GetComponentsInChildren<MonoBehaviour>(true))
                if (b != null && b.GetType().Name == scriptName) { gameplayController = b; break; }
        }
        seenMistakes = GetInt("totalWrong", "mistakeCount");
    }

    private int GetInt(string sorterField, string puzzleField)
    {
        object value = GetField(mode == GameMode.Sorter ? sorterField : puzzleField);
        return value is int ? (int)value : 0;
    }
    private object GetField(string name)
    {
        if (gameplayController == null) return null;
        FieldInfo field = gameplayController.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return field == null ? null : field.GetValue(gameplayController);
    }

    private void Update()
    {
        if (gameOver) return;
        if (gameplayController == null)
        {
            if (!reportedMissing)
            {
                Debug.LogWarning("[VR-SURAT Scene7] Gameplay controller belum terhubung. Periksa komponen Watcher pada UI Scene 4/8.");
                reportedMissing = true;
            }
            return;
        }
        object finished = GetField(mode == GameMode.Sorter ? "completed" : "sessionFinished");
        if (finished is bool && (bool)finished) { enabled = false; return; }
        int mistakes = Mathf.Max(0, GetInt("totalWrong", "mistakeCount"));
        seenMistakes = mistakes;
        if (mistakes < maxMistakes) return;
        if (!Application.CanStreamedLevelBeLoaded("Scene07_GameOver"))
        {
            if (!reportedMissing)
            {
                Debug.LogWarning("[VR-SURAT Scene7] Scene07_GameOver belum masuk Build Profiles > Scene List.");
                reportedMissing = true;
            }
            return;
        }
        gameOver = true;
        int correct = mode == GameMode.Sorter ? GetInt("totalCorrect", "placedCount") : GetInt("totalCorrect", "placedCount");
        int score = mode == GameMode.Sorter ? correct * 10 : GetInt("totalCorrect", "score");
        object startObj = GetField(mode == GameMode.Sorter ? "startTime" : "sessionStart");
        float since = startObj is float ? Mathf.Max(0f, Time.time - (float)startObj) : 0f;
        PlayerPrefs.SetInt("VRSurat_GO_Valid", 1);
        PlayerPrefs.SetString("VRSurat_GO_Mode", mode.ToString());
        PlayerPrefs.SetString("VRSurat_GO_Level", PlayerPrefs.GetString("VRSurat_SelectedLevel", "Mudah"));
        PlayerPrefs.SetInt("VRSurat_GO_Score", score);
        PlayerPrefs.SetInt("VRSurat_GO_Correct", correct);
        PlayerPrefs.SetInt("VRSurat_GO_Wrong", mistakes);
        PlayerPrefs.SetFloat("VRSurat_GO_Seconds", since);
        PlayerPrefs.Save();
        Debug.Log("[VR-SURAT Scene7] Batas kesalahan tercapai. " + mistakes + "/" + maxMistakes + ". Membuka Scene07_GameOver.");
        SceneManager.LoadScene("Scene07_GameOver");
    }

    private void OnGUI()
    {
        if (!showRemainingChances || gameOver || !Application.isPlaying) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.box);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.fontSize = 17;
            labelStyle.normal.textColor = Color.white;
        }
        GUI.Box(new Rect(Screen.width - 215f, 14f, 195f, 36f),
                "KESEMPATAN " + Mathf.Max(0, maxMistakes - seenMistakes) + "/" + maxMistakes, labelStyle);
    }
}
