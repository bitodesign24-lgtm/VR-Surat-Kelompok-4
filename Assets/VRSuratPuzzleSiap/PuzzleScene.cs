using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace VRSurat.PuzzleSiap
{
    public sealed class PuzzleScene : MonoBehaviour
    {
        public enum Difficulty { Mudah, Sedang, Sulit }
        [Header("Integrasi scene")]
        public string levelPreference = "VRSurat.Puzzle.Difficulty";
        public int easyValue = 0, mediumValue = 1, hardValue = 2;
        public Difficulty previewDifficulty;
        public string resultsScene;
        public string homeScene;
        [Header("Aset dan UI")]
        public Texture2D[] letters;
        public RectTransform board, rack;
        public RawImage original;
        public Text progress, feedback, hintCount;
        public Button hint, home;

        [Header("Sound Effect Puzzle - Scene 8")]
        [Tooltip("AudioSource dari GameObject Audio Drag Puzzle. Gunakan satu source 2D untuk efek puzzle.")]
        public AudioSource dragAudio;
        [Tooltip("Efek satu kali ketika potongan disentuh atau mulai ditarik.")]
        public AudioClip pickupClip;
        [Tooltip("Efek satu kali ketika potongan berhasil di-slot yang tepat.")]
        public AudioClip correctClip;
        [Tooltip("Efek satu kali ketika potongan salah slot / dilepas di luar slot.")]
        public AudioClip wrongClip;
        [Range(0f, 1f)] public float sfxVolume = 0.7f;

        public const string CorrectKey = "VRSurat.Puzzle.Correct";
        public const string WrongKey = "VRSurat.Puzzle.Wrong";
        public const string DurationKey = "VRSurat.Puzzle.Seconds";

        private readonly List<Texture2D> generated = new List<Texture2D>();
        private Button[] slots, pieces;
        private RawImage[] pieceImages;
        private int[] shuffled;
        private Vector2[] centers;
        private int document, columns, rows, remaining, selected, hinted, placed, mistakes;
        private int hintLimit, documentLimit, decoys;
        private float started;
        private bool locked;
        private Coroutine hintTimer;
        private static readonly Color Blue = new Color32(30, 84, 139, 255);
        private static readonly Color Cyan = new Color32(102, 197, 245, 255);
        private static readonly Color Gold = new Color32(255, 202, 85, 255);

        private void Start()
        {
            if (letters == null || letters.Length == 0 ||
                Array.Exists(letters, letter => letter == null || !letter.isReadable))
            {
                feedback.text = "Isi Letters dengan gambar surat yang Read/Write Enabled.";
                hint.interactable = false;
                return;
            }

            var level = previewDifficulty;
            if (!string.IsNullOrEmpty(levelPreference) && PlayerPrefs.HasKey(levelPreference))
            {
                var value = PlayerPrefs.GetInt(levelPreference);
                if (value == hardValue) level = Difficulty.Sulit;
                else if (value == mediumValue) level = Difficulty.Sedang;
                else if (value == easyValue) level = Difficulty.Mudah;
            }
            // Semua efek adalah one-shot, bukan audio gesekan berulang.
            if (dragAudio != null)
            {
                dragAudio.playOnAwake = false;
                dragAudio.loop = false;
                dragAudio.spatialBlend = 0f;
            }

            hintLimit = (int)level + 1;
            columns = 2;
            rows = 3 + (int)level;
            documentLimit = level == Difficulty.Mudah ? 5 : level == Difficulty.Sedang ? 7 : 10;
            decoys = level == Difficulty.Mudah ? 0 : level == Difficulty.Sedang ? 2 : 3;
            if (letters.Length < documentLimit)
            {
                feedback.text = $"Level ini membutuhkan {documentLimit} surat.";
                hint.interactable = false;
                return;
            }
            remaining = hintLimit;
            started = Time.unscaledTime;
            hint.onClick.AddListener(ShowHint);
            home.gameObject.SetActive(CanLoad(homeScene));
            home.onClick.AddListener(() => SceneManager.LoadScene(homeScene));
            OpenDocument();
        }

        private void OpenDocument()
        {
            ClearPuzzle();
            selected = hinted = -1;
            placed = 0;
            locked = false;
            var source = letters[document];
            original.texture = source;
            original.enabled = false;
            int count = columns * rows;
            slots = new Button[count];
            int rackCount = count + decoys;
            pieces = new Button[rackCount];
            pieceImages = new RawImage[rackCount];
            centers = new Vector2[count];
            shuffled = new int[rackCount];
            for (int i = 0; i < rackCount; i++) shuffled[i] = i;
            for (int i = rackCount - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            var boardCell = new Vector2(board.rect.width / columns, board.rect.height / rows);
            var rackCell = new Vector2(rack.rect.width / 3, rack.rect.height / Mathf.Ceil(rackCount / 3f));
            var pixels = source.GetPixels32();
            for (int i = 0; i < count; i++)
            {
                int index = i;
                centers[i] = CellCenter(i, columns, boardCell);
                slots[i] = MakeButton(board, "Posisi " + (i + 1), centers[i], boardCell - Vector2.one * 3);
                slots[i].onClick.AddListener(() => Place(index));

            }
            for (int i = 0; i < rackCount; i++)
            {
                int index = i;
                int rackIndex = Array.IndexOf(shuffled, i);
                pieces[i] = MakeButton(rack, "Potongan " + (i + 1), CellCenter(rackIndex, 3, rackCell), rackCell - Vector2.one * 6);
                pieces[i].onClick.AddListener(() => Select(index));
                var drag = pieces[i].gameObject.AddComponent<PuzzleDrag>();

                // Potongan dibuat saat Play: pasang audio langsung pada potongan runtime.
                var sound = pieces[i].gameObject.AddComponent<PuzzleDragSound>();
                sound.owner = this;
                drag.onDrop = target =>
                {
                    if (locked) return;
                    int position = Array.IndexOf(slots, target);
                    if (position < 0) return; // Area kosong ditangani saat EndDrag.
                    sound.MarkResultHandled();
                    selected = index;
                    Place(position);
                };
                Texture2D cut;
                if (i < count)
                    cut = CutPiece(source, pixels, i);
                else
                {
                    int offset = i - count + 1;
                    var other = letters[(document + offset) % letters.Length];
                    cut = CutPiece(other, other.GetPixels32(), UnityEngine.Random.Range(0, count));
                }
                float scale = Mathf.Min((rackCell.x - 12) / cut.width, (rackCell.y - 12) / cut.height);
                var art = new GameObject("Gambar", typeof(RectTransform), typeof(RawImage));
                art.transform.SetParent(pieces[i].transform, false);
                pieceImages[i] = art.GetComponent<RawImage>();
                pieceImages[i].texture = cut;
                pieceImages[i].raycastTarget = false;
                pieceImages[i].rectTransform.sizeDelta = new Vector2(cut.width, cut.height) * scale;
            }
            progress.text = $"Surat {document + 1}/{documentLimit}";
            feedback.text = "Tahan potongan, geser ke papan, lalu lepaskan.";
            Refresh();
        }

        private Texture2D CutPiece(Texture2D source, Color32[] pixels, int piece)
        {
            float cellWidth = (float)source.width / columns;
            float cellHeight = (float)source.height / rows;
            float radius = Mathf.Min(cellWidth, cellHeight) * .19f;
            int pad = Mathf.CeilToInt(radius) + 1;
            int left = Mathf.RoundToInt((piece % columns) * cellWidth) - pad;
            int top = Mathf.RoundToInt((piece / columns) * cellHeight) - pad;
            int width = Mathf.RoundToInt((piece % columns + 1) * cellWidth) - left + pad;
            int height = Mathf.RoundToInt((piece / columns + 1) * cellHeight) - top + pad;
            var cut = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var colors = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                int py = top + y;
                if (py < 0 || py >= source.height) continue;
                for (int x = 0; x < width; x++)
                {
                    int px = left + x;
                    if (px < 0 || px >= source.width) continue;
                    if (Owner(px + .5f, py + .5f, cellWidth, cellHeight, radius) == piece)
                        colors[(height - 1 - y) * width + x] = pixels[(source.height - 1 - py) * source.width + px];
                }
            }
            cut.SetPixels32(colors);
            cut.wrapMode = TextureWrapMode.Clamp;
            cut.Apply(false, true);
            generated.Add(cut);
            return cut;
        }

        private int Owner(float x, float y, float w, float h, float radius)
        {
            int col = Mathf.FloorToInt(x / w), row = Mathf.FloorToInt(y / h);
            int edgeX = Mathf.RoundToInt(x / w), edgeY = Mathf.RoundToInt(y / h);
            float dx = x - edgeX * w, dy = y - (row + .5f) * h;
            if (edgeX > 0 && edgeX < columns && dx * dx + dy * dy < radius * radius)
                return row * columns + edgeX - ((row + edgeX) % 2);
            dx = x - (col + .5f) * w;
            dy = y - edgeY * h;
            if (edgeY > 0 && edgeY < rows && dx * dx + dy * dy < radius * radius)
                return (edgeY - ((col + edgeY) % 2)) * columns + col;
            return row * columns + col;
        }

        private static Vector2 CellCenter(int i, int width, Vector2 size)
        {
            return new Vector2((i % width + .5f) * size.x, -(i / width + .5f) * size.y);
        }

        private static Button MakeButton(RectTransform parent, string label, Vector2 point, Vector2 size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.anchoredPosition = point;
            rect.sizeDelta = size;
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private void Select(int index)
        {
            if (locked) return;
            selected = selected == index ? -1 : index;
            if (hintTimer != null && selected != hinted) ClearHint();
            feedback.text = selected < 0 ? "Pilih potongan surat." : "Klik posisi potongan di papan.";
            Refresh();
        }

        private void Place(int index)
        {
            if (locked || selected < 0) return;
            if (index != selected)
            {
                mistakes++;
                PlayWrongSound();
                feedback.text = "Belum tepat. Coba posisi lain.";
                return;
            }

            PlayCorrectSound();
            var art = pieceImages[index];
            var rect = art.rectTransform;
            rect.SetParent(board, false);
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.anchoredPosition = centers[index];
            rect.sizeDelta = new Vector2(
                art.texture.width * board.rect.width / letters[document].width,
                art.texture.height * board.rect.height / letters[document].height);
            pieces[index].gameObject.SetActive(false);
            slots[index].gameObject.SetActive(false);
            selected = -1;
            if (hinted == index) ClearHint();
            placed++;
            feedback.text = "Pas! Lanjutkan ke potongan berikutnya.";
            if (placed == slots.Length)
            {
                locked = true;
                feedback.text = "Surat tersusun!";
                StartCoroutine(Advance());
            }
            Refresh();
        }

        // Dipakai oleh PuzzleDragSound dan logika validasi posisi.
        public void PlayPickupSound() => PlaySfx(pickupClip);
        public void PlayCorrectSound() => PlaySfx(correctClip);
        public void PlayWrongSound() => PlaySfx(wrongClip);

        private void PlaySfx(AudioClip clip)
        {
            if (dragAudio != null && clip != null && dragAudio.isActiveAndEnabled)
                dragAudio.PlayOneShot(clip, sfxVolume);
        }

        // EndDrag dapat diterima sebelum atau sesudah onDrop dari PuzzleDrag.
        // Cek satu frame berikutnya supaya drop valid tidak berbunyi salah dua kali.
        public void CheckDropOutcomeNextFrame(PuzzleDragSound pieceSound)
        {
            StartCoroutine(ResolveUnmatchedDrop(pieceSound));
        }

        private IEnumerator ResolveUnmatchedDrop(PuzzleDragSound pieceSound)
        {
            yield return null;
            if (pieceSound != null && !pieceSound.ResultHandled && !locked)
            {
                pieceSound.MarkResultHandled();
                PlayWrongSound();
                // Mempertahankan logika skor asli: release di luar slot tidak menambah mistakes.
            }
        }

        private IEnumerator Advance()
        {
            yield return new WaitForSecondsRealtime(.9f);
            if (document + 1 < documentLimit)
            {
                document++;
                OpenDocument();
                yield break;
            }

            PlayerPrefs.SetInt(CorrectKey, documentLimit);
            PlayerPrefs.SetInt(WrongKey, mistakes);
            PlayerPrefs.SetFloat(DurationKey, Time.unscaledTime - started);
            int correct = documentLimit * columns * rows;
            int score = Mathf.RoundToInt(100f * correct / (correct + mistakes));
            PlayerPrefs.SetInt("VRSurat.Puzzle.Score", score);
            PlayerPrefs.Save();
            ShowResults(score, correct);
        }

        private void ShowResults(int score, int correct)
        {
            ClearHint();
            var canvasRect = (RectTransform)transform;
            foreach (Transform child in canvasRect)
                child.gameObject.SetActive(false);

            var card = new GameObject("Hasil Akhir Puzzle", typeof(RectTransform), typeof(Image));
            var panel = (RectTransform)card.transform;
            panel.SetParent(canvasRect, false);
            panel.sizeDelta = new Vector2(820, 445);
            card.GetComponent<Image>().color = new Color32(18, 56, 99, 255);

            ResultLabel(panel, "PUZZLE SELESAI", 153, 41, FontStyle.Bold);
            ResultLabel(panel, "SKOR AKHIR", 80, 24, FontStyle.Normal);
            ResultLabel(panel, score + " / 100", 22, 55, FontStyle.Bold);
            ResultLabel(panel, $"{documentLimit} surat selesai   ·   {correct} potongan benar   ·   {mistakes} salah posisi",
                -57, 22, FontStyle.Normal);

            var menu = MakeButton(panel, "Kembali ke Menu Utama", new Vector2(410, -367), new Vector2(370, 62));
            menu.image.color = new Color32(25, 128, 112, 255);
            ResultLabel((RectTransform)menu.transform, "Kembali ke Menu Utama", 0, 26, FontStyle.Bold);
            menu.onClick.AddListener(() => SceneManager.LoadScene("Scene01_MainMenu"));
        }

        private void ResultLabel(RectTransform parent, string caption, float y, int size, FontStyle style)
        {
            var label = new GameObject(caption, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.sizeDelta = new Vector2(parent.rect.width, size + 16);
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            label.font = feedback.font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = caption;
        }

        private static bool CanLoad(string scene)
        {
            return !string.IsNullOrWhiteSpace(scene) && Application.CanStreamedLevelBeLoaded(scene);
        }

        private void ShowHint()
        {
            if (locked || remaining <= 0) return;
            ClearHint();
            if (selected < 0 || selected >= slots.Length)
                for (int i = 0; i < shuffled.Length; i++)
                    if (shuffled[i] < slots.Length && pieces[shuffled[i]].gameObject.activeSelf)
                    {
                        selected = shuffled[i];
                        break;
                    }
            hinted = selected;
            remaining--;
            original.enabled = true;
            feedback.text = "Pasang potongan pilihan pada posisi kuning.";
            hintTimer = StartCoroutine(HideHint());
            Refresh();
        }

        private IEnumerator HideHint()
        {
            yield return new WaitForSecondsRealtime(5);
            hintTimer = null;
            ClearHint();
            Refresh();
        }

        private void ClearHint()
        {
            if (hintTimer != null) StopCoroutine(hintTimer);
            hintTimer = null;
            hinted = -1;
            original.enabled = false;
        }

        private void Refresh()
        {
            hintCount.text = $"Hint tersisa  {remaining}/{hintLimit}";
            hint.interactable = !locked && remaining > 0 && hinted < 0;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].image.color = i == hinted ? Gold : Blue;
            }
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].image.color = i == selected ? Cyan : Blue;
            }
        }

        private void ClearPuzzle()
        {
            ClearHint();
            foreach (Transform child in board) Destroy(child.gameObject);
            foreach (Transform child in rack) Destroy(child.gameObject);
            foreach (var texture in generated) Destroy(texture);
            generated.Clear();
        }

        private void OnDestroy()
        {
            foreach (var texture in generated) Destroy(texture);
        }
    }

    /// <summary>
    /// Memantau potongan puzzle yang dibuat runtime.
    /// Menyalakan satu audio saat diambil, dan melaporkan drop di luar slot.
    /// Gerakan/snap tetap dikelola PuzzleDrag dan PuzzleScene.
    /// </summary>
    public sealed class PuzzleDragSound : MonoBehaviour,
        IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public PuzzleScene owner;
        private bool dragging;
        private bool pickupPlayed;
        private bool resultHandled;

        public bool ResultHandled => resultHandled;

        public void OnPointerDown(PointerEventData eventData)
        {
            pickupPlayed = true;
            if (owner != null) owner.PlayPickupSound();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = true;
            resultHandled = false;
            // Fallback jika input XR mengirim BeginDrag tanpa PointerDown.
            if (!pickupPlayed && owner != null) owner.PlayPickupSound();
            pickupPlayed = true;
        }

        // Membiarkan script PuzzleDrag menangani perpindahan potongan.
        public void OnDrag(PointerEventData eventData) { }

        public void MarkResultHandled()
        {
            resultHandled = true;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragging && owner != null)
                owner.CheckDropOutcomeNextFrame(this);
            dragging = false;
            pickupPlayed = false;
        }

        private void OnDisable()
        {
            dragging = false;
            pickupPlayed = false;
        }
    }
}
