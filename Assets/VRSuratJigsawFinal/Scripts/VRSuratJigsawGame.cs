using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Controller mandiri Scene 8 Jigsaw, 1 scene untuk 3 tingkat kesulitan.
[DisallowMultipleComponent]
public sealed class VRSuratJigsawGame : MonoBehaviour
{
    [Serializable] public sealed class LevelData
    {
        public string levelName;
        public int puzzleCount;
        public int decoyCount;
        public GameObject group;
        public VRSuratJigsawPieceUI[] allPieces;
        public Sprite boardGuide;
        public Sprite fullLetter;
    }

    public RectTransform dragSurface;
    public LevelData[] levels;
    public Image boardImage;
    public Image previewImage;
    public GameObject previewPanel;
    public GameObject winPanel;
    public Text titleText;
    public Text documentText;
    public Text countText;
    public Text scoreText;
    public Text mistakeText;
    public Text timeText;
    public Text messageText;
    public Text winTitle;
    public Text winDetails;
    public Image progressFill;
    public Button[] levelButtons;
    public Button nextLevelButton;
    public Text helpText;

    private VRSuratJigsawPieceUI selectedPiece;
    private int currentLevel = -1;
    private int placedCount;
    private int mistakes;
    private int score;
    private float startTime;
    private bool completed;

    private void Start()
    {
        string selected = PlayerPrefs.GetString("VRSurat_SelectedLevel", "Mudah");
        int index = selected.Equals("Sulit",StringComparison.OrdinalIgnoreCase) ? 2 :
                    selected.Equals("Sedang",StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        SetLevel(index);
    }

    private void Update()
    {
        if (currentLevel < 0 || levels == null || currentLevel >= levels.Length) return;
        int seconds = Mathf.Max(0,Mathf.FloorToInt(Time.time - startTime));
        if (timeText != null) timeText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        bool esc = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null) esc |= Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        esc |= Input.GetKeyDown(KeyCode.Escape);
#endif
        if (esc)
        {
            if (previewPanel != null && previewPanel.activeSelf) HidePreview();
            else if (winPanel != null && winPanel.activeSelf) winPanel.SetActive(false);
            else GoToLevelSelect();
        }
    }

    public void SetLevel(int index)
    {
        if (levels == null || index < 0 || index >= levels.Length) return;
        currentLevel = index;
        selectedPiece = null;
        placedCount = mistakes = score = 0;
        startTime = Time.time;
        completed = false;
        PlayerPrefs.SetString("VRSurat_SelectedMode","Puzzle");
        PlayerPrefs.SetString("VRSurat_SelectedLevel",levels[index].levelName);
        PlayerPrefs.Save();
        for (int i=0;i<levels.Length;i++)
        {
            if (levels[i].group != null) levels[i].group.SetActive(i == currentLevel);
            if (i == currentLevel && levels[i].allPieces != null)
                foreach (VRSuratJigsawPieceUI piece in levels[i].allPieces)
                    if (piece != null) piece.ResetPiece();
            if (levelButtons != null && i < levelButtons.Length && levelButtons[i] != null)
            {
                ColorBlock cb = levelButtons[i].colors;
                cb.normalColor = i == index ? new Color(.66f,.85f,1f) : Color.white;
                cb.selectedColor = cb.normalColor;
                levelButtons[i].colors = cb;
            }
        }
        if (boardImage != null) boardImage.sprite=levels[index].boardGuide;
        if (previewImage != null) previewImage.sprite=levels[index].fullLetter;
        if (previewPanel != null) previewPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (titleText != null) titleText.text = "PUZZLE JIGSAW";
        if (documentText != null) documentText.text =
            index == 0 ? "SURAT 01  |  DOKUMEN MUDAH" :
            index == 1 ? "SURAT 05  |  DOKUMEN SEDANG" : "SURAT 02  |  DOKUMEN SULIT";
        if (helpText != null) helpText.text = index == 0 ?
            "SUSUN 4 POTONGAN ASLI • TANPA KECOHAN" :
            "SUSUN " + levels[index].puzzleCount + " POTONGAN ASLI • HATI-HATI, ADA " + levels[index].decoyCount + " KECOHAN";
        ShowMessage("Pilih potongan lalu klik tempatnya, atau tarik ke papan.");
        RefreshHUD();
    }

    public void RestartLevel() { if (currentLevel >= 0) SetLevel(currentLevel); }
    public void NextLevel()
    {
        if (currentLevel < 2) SetLevel(currentLevel + 1);
        else GoToGameOver();
    }

    public void SelectPiece(VRSuratJigsawPieceUI piece)
    {
        if (completed || piece == null || piece.placed) return;
        if (selectedPiece != null && selectedPiece != piece) selectedPiece.SetSelected(false);
        selectedPiece = piece;
        piece.SetSelected(true);
        ShowMessage(piece.slotId < 0 ? "Potongan dipilih. Pastikan sesuai gambar surat!" :
            "Potongan dipilih. Tarik ke papan atau klik slot yang tepat.");
    }

