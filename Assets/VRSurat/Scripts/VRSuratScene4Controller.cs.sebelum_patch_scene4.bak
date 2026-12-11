using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// SCENE 4 — ANALISIS SURAT (SORTER)
/// Mengambil data dari Scene 3 melalui PlayerPrefs, tanpa mengubah script Scene 1-3.
/// Pilih surat lalu klik kategori, atau seret surat dengan mouse dan lepas di kategori.
/// Validasi kategori memakai ID, jawaban salah tidak menambah progres.
/// Semua panel, dokumen, kotak, dan collider adalah objek di Hierarchy.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratScene4Controller : MonoBehaviour
{
    [Header("Camera + kelompok objek di Hierarchy")]
    public Camera playerCamera;
    public Transform categoryParent;
    public GameObject[] categoryBoxes;
    public GameObject[] letterCards;
    public GameObject gameplayPanel;
    public GameObject resultsPanel;
    public GameObject feedbackCorrect;
    public GameObject feedbackWrong;

    [Header("Kunci Surat (urutan 1-10)")]
    public int[] letterCategoryIds = {0,1,2,0,2,3,4,5,6,7};

    [Header("Bank surat PDF asli (30 surat)")]
    [Tooltip("Aktif sesudah menjalankan menu VR-SURAT nomor 15.")]
    public bool usePdfLetterBank = false;
    [Tooltip("Jenis surat dipetakan ke 8 kelompok kategori permainan; bukan label asli yang tercetak di PDF.")]
    public string pdfBankSource = "30_Surat_Masuk_Berbagai_Jenis_PT(1).pdf";

    [Header("Interaksi desktop")]
    [Min(3f)] public float maxClickDistance = 25f;
    public bool showGameHUD = true;

    private int categoryCount;
    private int letterCount;
    private int currentLetter;
    private int totalCorrect;
    private int totalWrong;
    private float startTime;
    private float finishedDuration;
    private float feedbackUntil;
    private bool selected;
    private bool dragging;
    private bool completed;
    private VRSuratScene4Interactable hovered;
    private Vector3 dragOrigin;
    private Vector3 originalDocumentScale;
    private string levelName;
    private int[] sessionLetterIndexes;
    private bool documentZoomOpen;
    private Vector2 documentScroll = Vector2.zero;

    private GUIStyle hudStyle;
    private GUIStyle helpStyle;
    private GUIStyle resultsStyle;
    private Texture2D guiSolid;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        InitGame();
    }

    private void InitGame()
    {
        levelName = PlayerPrefs.GetString("VRSurat_SelectedLevel", "Mudah");
        if (levelName == "Sedang") { categoryCount = 5; letterCount = 7; }
        else if (levelName == "Sulit") { categoryCount = 8; letterCount = 10; }
        else { levelName = "Mudah"; categoryCount = 3; letterCount = 5; }

        // Konsisten dengan Scene 3, tetapi angka tetap disanitasi.
        PlayerPrefs.SetInt("VRSurat_CategoryCount", categoryCount);
        PlayerPrefs.SetInt("VRSurat_LetterCount", letterCount);
        PlayerPrefs.Save();
        currentLetter = 0;
        totalCorrect = 0;
        totalWrong = 0;
        selected = false;
        dragging = false;
        completed = false;
        documentZoomOpen = false;
        feedbackUntil = 0f;
        startTime = Time.time;
        finishedDuration = 0f;

        if (resultsPanel != null) resultsPanel.SetActive(false);
        if (gameplayPanel != null) gameplayPanel.SetActive(true);
        if (feedbackCorrect != null) feedbackCorrect.SetActive(false);
        if (feedbackWrong != null) feedbackWrong.SetActive(false);

        if (usePdfLetterBank) PreparePdfSession();
        else sessionLetterIndexes = null;
        ConfigureCategoryLayout();
        ShowCurrentLetter();
        Debug.Log("[VR-SURAT Scene 4] Mode=" + PlayerPrefs.GetString("VRSurat_SelectedMode", "Sorter") +
                  " Level=" + levelName + " Kategori=" + categoryCount + " Surat=" + letterCount);
    }

    // Ambil 5 / 7 / 10 surat secara acak, selalu mencakup setiap kategori yang aktif.
    // Semua 30 surat masuk ke bank dan dapat muncul dalam sesi-sesi berikutnya.
    private void PreparePdfSession()
    {
        List<int> allowed = new List<int>();
        int limit = Mathf.Min(letterCards == null ? 0 : letterCards.Length,
                              letterCategoryIds == null ? 0 : letterCategoryIds.Length);
        for (int i = 0; i < limit; i++)
            if (letterCards[i] != null && letterCategoryIds[i] >= 0 && letterCategoryIds[i] < categoryCount)
                allowed.Add(i);
        List<int> picked = new List<int>();
        for (int cat = 0; cat < categoryCount; cat++)
        {
            List<int> matches = new List<int>();
            foreach (int id in allowed) if (letterCategoryIds[id] == cat) matches.Add(id);
            if (matches.Count > 0) picked.Add(matches[UnityEngine.Random.Range(0,matches.Count)]);
        }
        while (picked.Count < letterCount && picked.Count < allowed.Count)
        {
            int next = allowed[UnityEngine.Random.Range(0,allowed.Count)];
            if (!picked.Contains(next)) picked.Add(next);
        }
        for (int i = picked.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0,i + 1);
            int temp = picked[i]; picked[i] = picked[j]; picked[j] = temp;
        }
        sessionLetterIndexes = picked.ToArray();
        letterCount = sessionLetterIndexes.Length;
        Debug.Log("[VR-SURAT S4 PDF30] Total bank=" + limit + ", surat sesi=" + letterCount);
    }

    private int ActiveLetterIndex()
    {
        if (!usePdfLetterBank || sessionLetterIndexes == null) return currentLetter;
        return currentLetter >= 0 && currentLetter < sessionLetterIndexes.Length
            ? sessionLetterIndexes[currentLetter] : -1;
    }

    private void ConfigureCategoryLayout()
    {
        if (categoryBoxes == null) return;
        for (int i=0; i<categoryBoxes.Length; i++)
        {
            GameObject g = categoryBoxes[i];
            if (g == null) continue;
            bool active = i < categoryCount;
            g.SetActive(active);
            if (!active) continue;
            int row;
            int positionInRow;
            int rowCount;
            if (categoryCount == 3) { row = 0; positionInRow = i; rowCount = 3; }
            else if (categoryCount == 5)
            {
                row = i < 3 ? 0 : 1;
                positionInRow = row == 0 ? i : i - 3;
                rowCount = row == 0 ? 3 : 2;
            }
            else
            {
                row = i < 4 ? 0 : 1;
                positionInRow = row == 0 ? i : i - 4;
                rowCount = 4;
            }
            float spacing = rowCount == 4 ? 1.02f : 1.28f;
            float x = (positionInRow - (rowCount - 1) / 2f) * spacing;
            float y = row == 0 ? 2.38f : 2.00f;
            g.transform.localPosition = new Vector3(x, y, -.38f);
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = rowCount == 4 ? new Vector3(.95f,.31f,1f) :
                                     new Vector3(1.24f,.35f,1f);
            VRSuratScene4Interactable interactive = g.GetComponent<VRSuratScene4Interactable>();
            if (interactive != null) interactive.CaptureScale();
        }
    }

    private void ShowCurrentLetter()
    {
        if (letterCards == null) return;
        for (int i=0; i<letterCards.Length; i++)
        {
            GameObject g = letterCards[i];
            if (g == null) continue;
            g.transform.localPosition = new Vector3(0f, 1.00f, -.33f);
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = usePdfLetterBank ? new Vector3(1.45f,1.99f,1f) : new Vector3(2.58f,1.72f,1f);
            g.SetActive(!completed && i == ActiveLetterIndex() && currentLetter < letterCount);
        }
        selected = false;
        dragging = false;
        if (hovered != null) hovered.Highlight(false);
        hovered = null;
    }

    private void Update()
    {
        if (feedbackUntil > 0f && Time.time > feedbackUntil)
        {
            feedbackUntil = 0f;
            if (feedbackCorrect != null) feedbackCorrect.SetActive(false);
            if (feedbackWrong != null) feedbackWrong.SetActive(false);
        }

        if (documentZoomOpen)
        {
            if (GetEscape()) documentZoomOpen = false;
            return;
        }
        if (GetEscape()) { GoScene("Scene03_PilihLevel"); return; }
        if (playerCamera == null) return;
        bool down = GetMouseDown();
        bool held = GetMouseHeld();
        bool up = GetMouseUp();
        Ray ray = GetMouseRay();
        VRSuratScene4Interactable target = RayTarget(ray);
        if (target != hovered)
        {
            if (hovered != null) hovered.Highlight(false);
            hovered = target;
            if (hovered != null) hovered.Highlight(true);
        }

        if (down && target != null)
        {
            target.Press();
            if (!completed && !usePdfLetterBank && target.type == VRSuratScene4Interactable.TargetType.Document)
            {
                dragging = true;
                dragOrigin = target.transform.position;
                originalDocumentScale = target.transform.localScale;
            }
        }
        if (dragging && held && !completed)
        {
            GameObject g = CurrentLetterGameObject();
            if (g != null)
            {
                Plane documentPlane = new Plane(Vector3.forward, dragOrigin);
                float distance;
                if (documentPlane.Raycast(ray, out distance))
                {
                    Vector3 point = ray.GetPoint(distance);
                    point.x = Mathf.Clamp(point.x, -2.1f, 2.1f);
                    point.y = Mathf.Clamp(point.y, .35f, 2.55f);
                    g.transform.position = point;
                }
            }
        }
        if (dragging && up)
        {
            dragging = false;
            VRSuratScene4Interactable category = RayCategory(ray);
            GameObject g = CurrentLetterGameObject();
            if (g != null) { g.transform.position = dragOrigin; g.transform.localScale = originalDocumentScale; }
            if (category != null && !completed) ChooseCategory(category.categoryId);
        }
    }

    private GameObject CurrentLetterGameObject()
    {
        int id = ActiveLetterIndex();
        return letterCards != null && id >= 0 && id < letterCards.Length ? letterCards[id] : null;
    }

    private VRSuratScene4Interactable RayTarget(Ray ray)
    {
        VRSuratScene4Interactable nearestTarget = null;
        float best = maxClickDistance;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, maxClickDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            VRSuratScene4Interactable candidate = hit.collider.GetComponent<VRSuratScene4Interactable>();
            if (candidate == null || !candidate.isActiveAndEnabled || !candidate.gameObject.activeInHierarchy) continue;
            if (hit.distance < best) { nearestTarget = candidate; best = hit.distance; }
        }
        return nearestTarget;
    }

    private VRSuratScene4Interactable RayCategory(Ray ray)
    {
        VRSuratScene4Interactable nearestTarget = null;
        float best = maxClickDistance;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, maxClickDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            VRSuratScene4Interactable candidate = hit.collider.GetComponent<VRSuratScene4Interactable>();
            if (candidate == null || candidate.type != VRSuratScene4Interactable.TargetType.Category ||
                !candidate.isActiveAndEnabled || !candidate.gameObject.activeInHierarchy) continue;
            if (hit.distance < best) { nearestTarget = candidate; best = hit.distance; }
        }
        return nearestTarget;
    }

    // Dapat dipanggil dari UnityEvent/XR Select Entered pada integrasi VR berikutnya.
    public void Press(VRSuratScene4Interactable target)
    {
        if (target == null) return;
        switch (target.type)
        {
            case VRSuratScene4Interactable.TargetType.Document:
                if (!completed)
                {
                    selected = true;
                    if (usePdfLetterBank) { documentZoomOpen = true; documentScroll = Vector2.zero; }
                }
                break;
            case VRSuratScene4Interactable.TargetType.Category:
                if (!completed) ChooseCategory(target.categoryId);
                break;
            case VRSuratScene4Interactable.TargetType.BackToLevel:
                GoScene("Scene03_PilihLevel");
                break;
            case VRSuratScene4Interactable.TargetType.Retry:
                if (completed) InitGame();
                else InitGame();
                break;
            case VRSuratScene4Interactable.TargetType.BackToHome:
                GoScene("Scene01_MainMenu");
                break;
        }
    }

    private void ChooseCategory(int categoryId)
    {
        if (completed || currentLetter >= letterCount || letterCategoryIds == null || currentLetter >= letterCategoryIds.Length) return;
        if (!selected)
        {
            Debug.Log("[VR-SURAT S4] Klik/ambil surat terlebih dahulu, lalu pilih kategori.");
            return;
        }
        int activeIndex = ActiveLetterIndex();
        if (activeIndex < 0 || activeIndex >= letterCategoryIds.Length) return;
        if (letterCategoryIds[activeIndex] == categoryId)
        {
            totalCorrect++;
            Debug.Log("[VR-SURAT S4] BENAR: surat=" + (activeIndex+1) + " kategori=" + categoryId + ".");
            if (feedbackCorrect != null) feedbackCorrect.SetActive(true);
            if (feedbackWrong != null) feedbackWrong.SetActive(false);
            feedbackUntil = Time.time + .95f;
            currentLetter++;
            if (currentLetter >= letterCount)
            {
                finishedDuration = Time.time - startTime;
                completed = true;
                if (gameplayPanel != null) gameplayPanel.SetActive(false);
                if (resultsPanel != null) resultsPanel.SetActive(true);
                if (feedbackCorrect != null) feedbackCorrect.SetActive(false);
                SaveResults();
            }
            else ShowCurrentLetter();
        }
        else
        {
            totalWrong++;
            if (feedbackWrong != null) feedbackWrong.SetActive(true);
            if (feedbackCorrect != null) feedbackCorrect.SetActive(false);
            feedbackUntil = Time.time + 1.3f;
            Debug.Log("[VR-SURAT S4] SALAH. Kategori benar=" + letterCategoryIds[activeIndex] + ". Progres tidak bertambah.");
        }
    }

    private void SaveResults()
    {
        float accuracy = 100f * totalCorrect / Mathf.Max(1, totalCorrect + totalWrong);
        PlayerPrefs.SetInt("VRSurat_S4_Correct", totalCorrect);
        PlayerPrefs.SetInt("VRSurat_S4_Wrong", totalWrong);
        PlayerPrefs.SetInt("VRSurat_S4_Score", totalCorrect * 10);
        PlayerPrefs.SetFloat("VRSurat_S4_Seconds", finishedDuration);
        PlayerPrefs.SetFloat("VRSurat_S4_Accuracy", accuracy);
        PlayerPrefs.Save();
        Debug.Log("[VR-SURAT S4] SESI SELESAI. Benar=" + totalCorrect + " Salah=" + totalWrong +
                  " Skor=" + (totalCorrect * 10) + " Akurasi=" + accuracy.ToString("F1") + "%");
    }

    private void GoScene(string name)
    {
        if (Application.CanStreamedLevelBeLoaded(name)) SceneManager.LoadScene(name);
        else Debug.LogError("[VR-SURAT S4] " + name + " belum terdaftar pada Build Profiles > Scene List.");
    }

    private Ray GetMouseRay()
    {
        Ray result = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
#if ENABLE_LEGACY_INPUT_MANAGER
        result = playerCamera.ScreenPointToRay(Input.mousePosition);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) result = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
