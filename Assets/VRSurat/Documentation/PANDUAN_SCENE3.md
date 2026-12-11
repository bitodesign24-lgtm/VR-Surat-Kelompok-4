# Panduan Scene 3: PILIH LEVEL (Unity 6)

## Tujuan
Menambahkan `Scene03_PilihLevel` ke **proyek yang sama** dengan `Scene01_MainMenu` dan `Scene02_PilihGame`. Bukan proyek Unity terpisah. Semua GameObject baru disimpan ke `.unity` sebagai objek yang bisa diedit di **Scene Mode** dan **Hierarchy**.

Scene 3 mengikuti storyboard PRD VR-SURAT halaman 5:

| Level | Warna | Kategori / kotak | Surat | Posisi dalam pengembangan |
|---|---|---:|---:|---|
| Mudah | Hijau | 3 | 5 | Wajib |
| Sedang | Emas | 5 | 7 | Wajib |
| Sulit | Abu gelap | 8 | 10 | Opsional / tantangan |

## Instalasi yang aman

1. Buka proyek lama V3/V4 di Unity, tekan Ctrl+S dalam Edit Mode, lalu **tutup Unity**.
2. Salin/backup folder proyek lama. Ini disarankan karena Scene 2 akan mendapat dua tombol baru.
3. Ekstrak `VR_SURAT_SCENE3_ADDON_UNITY6.zip`.
4. Di folder ekstrak, pilih `Assets` > Copy.
5. Di File Explorer, buka folder **induk proyek Unity lama** yang berisi `Assets`, `Packages`, dan `ProjectSettings`; paste folder `Assets` ke sana. Pilih Merge. **Jangan menghapus Assets lama, jangan membuka ZIP sebagai proyek baru.**
6. Buka proyek lama dengan Unity Hub / Unity 6 (`6000.0.80f1`). Tunggu script dikompilasi. Cek Console: semestinya tidak ada error merah. Jika ada, selesaikan dulu sebelum menjalankan builder.
7. Klik menu atas **VR-SURAT > 06 - BUAT Scene 3 + Hubungkan Scene 2**. Ini otomatis membuat scene 3, menyimpan `.unity`, menambah tombol navigasi pada panel informasi Sorter dan Puzzle di Scene 2 (tanpa regenerate Scene 2), dan menambahkan scene 1–3 ke **File > Build Profiles > Scene List**.
8. Scene 3 otomatis terbuka. Klik tab **Scene** (bukan Game), lalu lihat semua objek di Hierarchy.

## Apa yang berubah dan tidak berubah?

- `Scene01_MainMenu.unity`: **tidak diubah**.
- `Scene02_PilihGame.unity`: hanya ditambah satu tombol `LANJUT - Pilih Level` di panel informasi Sorter dan satu di panel informasi Puzzle. Semua objek kantor dan UI sebelumnya tetap.
- `Assets/VRSurat/Backups/Scene02_PilihGame_sebelum_Scene3.unity`: backup otomatis Scene 2 (jika membuat backup tidak gagal).
- `Scene03_PilihLevel.unity`: file scene baru, lengkap kamera, UI 3D dan environment dari Scene 2. Tersimpan dalam proyek yang sama.
- `Packages`, `ProjectSettings` dan file script lama: **tidak diganti** oleh paket ini.

## Menguji perpindahan scene

1. Di Project buka `Assets/VRSurat/Scenes/Scene01_MainMenu.unity` (double click).
2. Tekan Play, klik **Mulai Game** untuk masuk ke Scene 2.
3. Klik **Sorter** atau **Puzzle**. Info mode muncul.
4. Klik tombol baru **LANJUT PILIH LEVEL** pada panel informasi; Unity beralih ke Scene 3.
5. Pilih **MUDAH**, **SEDANG**, atau **SULIT**.
6. Ringkasan muncul menunjukkan jumlah kotak kategori dan surat. Klik **PILIH LEVEL LAGI** untuk kembali, atau **MULAI LEVEL** untuk melanjutkan.
7. Jika scene gameplay belum ada, `MULAI LEVEL` menampilkan pesan *Gameplay belum dibuat*. Ini perilaku yang disengaja, bukan error.
8. Klik **KEMBALI KE PILIH GAME** untuk kembali ke Scene 2.

## Hierarchy yang diharapkan

