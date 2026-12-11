using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// VR-SURAT Scene 9: 15-question quiz after Game Over. +5/-5 per answer.
/// Uses saved Game Over score as starting score (quiz is score recovery).
/// Answers can be selected with mouse or XR controller via VRSuratQuizXRSelect.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratQuizController : MonoBehaviour
{
    [Header("Camera & panels - editable in Scene Mode")]
    public Camera playerCamera;
    public GameObject questionPanel;
    public GameObject resultPanel;
    [Min(1f)] public float maxClickDistance = 25f;

    [Header("Dynamic display")]
    public TextMesh questionCounter;
    public TextMesh scoreCounter;
    public TextMesh questionText;
    public TextMesh feedbackText;
    public TextMesh timerText;
    public TextMesh resultTitle;
    public TextMesh resultSummary;
    public TextMesh resultDetails;
    public TextMesh resultInfo;
    public VRSuratQuizButton[] options = new VRSuratQuizButton[4];

    private struct Question
    {
        public string text;
        public string a, b, c, d;
        public int correct;
        public Question(string prompt, string a0, string a1, string a2, string a3, int index)
        { text = prompt; a = a0; b = a1; c = a2; d = a3; correct = index; }
        public string GetOption(int index)
        {
            switch (index) { case 0: return a; case 1: return b; case 2: return c; default: return d; }
        }
    }

    // Quiz based on document categories in user's 30-company-letter sample PDF.
    // Keep correct answer private in runtime, not written on the game panel.
    private static readonly Question[] Bank = new Question[]
    {
        new Question("PT Sinar Teknologi Mandiri mengundang peserta rapat evaluasi sistem. Apa jenis suratnya?", "Surat Kuasa", "Surat Undangan Rapat", "Surat Penagihan", "Surat Pengantar", 1),
        new Question("Pimpinan PT Arunika Logistik memberi wewenang staf mengambil dokumen. Ini termasuk...", "Surat Kuasa", "Surat Lamaran", "Surat Peringatan", "Surat Keterangan", 0),
        new Question("PT Maju Perkasa menawarkan komputer dan daftar harga kepada perusahaan. Surat ini disebut...", "Surat Pesanan Barang", "Surat Undangan", "Surat Penawaran Barang", "Surat Tugas", 2),
        new Question("Perusahaan mengajukan pesanan 500 kotak kemasan dan perlengkapan lain. Jenis suratnya...", "Surat Pengaduan", "Surat Dinas", "Surat Kuasa", "Surat Pesanan Barang", 3),
        new Question("Direksi menetapkan seorang penanggung jawab proyek melalui dokumen resmi. Ini adalah...", "Surat Keputusan", "Surat Undangan", "Surat Tanggapan", "Surat Pribadi", 0),
        new Question("Surat yang menyertai pengiriman berkas penawaran kepada bagian pengadaan disebut...", "Surat Edaran", "Surat Pengantar", "Surat Penagihan", "Surat Rekomendasi", 1),
        new Question("Tim teknisi diperintahkan menjalankan pekerjaan pemeriksaan AC. Dokumen tersebut adalah...", "Surat Pengumuman", "Surat Penawaran", "Surat Perintah Kerja", "Surat Keterangan", 2),
        new Question("Dua staf ditugaskan melakukan kunjungan studi oleh perusahaannya. Jenis surat yang tepat...", "Surat Pembatalan", "Surat Pengaduan", "Surat Penagihan", "Surat Tugas", 3),
        new Question("Perusahaan mengabarkan jadwal pemeliharaan jaringan listrik kepada mitra. Ini merupakan...", "Surat Pemberitahuan", "Surat Kuasa", "Surat Pesanan", "Surat Keputusan", 0),
        new Question("PT Data Solusi memohon rekap kebutuhan pelatihan dari mitranya. Surat ini adalah...", "Surat Rekomendasi", "Surat Permintaan Data", "Surat Konfirmasi", "Surat Apresiasi", 1),
        new Question("Perusahaan menyampaikan keluhan tentang kursi rusak dan meja tergores. Ini termasuk...", "Surat Penawaran", "Surat Tugas", "Surat Pengaduan", "Surat Undangan", 2),
        new Question("Perusahaan memberi penjelasan dan rencana perbaikan atas keluhan layanan. Ini adalah...", "Surat Pengumuman", "Surat Edaran", "Surat Pemberian Izin", "Surat Tanggapan Pengaduan", 3),
        new Question("Pengirim mengingatkan pembayaran invoice yang sudah jatuh tempo. Surat tersebut termasuk...", "Surat Penagihan", "Surat Tugas", "Surat Kuasa", "Surat Undangan", 0),
        new Question("Perubahan prosedur kunjungan diberitahukan kepada seluruh mitra kerja. Jenis suratnya...", "Surat Pribadi", "Surat Edaran", "Surat Pengantar", "Surat Penawaran", 1),
        new Question("Perusahaan menilai dan menyarankan seorang calon tenaga administrasi. Ini disebut...", "Surat Konfirmasi", "Surat Pengumuman", "Surat Rekomendasi", "Surat Pesanan", 2),
    };

    private int questionIndex;
    private int quizCorrect;
    private int quizWrong;
    private int startScore;
    private int score;
    private float startTime;
    private bool isAnswerLocked;
    private bool isFinished;
    private VRSuratQuizButton hovered;
    private Coroutine delayRoutine;

    private void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        Restart();
    }

    private void Update()
    {
        if (timerText != null && !isFinished)
        {
            int seconds = Mathf.FloorToInt(Mathf.Max(0f, Time.time - startTime));
            timerText.text = string.Format("WAKTU {0:00}:{1:00}", seconds / 60, seconds % 60);
        }
        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        bool click = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        click = Input.GetMouseButtonDown(0);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            click |= Mouse.current.leftButton.wasPressedThisFrame;
        }
