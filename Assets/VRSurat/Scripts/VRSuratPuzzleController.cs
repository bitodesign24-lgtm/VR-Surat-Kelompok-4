using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Scene08_Puzzle: 30 halaman surat PDF; 1 dokumen per papan; susun potongan ke slot.
/// Input PC: klik potongan lalu klik slot; atau tahan mouse dan seret ke slot.
/// Input XR: Grip pada potongan, pindahkan dan lepas di dekat slot.
/// Script ini independen dari namespace paket XR sehingga proyek tanpa XR juga tetap dapat dijalankan di Editor.
/// </summary>
public sealed class VRSuratPuzzleController : MonoBehaviour
{
    [Header("Objek editable di Hierarchy")]
    public Camera playerCamera;
    public Transform[] slotTransforms;
    public VRSuratPuzzlePiece[] pieces;
    public GameObject puzzleStage;
    public GameObject resultStage;
    public GameObject fullLetterPreview;
    public Renderer previewRenderer;
    public TextMesh progressText;
    public TextMesh noticeText;
    public TextMesh resultText;
    public VRSuratPuzzleTarget nextButton;

    [Header("Tata letak papan dan baki")]
    public Vector3 boardCenter = new Vector3(.95f, 1.55f, -.34f);
    public Vector3 trayCenter = new Vector3(-1.05f, 1.55f, -.38f);
    public float boardWidth = 1.45f;
    public float boardHeight = 2.05f;
    public float snapDistance = .43f;
    public float maxClickDistance = 30f;

    private int columns = 2, rows = 2, activePieceCount = 4;
    private int documentsPerSession = 5;
    private int documentIndex = 0, bankCursor = 0;
    private int placedCount, mistakeCount, score;
    private float sessionStart;
    private bool gameDone;
    private bool sessionFinished;
    private VRSuratPuzzlePiece selectedPiece;
    private VRSuratPuzzlePiece mouseHeldPiece;
    private Vector2 mouseDownPos;
    private bool mouseDragging;
    private float mouseZ;
    private Texture2D activeTexture;
    private string level;

