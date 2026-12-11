
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scene 9 - Quiz Baru VR-SURAT.
/// Mendukung suara klik jawaban, benar, dan salah.
/// Sistem soal, skor, dan navigasi tetap dipertahankan.
/// </summary>
[DisallowMultipleComponent]
public sealed class VRSuratQuizBaruController : MonoBehaviour
{
    [Serializable]
    public class Soal
    {
        [TextArea(2, 5)]
        public string pertanyaan;

        public string[] jawaban = new string[4];

        [Range(0, 3)]
        public int kunciJawaban;
    }

    [Header("Bank soal dapat diedit dari Inspector")]
    public List<Soal> daftarSoal = new List<Soal>();

    [Header("Panel editable")]
    public GameObject panelPertanyaan;
    public GameObject panelHasil;

    [Header("Teks pada panel soal")]
    public Text teksNomor;
    public Text teksSkor;
    public Text teksPertanyaan;
    public Text teksFeedback;
    public Text teksWaktu;
    public Button[] tombolJawaban = new Button[4];
    public Text[] teksJawaban = new Text[4];

    [Header("Gambar status jawaban")]
    public Sprite gambarNormal;
    public Sprite gambarBenar;
    public Sprite gambarSalah;

    [Header("Teks panel hasil")]
    public Text teksHasilJudul;
    public Text teksSkorAkhir;
    public Text teksRincian;

    // AUDIO BARU
    [Header("AUDIO QUIZ SCENE 9")]
    public AudioSource audioSource;
    public AudioClip suaraKlik;
    public AudioClip suaraBenar;
    public AudioClip suaraSalah;

    [Range(0f, 1f)]
    public float volumeAudio = 0.8f;

    private int nomor;
    private int skorAwal;
    private int skor;
    private int benar;
    private int salah;

    private float waktuMulai;
    private bool terkunci;
    private bool selesai;