#endif
        return result;
    }
    private bool GetMouseDown()
    {
        bool v=false;
#if ENABLE_LEGACY_INPUT_MANAGER
        v |= Input.GetMouseButtonDown(0);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) v |= Mouse.current.leftButton.wasPressedThisFrame;
#endif
        return v;
    }
    private bool GetMouseHeld()
    {
        bool v=false;
#if ENABLE_LEGACY_INPUT_MANAGER
        v |= Input.GetMouseButton(0);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) v |= Mouse.current.leftButton.isPressed;
#endif
        return v;
    }
    private bool GetMouseUp()
    {
        bool v=false;
#if ENABLE_LEGACY_INPUT_MANAGER
        v |= Input.GetMouseButtonUp(0);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) v |= Mouse.current.leftButton.wasReleasedThisFrame;
#endif
        return v;
    }
    private bool GetEscape()
    {
        bool v=false;
#if ENABLE_LEGACY_INPUT_MANAGER
        v |= Input.GetKeyDown(KeyCode.Escape);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null) v |= Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
        return v;
    }

    private void OnGUI()
    {
        if (!showGameHUD || !Application.isPlaying) return;
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize=18, alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
            hudStyle.normal.textColor = Color.white;
            helpStyle = new GUIStyle(GUI.skin.label) { fontSize=14, alignment=TextAnchor.MiddleCenter, wordWrap=true };
            helpStyle.normal.textColor = new Color(.95f,.98f,1f);
            resultsStyle = new GUIStyle(GUI.skin.label) { fontSize=22, alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
            resultsStyle.normal.textColor = Color.white;
            guiSolid = Texture2D.whiteTexture;
        }
        float scale = Mathf.Clamp(Screen.width / 1200f, .70f, 1.5f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1f));
        float ww = Screen.width/scale;
        float hh = Screen.height/scale;
        float duration = completed ? finishedDuration : Time.time - startTime;
        int min = (int)duration / 60;
        int sec = (int)duration % 60;
        string score = "LEVEL " + levelName.ToUpperInvariant() + "     SURAT " +
                       (completed ? letterCount : Mathf.Min(currentLetter + 1,letterCount)) + "/" + letterCount +
                       "     BENAR " + totalCorrect + "     SALAH " + totalWrong +
                       "     SKOR " + (totalCorrect * 10) + "     WAKTU " + min.ToString("00") + ":" + sec.ToString("00");
        Color prev = GUI.color;
        GUI.color = new Color(.05f,.14f,.24f,.91f);
        GUI.DrawTexture(new Rect(ww*.11f,8,ww*.78f,40),guiSolid);
        GUI.color = Color.white;
        GUI.Label(new Rect(ww*.12f,8,ww*.76f,40),score,hudStyle);
        if (completed)
        {
            GUI.color = new Color(.05f,.14f,.24f,.78f);
            GUI.DrawTexture(new Rect(ww*.30f,hh*.45f,ww*.40f,93),guiSolid);
            GUI.color = Color.white;
            float accuracy = totalCorrect * 100f / Mathf.Max(1,totalCorrect+totalWrong);
            GUI.Label(new Rect(ww*.30f,hh*.45f+12,ww*.40f,35),
                "SKOR " + (totalCorrect * 10) + "  |  AKURASI " + accuracy.ToString("F1") + "%",resultsStyle);
            GUI.Label(new Rect(ww*.30f,hh*.45f+53,ww*.40f,26),"BENAR " + totalCorrect + "  •  SALAH " + totalWrong,helpStyle);
        }
        else
        {
            string text = usePdfLetterBank
                ? (selected ? "SURAT DIPILIH — KLIK KOTAK KATEGORI" : "KLIK SURAT UNTUK MEMBACA, LALU PILIH KATEGORI")
                : (selected ? "SURAT DIPILIH — KLIK KOTAK / SERET KE KATEGORI" :
                   "KLIK SURAT TERLEBIH DAHULU, LALU KLIK KOTAK KATEGORI");
            GUI.color = new Color(.05f,.14f,.24f,.78f);
            GUI.DrawTexture(new Rect(ww*.24f,hh-48,ww*.52f,31),guiSolid);
            GUI.color = Color.white;
            GUI.Label(new Rect(ww*.24f,hh-48,ww*.52f,31),text,helpStyle);
        }
        GUI.color = prev;
        GUI.matrix = Matrix4x4.identity;
        if (documentZoomOpen && usePdfLetterBank && !completed)
        {
            GameObject doc = CurrentLetterGameObject();
            Renderer rr = doc == null ? null : doc.GetComponent<Renderer>();
            Texture tex = rr != null && rr.sharedMaterial != null ? rr.sharedMaterial.mainTexture : null;
            GUI.color = new Color(0f,.025f,.06f,.97f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color = Color.white;
            float paneW = Screen.width * .78f;
            float paneH = Screen.height * .79f;
            float x = (Screen.width-paneW)*.5f;
            float y = Screen.height*.13f;
            GUI.Label(new Rect(x,y-34,paneW,32),
                "BACA DOKUMEN • Gunakan scroll untuk membaca, lalu klik TUTUP untuk klasifikasi.");
            if (tex != null)
            {
                float contentW = paneW - 23f;
                float contentH = contentW * tex.height / Mathf.Max(1f,tex.width);
                documentScroll = GUI.BeginScrollView(new Rect(x,y,paneW,paneH),documentScroll,
                    new Rect(0,0,contentW,contentH+18f));
                GUI.DrawTexture(new Rect(0,0,contentW,contentH),tex,ScaleMode.StretchToFill);
                GUI.EndScrollView();
            }
            if (GUI.Button(new Rect(x+paneW-140f,y-42f,140f,35f),"TUTUP [ESC]"))
                documentZoomOpen = false;
        }
    }
}