    void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        level = PlayerPrefs.GetString("VRSurat_SelectedLevel", "Mudah");
        documentsPerSession = Mathf.Clamp(PlayerPrefs.GetInt("VRSurat_LetterCount", 5), 1, 30);
        // Layout 2x2 / 2x3 / 3x3: tingkat kesulitan puzzle berdasarkan jumlah potongan.
        if (level == "Sulit") { columns = 3; rows = 3; }
        else if (level == "Sedang") { columns = 2; rows = 3; }
        else { columns = 2; rows = 2; }
        activePieceCount = columns * rows;
        bankCursor = PlayerPrefs.GetInt("VRSurat_PuzzleBankCursor", 0) % 30;
        PlayerPrefs.SetInt("VRSurat_PuzzleBankCursor", (bankCursor + documentsPerSession) % 30);
        PlayerPrefs.SetString("VRSurat_SelectedMode", "Puzzle");
        PlayerPrefs.Save();
        sessionStart = Time.time;
        documentIndex = 0;
        score = 0; mistakeCount = 0;
        gameDone = false; sessionFinished = false;
        if (resultStage != null) resultStage.SetActive(false);
        if (puzzleStage != null) puzzleStage.SetActive(true);
        if (fullLetterPreview != null) fullLetterPreview.SetActive(false);
        BeginLetter();
    }

    private void BeginLetter()
    {
        documentIndex = Mathf.Clamp(documentIndex, 0, documentsPerSession - 1);
        int pdfNumber = ((bankCursor + documentIndex) % 30) + 1;
        activeTexture = Resources.Load<Texture2D>("PuzzleLetters/Surat_" + pdfNumber.ToString("00"));
        if (activeTexture == null)
        {
            Debug.LogError("[VR-SURAT Puzzle] PNG surat " + pdfNumber + " tidak ada di Assets/VRSurat/Resources/PuzzleLetters. Periksa folder paket!");
            ShowNotice("GAMBAR SURAT TIDAK DITEMUKAN");
            return;
        }
        if (previewRenderer != null)
        {
            Material mat = previewRenderer.material;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", activeTexture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", activeTexture);
        }
        placedCount = 0;
        gameDone = false;
        selectedPiece = null;
        mouseHeldPiece = null;
        if (fullLetterPreview != null) fullLetterPreview.SetActive(false);
        if (nextButton != null) nextButton.gameObject.SetActive(false);

        for (int i = 0; i < slotTransforms.Length; i++)
        {
            if (slotTransforms[i] == null) continue;
            bool active = i < activePieceCount;
            slotTransforms[i].gameObject.SetActive(active);
            if (!active) continue;
            int col = i % columns;
            int row = i / columns;
            slotTransforms[i].position = boardCenter + new Vector3(
                (col + .5f - columns / 2f) * boardWidth / columns,
                (rows / 2f - row - .5f) * boardHeight / rows, 0f);
            slotTransforms[i].rotation = Quaternion.identity;
            slotTransforms[i].localScale = new Vector3(boardWidth / columns * .985f,boardHeight / rows * .985f,1f);
        }
        int[] trayOrder4 = {2, 0, 3, 1};
        int[] trayOrder6 = {4, 1, 5, 0, 3, 2};
        int[] trayOrder9 = {6, 2, 8, 4, 0, 7, 3, 5, 1};
        int[] shuffle = activePieceCount == 4 ? trayOrder4 : activePieceCount == 6 ? trayOrder6 : trayOrder9;
        float tileW = boardWidth / columns;
        float tileH = boardHeight / rows;
        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] == null) continue;
            bool active = i < activePieceCount;
            pieces[i].gameObject.SetActive(active);
            if (!active) continue;
            int slotInTray = Array.IndexOf(shuffle, i);
            int tc = slotInTray % columns;
            int tr = slotInTray / columns;
            Vector3 home = trayCenter + new Vector3(
                (tc + .5f - columns / 2f) * tileW * 1.03f,
                (rows / 2f - tr - .5f) * tileH * 1.03f, 0f);
            pieces[i].EnableForNewPuzzle();
            pieces[i].Setup(i,this,activeTexture,columns,rows,home,
                new Vector3(tileW * .97f,tileH * .97f,1f));
        }
        ShowNotice("PILIH POTONGAN, LALU SUSUN PADA PAPAN");
        UpdateHud();
    }

    void Update()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (!sessionFinished) UpdateHud();
        if (EscapePressed())
        {
            if (fullLetterPreview != null && fullLetterPreview.activeSelf)
                fullLetterPreview.SetActive(false);
            else GoToLevel();
            return;
        }
        if (playerCamera == null) return;

        Vector2 mousePosition = Vector2.zero;
        bool down = false, held = false, up = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        mousePosition = Input.mousePosition;
        down |= Input.GetMouseButtonDown(0);
        held |= Input.GetMouseButton(0);
        up |= Input.GetMouseButtonUp(0);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            mousePosition = Mouse.current.position.ReadValue();
            down |= Mouse.current.leftButton.wasPressedThisFrame;
            held |= Mouse.current.leftButton.isPressed;
            up |= Mouse.current.leftButton.wasReleasedThisFrame;
        }
