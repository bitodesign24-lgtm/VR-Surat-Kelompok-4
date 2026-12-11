# Scene 9 — Kuis VR-SURAT

Sesuai storyboard PRD halaman 9: **Quiz 1/15** dan skor, pertanyaan 4 opsi untuk memulihkan skor setelah Game Over. Paket membuat 15 soal berdasarkan contoh surat dalam PDF `30_Surat_Masuk_Berbagai_Jenis_PT(1).pdf` (kategori, bukan menjiplak teks panjang dokumennya).

## Pemasangan

1. Simpan pekerjaan dan tutup Unity; buat salinan cadangan folder proyek.
2. Ekstrak ZIP, jalankan `PASANG_SCENE9_KUIS.bat` (pilih root proyek berisi `Assets`, `Packages`, `ProjectSettings`).
3. Buka proyek V3 yang sama di Unity 6.0.80f1.
4. Periksa Console tidak ada error merah.
5. Jalankan **VR-SURAT > 24 - BUAT Scene 9 Kuis**.
6. Cek Build Profiles > Scene List: `Scene07_GameOver` dan `Scene09_Quiz` dicentang.
7. Mulai dari Scene 7, Play, klik Mulai Kuis. Boleh buka Scene 9 sendiri dengan **VR-SURAT > 25 - BUKA Scene 9 Kuis**.

## Interaksi

- Klik kiri mouse pada jawaban A-D; atau XR Select pada masing-masing objek 3D bila XR berjalan.
- Pertanyaan maju otomatis 0,9 detik setelah memilih jawaban, dengan feedback hijau/merah.
- Benar +5, salah -5. Skor awal berasal dari `VRSurat_GO_Score` Scene 7 untuk pemulihan skor.
- Selesai 15 soal: ringkasan dalam Scene 9 beserta tombol ulangi kuis, menu utama dan opsi lanjut Scene 10. Scene 10 belum dibuat, maka tombol itu hanya memberi keterangan.

## Struktur Hierarchy

`UI - SCENE 9 KUIS (SEMUA EDITABLE)` berisi dua grup:
`KUIS - 15 SOAL PILIHAN GANDA` dan `HASIL KUIS - SELESAI`.
`VRSuratQuizController` pada grup utama; tombol memiliki `BoxCollider`, `VRSuratQuizButton` serta `XRSimpleInteractable` dan `VRSuratQuizXRSelect` bila XR tersedia.

## Hal penting

- Jangan jalankan menu nomor 24 lagi setelah mengedit Scene 9: builder menolak menimpa scene yang sudah ada.
- Tidak perlu memodifikasi atau membangun ulang Scene 7. Script `VRSuratGameOverController` yang sudah ada memang menargetkan `Scene09_Quiz`.
- Bila tombol Game Over tidak bereaksi, periksa Build Profiles, tampilan UI, dan `VRSuratGameOverButton` pada tombolnya.
- Belum dilakukan uji menjalankan Unity Editor di lingkungan pembuatan. Validasi di komputer pengguna diperlukan.