    private Coroutine tugasBerikutnya;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
        }
    }

    private void Start()
    {
        MulaiUlang();
    }

    private void Update()
    {
        if (selesai || teksWaktu == null)
            return;

        int detik = Mathf.FloorToInt(
            Mathf.Max(0f, Time.time - waktuMulai)
        );

        teksWaktu.text = string.Format(
            "WAKTU {0:00}:{1:00}",
            detik / 60,
            detik % 60
        );
    }

    // MEMUTAR SOUND EFFECT
    private void PutarAudio(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volumeAudio);
    }

    public void MulaiUlang()
    {
        if (tugasBerikutnya != null)
        {
            StopCoroutine(tugasBerikutnya);
            tugasBerikutnya = null;
        }

        nomor = 0;
        benar = 0;
        salah = 0;

        skorAwal = PlayerPrefs.GetInt(
            "VRSurat_GO_Score", 0
        );

        skor = skorAwal;
        waktuMulai = Time.time;

        selesai = false;
        terkunci = false;

        if (panelHasil != null)
            panelHasil.SetActive(false);

        if (panelPertanyaan != null)
            panelPertanyaan.SetActive(true);

        TampilkanSoal();
    }

    private void TampilkanSoal()
    {
        if (daftarSoal == null ||
            nomor >= daftarSoal.Count)
        {
            AkhiriKuis();
            return;
        }

        var s = daftarSoal[nomor];

        if (teksNomor != null)
            teksNomor.text =
                "KUIS " + (nomor + 1) +
                "/" + daftarSoal.Count;

        if (teksSkor != null)
            teksSkor.text = "SKOR: " + skor;

        if (teksPertanyaan != null)
            teksPertanyaan.text =
                (nomor + 1) + ". " + s.pertanyaan;

        if (teksFeedback != null)
            teksFeedback.text =
                "Pilih satu jawaban yang paling tepat.";

        for (int i = 0; i < 4; i++)
        {
            string opsi =
                s.jawaban != null &&
                i < s.jawaban.Length
                ? s.jawaban[i]
                : "";

            if (teksJawaban != null &&
                i < teksJawaban.Length &&
                teksJawaban[i] != null)
            {
                teksJawaban[i].text =
                    ((char)('A' + i)) + ". " + opsi;
            }

            if (tombolJawaban != null &&
                i < tombolJawaban.Length &&
                tombolJawaban[i] != null)
            {
                tombolJawaban[i].interactable = true;

                var image =
                    tombolJawaban[i].GetComponent<Image>();

                if (image != null &&
                    gambarNormal != null)
                {
                    image.sprite = gambarNormal;
                }
            }
        }

        terkunci = false;
    }

    // DIPANGGIL SAAT PEMAIN MENGKLIK JAWABAN
    public void PilihJawaban(int indeks)
    {
        if (selesai ||
            terkunci ||
            daftarSoal == null ||
            nomor >= daftarSoal.Count ||
            indeks < 0 ||
            indeks > 3)
        {
            return;
        }

        terkunci = true;

        // AUDIO KLIK BERBUNYI SEKALI
        PutarAudio(suaraKlik);

        bool benarSekarang =
            indeks == daftarSoal[nomor].kunciJawaban;

        if (benarSekarang)
        {
            benar++;
            skor += 5;
        }
        else
        {
            salah++;
            skor -= 5;
        }

        if (teksSkor != null)
            teksSkor.text = "SKOR: " + skor;

        if (teksFeedback != null)
        {
            teksFeedback.text = benarSekarang
                ? "BENAR!  +5 POIN"
                : "BELUM TEPAT  -5 POIN";
        }

        if (tombolJawaban != null)
        {
            for (int i = 0; i < tombolJawaban.Length; i++)
            {
                if (tombolJawaban[i] == null)
                    continue;

                tombolJawaban[i].interactable = false;

                if (i == indeks)
                {
                    var image =
                        tombolJawaban[i].GetComponent<Image>();

                    if (image != null)
                    {
                        image.sprite = benarSekarang
                            ? gambarBenar
                            : gambarSalah;
                    }
                }
            }
        }

        Debug.Log(
            "[VR-SURAT QUIZ BARU] Soal " +
            (nomor + 1) + " " +
            (benarSekarang ? "BENAR" : "SALAH") +
            ", skor=" + skor
        );

        tugasBerikutnya = StartCoroutine(
            TundaSoalBerikut(benarSekarang)
        );
    }

    private IEnumerator TundaSoalBerikut(
        bool benarSekarang)
    {
        // Jeda agar audio klik terdengar lebih dahulu.
        yield return new WaitForSeconds(0.15f);

        // AUDIO BENAR ATAU SALAH
        if (benarSekarang)
            PutarAudio(suaraBenar);
        else
            PutarAudio(suaraSalah);

        Debug.Log(
            "[AUDIO QUIZ] " +
            (benarSekarang ? "BENAR" : "SALAH")
        );

        // Total jeda soal tetap sekitar 1.1 detik.
        yield return new WaitForSeconds(0.95f);

        tugasBerikutnya = null;
        nomor++;

        TampilkanSoal();
    }

    private void AkhiriKuis()
    {
        selesai = true;

        float lama = Mathf.Max(
            0f, Time.time - waktuMulai
        );

        int selisih = skor - skorAwal;

        PlayerPrefs.SetInt("VRSurat_Quiz_Valid", 1);
        PlayerPrefs.SetInt("VRSurat_Quiz_Score", skor);
        PlayerPrefs.SetInt("VRSurat_Quiz_Correct", benar);
        PlayerPrefs.SetInt("VRSurat_Quiz_Wrong", salah);
        PlayerPrefs.SetInt("VRSurat_Quiz_Delta", selisih);
        PlayerPrefs.SetFloat("VRSurat_Quiz_Seconds", lama);
        PlayerPrefs.SetInt("VRSurat_Final_Score", skor);

        PlayerPrefs.Save();

        if (panelPertanyaan != null)
            panelPertanyaan.SetActive(false);

        if (panelHasil != null)
            panelHasil.SetActive(true);

        if (teksHasilJudul != null)
            teksHasilJudul.text = "KUIS SELESAI!";

        if (teksSkorAkhir != null)
            teksSkorAkhir.text = "SKOR AKHIR  " + skor;

        int detik = Mathf.FloorToInt(lama);

        if (teksRincian != null)
        {
            teksRincian.text =
                "Benar: " + benar +
                "     Salah: " + salah +
                "\nPerubahan skor: " +
                (selisih >= 0 ? "+" : "") +
                selisih +
                "\nWaktu: " +
                (detik / 60).ToString("00") +
                ":" +
                (detik % 60).ToString("00");
        }
    }

    public void KembaliGameOver()
    {
        BukaScene("Scene07_GameOver");
    }

    public void KembaliMenuUtama()
    {
        BukaScene("Scene01_MainMenu");
    }

    private void BukaScene(string nama)
    {
        if (Application.CanStreamedLevelBeLoaded(nama))
        {
            SceneManager.LoadScene(nama);
        }
        else
        {
            Debug.LogWarning(
                "[VR-SURAT QUIZ BARU] " +
                nama +
                " belum masuk Build Profiles > Scene List."
            );
        }
    }
}
