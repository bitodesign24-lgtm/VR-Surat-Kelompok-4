
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Potongan puzzle UI untuk VR-SURAT.
/// Mendukung mouse dan XR UI Controller.
/// Dilengkapi sound effect saat drag puzzle.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratJigsawPieceUI : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerClickHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    public VRSuratJigsawGame game;
    public RectTransform rect;
    public Image pieceImage;

    [Header("AUDIO DRAG PUZZLE")]
    public AudioSource dragAudio;

    public int slotId = -1;

    public Vector2 trayPosition;
    public Vector2 snapPosition;
    public Vector2 actualSize;

    public float trayScale = .67f;

    [HideInInspector]
    public bool placed;

    private bool pressed;
    private bool dragging;
    private bool wasDragged;

    private void Awake()
    {
        if (rect == null)
            rect = transform as RectTransform;

        if (pieceImage == null)
            pieceImage = GetComponent<Image>();
    }

    // Memutar audio ketika mulai drag
    private void PlayDragAudio()
    {
        if (dragAudio == null)
            return;

        dragAudio.loop = true;

        if (!dragAudio.isPlaying)
            dragAudio.Play();
    }

    // Menghentikan audio
    private void StopDragAudio()
    {
        if (dragAudio != null && dragAudio.isPlaying)
            dragAudio.Stop();
    }

    // Mengembalikan potongan ke posisi awal
    public void ResetPiece()
    {
        StopDragAudio();

        placed = false;
        pressed = false;
        dragging = false;
        wasDragged = false;

        if (rect == null)
            rect = transform as RectTransform;

        rect.anchoredPosition = trayPosition;
        rect.sizeDelta = actualSize;

        rect.localScale = new Vector3(
            trayScale,
            trayScale,
            1f
        );

        if (pieceImage != null)
        {
            pieceImage.color = Color.white;
            pieceImage.raycastTarget = true;
        }

        gameObject.SetActive(true);
    }

    // Mengubah warna ketika dipilih
    public void SetSelected(bool value)
    {
        if (placed || pieceImage == null)
            return;

        pieceImage.color = value
            ? new Color(.82f, .94f, 1f, 1f)
            : Color.white;
    }

    // Ketika tombol XR UI ditekan
    public void OnPointerDown(PointerEventData eventData)
    {
        if (placed || game == null)
            return;

        pressed = true;
        wasDragged = false;

        game.SelectPiece(this);

        Debug.Log("[XR PUZZLE] TEKAN: " + name);
    }

    // Ketika potongan diklik
    public void OnPointerClick(PointerEventData eventData)
    {
        if (placed || game == null || wasDragged)
            return;

        game.SelectPiece(this);
    }

    // Memulai proses drag puzzle
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (placed || game == null || rect == null)
            return;

        pressed = true;
        dragging = true;
        wasDragged = true;

        game.SelectPiece(this);

        rect.SetAsLastSibling();
        rect.localScale = Vector3.one;

        SetSelected(false);

        // AUDIO MULAI SAAT PUZZLE DI-DRAG
        PlayDragAudio();

        Debug.Log("[XR PUZZLE] MULAI DRAG: " + name);

        OnDrag(eventData);
    }

    // Menggerakkan potongan mengikuti pointer XR
    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || game == null || rect == null)
            return;

        RectTransform parentRect =
            rect.parent as RectTransform;

        if (parentRect == null)
            return;

        Camera cam = eventData.pressEventCamera;

        if (cam == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();

            if (canvas != null &&
                canvas.renderMode == RenderMode.WorldSpace)
            {
                cam = canvas.worldCamera;
            }
        }

        if (cam == null)
            cam = Camera.main;

        Vector2 localPosition;

        bool success =
            RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parentRect,
                eventData.position,
                cam,
                out localPosition
            );

        if (success)
        {
            rect.anchoredPosition = localPosition;
        }
    }

    // Ketika tombol XR dilepaskan
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!pressed)
            return;

        Debug.Log("[XR PUZZLE] LEPAS: " + name);

        if (dragging)
            FinishDrag();

        pressed = false;
    }

    // Ketika proses drag selesai
    public void OnEndDrag(PointerEventData eventData)
    {
        FinishDrag();
        pressed = false;
    }

    // Memproses potongan yang dilepaskan
    private void FinishDrag()
    {
        if (!dragging)
            return;

        dragging = false;

        // AUDIO BERHENTI SAAT PUZZLE DILEPAS
        StopDragAudio();

        Debug.Log("[XR PUZZLE] DROP: " + name);

        if (game != null)
            game.DropPiece(this);
    }

    // Mengembalikan potongan jika salah
    public void ReturnHome()
    {
        if (placed || rect == null)
            return;

        StopDragAudio();

        pressed = false;
        dragging = false;

        rect.anchoredPosition = trayPosition;

        rect.localScale = new Vector3(
            trayScale,
            trayScale,
            1f
        );

        SetSelected(false);
    }

    // Mengunci potongan ketika berhasil
    public void Lock()
    {
        if (rect == null)
            return;

        StopDragAudio();

        placed = true;
        pressed = false;
        dragging = false;

        rect.SetAsLastSibling();
        rect.anchoredPosition = snapPosition;
        rect.localScale = Vector3.one;

        if (pieceImage != null)
        {
            pieceImage.color = Color.white;
            pieceImage.raycastTarget = false;
        }
    }

    private void OnDisable()
    {
        StopDragAudio();
        pressed = false;
        dragging = false;
    }
}