#endif
        if (down) MousePressed(mousePosition);
        if (held) MouseHeld(mousePosition);
        if (up) MouseReleased(mousePosition);
    }

    private bool EscapePressed()
    {
        bool key = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        key |= Input.GetKeyDown(KeyCode.Escape);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null) key |= Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
        return key;
    }

    private Component InteractiveUnderMouse(Vector2 pixel)
    {
        if (playerCamera == null) return null;
        Ray ray = playerCamera.ScreenPointToRay(pixel);
        RaycastHit[] hits = Physics.RaycastAll(ray,maxClickDistance,~0,QueryTriggerInteraction.Collide);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            VRSuratPuzzleTarget target = hit.collider.GetComponentInParent<VRSuratPuzzleTarget>();
            if (target != null && target.isActiveAndEnabled && target.gameObject.activeInHierarchy) return target;
            VRSuratPuzzlePiece piece = hit.collider.GetComponentInParent<VRSuratPuzzlePiece>();
            if (piece != null && piece.isActiveAndEnabled && !piece.placed) return piece;
        }
        return null;
    }

    private void MousePressed(Vector2 mouse)
    {
        Component component = InteractiveUnderMouse(mouse);
        if (fullLetterPreview != null && fullLetterPreview.activeSelf)
        {
            VRSuratPuzzleTarget close = component as VRSuratPuzzleTarget;
            if (close != null && close.kind == VRSuratPuzzleTarget.Kind.TutupSurat) close.Press();
            return;
        }
        if (component is VRSuratPuzzleTarget)
        {
            ((VRSuratPuzzleTarget)component).Press();
            return;
        }
        if (!(component is VRSuratPuzzlePiece) || gameDone || sessionFinished) return;
        VRSuratPuzzlePiece piece = (VRSuratPuzzlePiece)component;
        if (piece.XRIsHolding) return;
        selectedPiece = piece;
        mouseHeldPiece = piece;
        mouseDownPos = mouse;
        mouseDragging = false;
        mouseZ = piece.transform.position.z;
        ShowNotice("POTONGAN " + (piece.pieceId+1) + " DIPILIH - KLIK SLOT YANG SESUAI");
    }

    private void MouseHeld(Vector2 mouse)
    {
        if (mouseHeldPiece == null || mouseHeldPiece.XRIsHolding) return;
        if ((mouse - mouseDownPos).sqrMagnitude < 64f && !mouseDragging) return;
        mouseDragging = true;
        Ray ray = playerCamera.ScreenPointToRay(mouse);
        // Papan XY di kedalaman yang sama dengan baki; tetap di bidang depan pemain.
        Plane plane = new Plane(Vector3.forward,new Vector3(0f,0f,mouseZ));
        if (plane.Raycast(ray,out float distance))
        {
            Vector3 p = ray.GetPoint(distance);
            mouseHeldPiece.transform.position = new Vector3(Mathf.Clamp(p.x,-2.4f,2.4f),Mathf.Clamp(p.y,.1f,3.0f),mouseZ);
        }
    }

    private void MouseReleased(Vector2 mouse)
    {
        if (mouseHeldPiece == null) return;
        if (mouseDragging) TryDrop(mouseHeldPiece,true);
        mouseHeldPiece = null;
        mouseDragging = false;
    }

    public void HandleTarget(VRSuratPuzzleTarget target)
    {
        if (target == null) return;
        if (target.kind == VRSuratPuzzleTarget.Kind.TutupSurat)
        {
            if (fullLetterPreview != null) fullLetterPreview.SetActive(false);
            return;
        }
        if (target.kind == VRSuratPuzzleTarget.Kind.KembaliLevel) { GoToLevel(); return; }
        if (target.kind == VRSuratPuzzleTarget.Kind.MenuUtama) { LoadScene("Scene01_MainMenu"); return; }
        if (target.kind == VRSuratPuzzleTarget.Kind.Ulangi) { Reload(); return; }
        if (target.kind == VRSuratPuzzleTarget.Kind.LihatSurat)
        {
            if (fullLetterPreview != null) fullLetterPreview.SetActive(true);
            return;
        }
        if (target.kind == VRSuratPuzzleTarget.Kind.Selanjutnya)
        {
            if (gameDone && !sessionFinished)
            {
                documentIndex++;
                if (documentIndex >= documentsPerSession) EndSession();
                else BeginLetter();
            }
            return;
        }
        if (target.kind == VRSuratPuzzleTarget.Kind.Slot && !gameDone && !sessionFinished)
        {
            if (selectedPiece == null) { ShowNotice("PILIH POTONGAN SURAT TERLEBIH DAHULU"); return; }
            TryPlace(selectedPiece,target.slotId);
            mouseHeldPiece = null;
        }
    }

    public void OnVRPieceReleased(VRSuratPuzzlePiece piece)
    {
        TryDrop(piece,false);
    }

    private void TryDrop(VRSuratPuzzlePiece piece,bool fromMouse)
    {
        if (piece == null || piece.placed || sessionFinished) return;
        float distance = float.MaxValue;
        int closest = -1;
        for (int i=0;i<activePieceCount;i++)
        {
            if (slotTransforms[i] == null) continue;
            if (Mathf.Abs(piece.transform.position.z - slotTransforms[i].position.z) > .75f) continue;
            float d = Vector2.Distance(piece.transform.position,slotTransforms[i].position);
            if (d < distance) { distance = d; closest = i; }
        }
        if (closest >= 0 && distance <= snapDistance)
            TryPlace(piece,closest);
        else
        {
            piece.ReturnToTray();
            ShowNotice("LEPAS DI DEKAT SLOT PAPAN, ATAU KLIK SLOT TUJUAN");
        }
    }

    private void TryPlace(VRSuratPuzzlePiece piece,int slot)
    {
        if (piece == null || piece.placed || slot < 0 || slot >= activePieceCount || gameDone) return;
        if (slot != piece.pieceId)
        {
            mistakeCount++;
            piece.ReturnToTray();
            selectedPiece = null;
            ShowNotice("SALAH (X) - COBA POSISI LAIN");
            Debug.Log("[VR-SURAT PUZZLE] Salah: potongan " + piece.pieceId + " -> slot " + slot);
            UpdateHud();
            return;
        }
        piece.LockToSlot(slotTransforms[slot]);
        placedCount++;
        score += 10;
        selectedPiece = null;
        ShowNotice("BENAR (CENTANG) - POTONGAN TERPASANG!");
        Debug.Log("[VR-SURAT PUZZLE] Benar: potongan " + piece.pieceId + ", progres " + placedCount + "/" + activePieceCount);
        UpdateHud();
        if (placedCount == activePieceCount)
        {
            gameDone = true;
            if (nextButton != null) nextButton.gameObject.SetActive(true);
            ShowNotice("SURAT SELESAI! KLIK LANJUT SURAT");
        }
    }

    private void UpdateHud()
    {
        if (progressText == null) return;
        int seconds = Mathf.Max(0,Mathf.FloorToInt(Time.time-sessionStart));
        progressText.text = "LEVEL " + level.ToUpperInvariant() + "    SURAT " + (documentIndex + 1) + "/" + documentsPerSession +
            "    POTONGAN " + placedCount + "/" + activePieceCount + "    SALAH " + mistakeCount +
            "    SKOR " + score + "    " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    private void ShowNotice(string message)
    {
        if (noticeText != null) noticeText.text = message;
    }

    private void EndSession()
    {
        sessionFinished = true;
        if (puzzleStage != null) puzzleStage.SetActive(false);
        if (fullLetterPreview != null) fullLetterPreview.SetActive(false);
        if (resultStage != null) resultStage.SetActive(true);
        if (resultText != null)
        {
            int s = Mathf.Max(0,Mathf.FloorToInt(Time.time - sessionStart));
            resultText.text = "SESI PUZZLE SELESAI!\n\n" + documentsPerSession + " surat disusun\n" +
                "Benar: " + (documentsPerSession * activePieceCount) + " potongan\n" +
                "Salah: " + mistakeCount + " kali\nSkor: " + score +
                "\nWaktu: " + (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }

    private void GoToLevel() { LoadScene("Scene03_PilihLevel"); }
    private void Reload() { LoadScene("Scene08_Puzzle"); }
    private void LoadScene(string name)
    {
        if (Application.CanStreamedLevelBeLoaded(name)) SceneManager.LoadScene(name);
        else Debug.LogError("[VR-SURAT Puzzle] Scene " + name + " belum dicentang di File > Build Profiles > Scene List.");
    }
}
