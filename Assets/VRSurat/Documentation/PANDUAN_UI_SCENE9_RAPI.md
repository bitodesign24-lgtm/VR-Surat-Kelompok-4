# VR-SURAT — Perapian UI Scene09_Quiz (Unity 6.0)

Perbaikan untuk tampilan kuis yang berantakan dan font terlalu besar.

## Pemasangan

1. Save pekerjaan, Stop Play dan tutup Unity. Backup proyek Unity dahulu.
2. Extract All ZIP; jalankan `PASANG_UI_KUIS_RAPI.bat`.
3. Pilih **folder UTAMA proyek** yang berisi `Assets`, `Packages`, dan `ProjectSettings` (bukan folder Assets).
4. Buka kembali Unity dan pastikan tidak ada error compiler merah.
5. Jalankan **VR-SURAT > 28 - RAPIKAN UI Scene 9 Kuis (backup otomatis)**.
6. Klik dua kali `Assets/VRSurat/Scenes/Scene09_Quiz.unity`, tekan Play, lalu tes jawaban A-D.

## Apa yang diperbaiki?

- Panel header, pertanyaan, empat jawaban, info jawaban, timer, dan tombol kembali ditata dengan koordinat lokal ke papan.
- `VRSuratQuizTextSizer` menyesuaikan skala teks 3D setiap kali pertanyaan atau pilihan berubah.
- Script utama `VRSuratQuizController` tidak diganti: tetap 15 soal; skor benar +5, salah -5; hasil kuis, penyimpanan skor PlayerPrefs.
- Komponen tombol tetap memakai `VRSuratQuizButton` dan `VRSuratQuizXRSelect` untuk XR bila tersedia.
- Panel hasil kuis ditata ulang; tombol **Lihat Hasil Sesi** tidak dibuat karena Scene 10 belum ada.
- Tidak mengubah lingkungan kantor, XR Origin, Scene 1-4, 7 atau 8.

## Cadangan & Pemulihan

- Sebelum perapian, scene asli disalin ke `Assets/VRSurat/Scenes/Backups/Scene09_Quiz_SebelumRapi_YYYYMMDD_HHMMSS.unity`.
- Jika perlu mengembalikan scene, tutup Unity, backup scene saat ini, lalu salin file backup tersebut ke `Assets/VRSurat/Scenes/Scene09_Quiz.unity` (nama harus sama) sambil mempertahankan file `.meta` scene utama.
- Jika UI belum pas, menekan menu 28 lagi membuat backup baru dan membangun ulang UI (soal dan script inti tidak diubah).

## Catatan

- Perlu diuji di Unity Editor. Solusi menggunakan TextMesh 3D agar tombol tetap dapat dipilih via Physics raycast/XR.
- Untuk XR Quest, pengujian interaksi membutuhkan controller, input, XR Interaction Manager dan ray/near interactor yang berfungsi.
- Jika font masih blur di Game View, periksa resolusi Game View dan render scale, bukan mengubah script kuis.