#endif
        VRSuratQuizButton target = null;
        float nearest = maxClickDistance;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, maxClickDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            VRSuratQuizButton button = hit.collider.GetComponent<VRSuratQuizButton>();
            if (button == null || !button.isActiveAndEnabled || !button.gameObject.activeInHierarchy) continue;
            if (hit.distance < nearest) { nearest = hit.distance; target = button; }
        }
        if (target != hovered)
        {
            if (hovered != null) hovered.SetHover(false);
            hovered = target;
            if (hovered != null) hovered.SetHover(true);
        }
        if (click && target != null) target.Press();
    }

    public void Run(VRSuratQuizButton.Command command, int optionIndex)
    {
        switch (command)
        {
            case VRSuratQuizButton.Command.Answer: Answer(optionIndex); break;
            case VRSuratQuizButton.Command.RetryQuiz: Restart(); break;
            case VRSuratQuizButton.Command.MenuUtama: LoadScene("Scene01_MainMenu"); break;
            case VRSuratQuizButton.Command.GameOver: LoadScene("Scene07_GameOver"); break;
            case VRSuratQuizButton.Command.HasilSesi:
                if (Application.CanStreamedLevelBeLoaded("Scene10_HasilSesi"))
                    LoadScene("Scene10_HasilSesi");
                else if (resultInfo != null)
                    resultInfo.text = "Scene 10 belum tersedia. Rekap kuis ditampilkan di panel ini.";
                break;
        }
    }

    private void Restart()
    {
        if (delayRoutine != null) { StopCoroutine(delayRoutine); delayRoutine = null; }
        questionIndex = 0;
        quizCorrect = 0;
        quizWrong = 0;
        startScore = PlayerPrefs.GetInt("VRSurat_GO_Score", 0);
        score = startScore;
        startTime = Time.time;
        isFinished = false;
        isAnswerLocked = false;
        if (resultPanel != null) resultPanel.SetActive(false);
        if (questionPanel != null) questionPanel.SetActive(true);
        ShowQuestion();
    }

    private void ShowQuestion()
    {
        if (questionIndex >= Bank.Length) { Finish(); return; }
        Question q = Bank[questionIndex];
        if (questionCounter != null) questionCounter.text = "KUIS " + (questionIndex + 1) + "/" + Bank.Length;
        if (scoreCounter != null) scoreCounter.text = "SKOR: " + score;
        if (questionText != null) questionText.text = (questionIndex + 1) + ". " + Wrap(q.text, 54);
        if (feedbackText != null) feedbackText.text = "Pilih satu jawaban yang paling tepat.";
        for (int i = 0; i < options.Length && i < 4; i++)
        {
            if (options[i] == null) continue;
            options[i].SetLabel("" + (char)('A' + i) + ". " + q.GetOption(i));
            options[i].ResetView();
        }
        isAnswerLocked = false;
        hovered = null;
    }

    private void Answer(int choice)
    {
        if (isFinished || isAnswerLocked || choice < 0 || choice > 3) return;
        isAnswerLocked = true;
        bool correct = choice == Bank[questionIndex].correct;
        if (correct) { quizCorrect++; score += 5; }
        else { quizWrong++; score -= 5; }
        if (scoreCounter != null) scoreCounter.text = "SKOR: " + score;
        if (feedbackText != null) feedbackText.text = correct ? "BENAR! +5 POIN" : "BELUM TEPAT. -5 POIN";
        if (choice < options.Length && options[choice] != null) options[choice].MarkResult(correct);
        Debug.Log("[VR-SURAT S9] Kuis " + (questionIndex + 1) + "/" + Bank.Length + " " + (correct ? "BENAR" : "SALAH") + ", skor " + score);
        delayRoutine = StartCoroutine(NextAfterDelay());
    }

    private IEnumerator NextAfterDelay()
    {
        yield return new WaitForSeconds(0.9f);
        delayRoutine = null;
        questionIndex++;
        ShowQuestion();
    }

    private void Finish()
    {
        isFinished = true;
        int seconds = Mathf.FloorToInt(Mathf.Max(0f, Time.time - startTime));
        int delta = score - startScore;
        PlayerPrefs.SetInt("VRSurat_Quiz_Valid", 1);
        PlayerPrefs.SetInt("VRSurat_Quiz_Score", score);
        PlayerPrefs.SetInt("VRSurat_Quiz_Correct", quizCorrect);
        PlayerPrefs.SetInt("VRSurat_Quiz_Wrong", quizWrong);
        PlayerPrefs.SetInt("VRSurat_Quiz_Delta", delta);
        PlayerPrefs.SetFloat("VRSurat_Quiz_Seconds", seconds);
        PlayerPrefs.SetInt("VRSurat_Final_Score", score);
        PlayerPrefs.Save();
        if (questionPanel != null) questionPanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(true);
        if (resultTitle != null) resultTitle.text = "KUIS SELESAI!";
        if (resultSummary != null) resultSummary.text = "SKOR AKHIR  " + score;
        if (resultDetails != null) resultDetails.text = "BENAR: " + quizCorrect + "   SALAH: " + quizWrong +
            "\nPEMULIHAN SKOR: " + (delta >= 0 ? "+" : "") + delta +
            "\nWAKTU: " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        if (resultInfo != null) resultInfo.text = "Kamu bisa ulangi kuis atau kembali ke menu utama.";
        Debug.Log("[VR-SURAT S9] Kuis selesai. Nilai akhir " + score);
    }

    private void LoadScene(string name)
    {
        if (Application.CanStreamedLevelBeLoaded(name)) SceneManager.LoadScene(name);
        else
        {
            Debug.LogWarning("[VR-SURAT S9] Scene '" + name + "' belum ada di Build Profiles > Scene List.");
            if (resultInfo != null && resultInfo.gameObject.activeInHierarchy)
                resultInfo.text = "Scene " + name + " belum terdaftar di Scene List.";
            else if (feedbackText != null) feedbackText.text = "Scene " + name + " belum terdaftar.";
        }
    }

    private static string Wrap(string value, int maxColumn)
    {
        string[] words = value.Split(' ');
        System.Text.StringBuilder result = new System.Text.StringBuilder();
        int column = 0;
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i];
            if (column > 0 && column + word.Length + 1 > maxColumn)
            { result.Append('\n'); column = 0; }
            else if (column > 0) { result.Append(' '); column++; }
            result.Append(word);
            column += word.Length;
        }
        return result.ToString();
    }
}