    public void ClickSlot(int slotIndex)
    {
        if (completed) return;
        if (selectedPiece == null)
        {
            ShowMessage("Pilih salah satu potongan dari baki terlebih dahulu.");
            return;
        }
        TryPlace(selectedPiece,slotIndex);
    }

    public void DropPiece(VRSuratJigsawPieceUI piece)
    {
        if (piece == null || piece.placed || currentLevel < 0) return;
        int cols=2, rows= currentLevel == 0 ? 2 : currentLevel == 1 ? 3 : 4;
        int nearest=-1;float best=100000f;
        for (int i=0;i<cols*rows;i++)
        {
            Vector2 p = GetSlotPosition(i,cols,rows);
            float d = Vector2.Distance(piece.rect.anchoredPosition,p);
            if (d < best) { best=d;nearest=i; }
        }
        if (nearest >= 0 && best < 112f) TryPlace(piece,nearest);
        else
        {
            piece.ReturnHome();
            ShowMessage("Dekatkan potongan ke slot yang sesuai pada papan.");
        }
    }

    private static Vector2 GetSlotPosition(int idx,int cols,int rows)
    {
        int col=idx%cols,row=idx/cols;
        return new Vector2(-465f-205f+(col+.5f)*(410f/cols),
                            -10f+290f-(row+.5f)*(580f/rows));
    }

    private void TryPlace(VRSuratJigsawPieceUI piece,int slot)
    {
        if (piece == null || piece.placed || completed) return;
        if (piece.slotId != slot)
        {
            mistakes++;
            score = Mathf.Max(0,score-2);
            piece.ReturnHome();
            ShowMessage(piece.slotId < 0 ? "Itu potongan KECOHAN! Coba potongan lainnya." :
                "Posisi belum cocok. Coba tempat yang lain.");
            if (selectedPiece == piece) selectedPiece=null;
            RefreshHUD();
            return;
        }
        piece.Lock();
        placedCount++;
        score+=10;
        if (selectedPiece == piece) selectedPiece=null;
        ShowMessage("Cocok! Potongan otomatis menempel pada papan.");
        RefreshHUD();
        if (placedCount == levels[currentLevel].puzzleCount) CompleteLevel();
    }

    private void RefreshHUD()
    {
        if (currentLevel < 0) return;
        if (countText != null) countText.text = placedCount + " / " + levels[currentLevel].puzzleCount;
        if (scoreText != null) scoreText.text = "SKOR  " + score;
        if (mistakeText != null) mistakeText.text = "SALAH  " + mistakes;
        if (progressFill != null) progressFill.fillAmount = (float)placedCount / Mathf.Max(1,levels[currentLevel].puzzleCount);
    }

    private void CompleteLevel()
    {
        completed = true;
        int seconds=Mathf.Max(0,Mathf.FloorToInt(Time.time-startTime));
        if (winTitle != null) winTitle.text = "PUZZLE SELESAI!";
        if (winDetails != null)
            winDetails.text = "Level " + levels[currentLevel].levelName + " berhasil disusun!\n" +
                "Potongan: " + placedCount + "   |   Kecohan: " + levels[currentLevel].decoyCount +
                "\nSkor: " + score + "   |   Salah: " + mistakes +
                "   |   Waktu: " + (seconds/60).ToString("00") + ":" + (seconds%60).ToString("00");
        if (nextLevelButton != null)
        {
            Text t=nextLevelButton.GetComponentInChildren<Text>();
            if (t != null) t.text = currentLevel < 2 ? "LANJUT LEVEL" : "SELESAI & GAME OVER";
        }
        if (winPanel != null) winPanel.SetActive(true);
        ShowMessage("Bagus! Semua potongan terpasang dengan benar.");
    }

    public void ShowPreview() { if (previewPanel != null) previewPanel.SetActive(true); }
    public void HidePreview() { if (previewPanel != null) previewPanel.SetActive(false); }
    public void CloseResult() { if (winPanel != null) winPanel.SetActive(false); }
    private void ShowMessage(string msg) { if (messageText != null) messageText.text=msg; }

    public void GoToLevelSelect() { Load("Scene03_PilihLevel"); }
    public void GoToGameOver()
    {
        if (currentLevel >= 0)
        {
            PlayerPrefs.SetInt("VRSurat_GO_Valid",1);
            PlayerPrefs.SetString("VRSurat_GO_Mode","Puzzle");
            PlayerPrefs.SetInt("VRSurat_GO_Score",score);
            PlayerPrefs.SetInt("VRSurat_GO_Correct",placedCount);
            PlayerPrefs.SetInt("VRSurat_GO_Wrong",mistakes);
            PlayerPrefs.SetString("VRSurat_GO_Level",levels[currentLevel].levelName);
            PlayerPrefs.SetFloat("VRSurat_GO_Seconds",Time.time-startTime);
            PlayerPrefs.Save();
        }
        Load("Scene07_GameOver");
    }
    private static void Load(string name)
    {
        if (Application.CanStreamedLevelBeLoaded(name)) SceneManager.LoadScene(name);
        else Debug.LogWarning("[Jigsaw] Scene '"+name+"' belum ada / aktif dalam File > Build Profiles > Scene List.");
    }
}