```text
Scene03_PilihLevel
├── ENVIRONMENT - Ruang Arsip (salinan editable Scene 2)
│   ├── Lantai, dinding, rak arsip, meja, ...
├── PLAYER - Desktop Preview (XR dapat ditambah nanti)
│   └── Main Camera - Scene 3
└── UI - Scene 3 (semua objek editable)
    ├── PILIH LEVEL - 3 kartu utama
    │   ├── Papan Judul PILIH LEVEL
    │   ├── Subjudul instruksi
    │   ├── LEVEL 1 - MUDAH - 3 kategori 5 surat
    │   ├── LEVEL 2 - SEDANG - 5 kategori 7 surat
    │   ├── LEVEL 3 - SULIT - 8 kategori 10 surat
    │   ├── Kembali - Pilih Game Scene 2
    │   └── Petunjuk WASD dan mouse
    ├── RINGKASAN - Level terpilih
    │   ├── Ringkasan LEVEL MUDAH
    │   ├── Ringkasan LEVEL SEDANG
    │   ├── Ringkasan LEVEL SULIT
    │   ├── Kembali - Pilih Level
    │   └── Mulai Level
    ├── INFO - Scene Gameplay belum dibuat
    └── INDIKATOR - Mode dari Scene 2
```

Panel ringkasan dan info sementara dinonaktifkan di Edit Mode untuk menampilkan panel awal; kamu bisa mencentang kotaknya di Inspector untuk memeriksa dan mengedit sebelum Play.

## Kontrol pada PC

- **W/A/S/D:** bergerak di kantor.
- **Klik kanan tahan + gerakkan mouse:** melihat sekeliling.
- **Klik kiri kartu:** memilih level / menekan tombol.
- **Shift + WASD:** berjalan lebih cepat.
- **Esc:** kembali ke daftar level, atau kembali ke Scene 2.

## Data yang disimpan untuk gameplay nanti

| PlayerPrefs Key | Nilai |
|---|---|
| `VRSurat_SelectedMode` | `Sorter` atau `Puzzle` (Scene 2) |
| `VRSurat_SelectedLevel` | `Mudah` / `Sedang` / `Sulit` |
| `VRSurat_CategoryCount` | `3` / `5` / `8` |
| `VRSurat_LetterCount` | `5` / `7` / `10` |

Jika `Scene04_AnalisisSurat` (Sorter) atau `Scene08_Puzzle` (Puzzle) nantinya sudah dibuat dan didaftarkan ke Scene List, tombol **MULAI LEVEL** akan mengarah ke nama scene tersebut.

## Membuka dan mengedit Scene 3 tanpa Play

Di panel Project, klik `Assets > VRSurat > Scenes` lalu **double click `Scene03_PilihLevel`**. Pastikan tab Scene aktif. Pilih objek di Hierarchy dan ubah `Transform > Position / Rotation / Scale` pada Inspector. Kamu dapat mengedit layout kartu dan ruangan. Simpan dengan Ctrl+S. **Jangan jalankan ulang menu 06** setelah mengedit scene; installer menolak menimpa Scene 3 yang sudah ada.

## Jika ada masalah

- **Menu 06 tidak muncul:** pastikan file `Assets/VRSurat/Editor/VRSuratScene3Builder.cs` benar-benar tersalin; periksa error merah Console.
- **Scene 2 belum ditemukan:** pasang add-on Scene 2 dahulu dan jalankan menu VR-SURAT > 04 di proyek yang sama.
- **Klik Sorter/Puzzle tidak sampai ke Scene 3:** pada Scene 2 harus muncul panel informasi terlebih dulu. Klik tombol baru **LANJUT PILIH LEVEL** pada panel tersebut. Bila tombol tidak ada, tutup Play dan jalankan menu **VR-SURAT > 08 - PERBAIKI Tombol Scene 2 ke Scene 3**.
- **Scene belum ada di Scene List:** buka File > Build Profiles > Scene List; pastikan `Scene01_MainMenu`, `Scene02_PilihGame`, `Scene03_PilihLevel` dicentang. Menu 06 mendaftarkannya otomatis.
- **UI tidak muncul:** periksa orientasi kamera Z positif, panel PILIH LEVEL aktif dan apakah Quad UI aktif. Material dibuat dengan shader Unlit sesuai Built-In/URP.
- **WASD diam:** fokuskan jendela Game, lihat component `VRSuratDesktopMovement` pada `PLAYER` dan periksa Edit > Project Settings > Player > Active Input Handling (Both/Old bila perlu).
- **Tombol Mulai Level belum membuka game:** saat ini memang belum ada Scene gameplay. Pemilihan level tetap tersimpan.

## Lingkup teknis

Add-on ini untuk **desktop preview PC**, tidak memerlukan paket XR tambahan sehingga tidak mengulang masalah error XR sebelumnya. Metode `Press()` pada tombol didesain agar dapat dihubungkan ke XR Interaction Toolkit nanti. Scene 3 **belum** implementasi controller Meta Quest, sistem mengelompokkan surat, puzzle atau Quiz.
