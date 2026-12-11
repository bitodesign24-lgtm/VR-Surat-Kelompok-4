# Scene 8 — Puzzle Surat (Quest Letter)

Berdasarkan storyboard **S8 Puzzle** pada halaman 8 PRD VR-SURAT. Ini adalah **add-on** untuk proyek Unity yang sebelumnya sudah memiliki Scene 1–4. File `.unity` sengaja dibuat melalui menu Unity Editor agar objek tetap muncul dan editable dalam Hierarchy tanpa Play.

## Isi dan mekanik

- **Bank 30 surat**, sumber dari PDF 30 Surat Masuk Berbagai Jenis PT yang dikirim pengguna. Setiap halaman menjadi satu gambar surat dengan label jenis surat di bagian bawah tidak ditampilkan.
- **Tingkat Mudah:** 4 potongan (2×2), 5 dokumen satu per satu.
- **Sedang:** 6 potongan (2×3), 7 dokumen.
- **Sulit:** 9 potongan (3×3), 10 dokumen.
- Dokumen baru setelah semua potongan tersusun. Skor +10 untuk setiap posisi benar, kesalahan dicatat tapi tidak menambah progres. Di akhir sesi muncul ringkasan skor/waktu.
- **Klik untuk memperbesar surat** melalui tombol LIHAT SURAT UTUH.

## Hubungan scene

Script Scene 3 versi sebelumnya sudah memuat tujuan `Scene08_Puzzle` saat `VRSurat_SelectedMode = Puzzle`. Builder Scene 8 mendaftarkan file ke Scene List tanpa mengubah script Scene 3.

## Pasang

1. Hentikan Play, Ctrl+S, backup dan tutup Unity.
2. Ekstrak ZIP dan jalankan `PASANG_SCENE8_PUZZLE.bat`. Pilih folder **utama** proyek yang memuat Assets, Packages, ProjectSettings. Alternatif: salin folder **Assets** paket ini ke folder **utama** proyek (merge).
3. Buka Unity. Pastikan Console 0 error merah.
4. `VR-SURAT > 17 - BUAT Scene 8 Puzzle (tanpa mengubah Scene 1-4)`.
5. Di Project buka `Assets/VRSurat/Scenes/Scene08_Puzzle.unity` dengan double click. Gunakan tab **Scene** untuk mengedit.
6. Klik menu `VR-SURAT > 19 - CEK Puzzle dan Build Profiles` untuk memverifikasi.

## Kontrol

**Desktop:** klik potongan kemudian klik slot, atau drag & drop menggunakan mouse. Klik LIHAT SURAT UTUH untuk memperbesar.

**VR:** bila XR Interaction Toolkit 3.x tersedia, builder memasang XR Grab Interactable pada potongan dan XR Simple Interactable pada slot dan tombol. Grab dengan Grip, lepas pada slot benar. XR Origin + tangan akan disalin dari Scene 4 **jika sudah disimpan di Scene 4**, tanpa menggandakan kamera desktop sehingga mengurangi masalah dua Audio Listener.

## Hierarchy

```
Scene08_Puzzle
├── ENVIRONMENT (salinan dari Scene 4)
├── XR Origin (jika tersedia dan sudah disimpan di Scene 4)
├── XR Device Simulator (jika disimpan pada Scene 4)
└── UI - SCENE 8 PUZZLE (EDITABLE)
    ├── GAMEPLAY - Papan dan Potongan
    │   ├── BAKI POTONGAN ACAK
    │   │   └── POTONGAN SURAT - 9 objek editable
    │   ├── PAPAN PENYUSUNAN
    │   │   └── SLOT - masing-masing punya ID
    │   ├── TOMBOL PUZZLE
    │   └── JUDUL DAN PROGRES
    ├── PREVIEW SURAT UTUH (BUKA TUTUP)
    └── HASIL PUZZLE
```

## Jika bermasalah

- **Scene08 tidak muncul:** jalankan menu 17, lalu cek 19; jangan Add Project from Disk.
- **Scene 3 menampilkan belum tersedia:** cek Build Profiles > Scene List dan pastikan Scene08 dicentang.
- **Tangan tidak terlihat:** simpan XR Origin dan tangan di Scene04 dulu lalu buat Scene08; bila Scene08 sudah ada, tambahkan prefab XR Origin manual agar edit Scene08 tidak ditimpa.
- **XR Grab tidak ada:** cek XR Interaction Toolkit 3.0.11 dan Console. Untuk desktop input tetap tersedia.
- **Surat putih:** periksa folder Resources/PuzzleLetters/Surat_01.png sampai Surat_30.png serta material di Generated/Scene08_Materials.
- **Duplikasi Audio Listener:** pastikan satu kamera saja aktif dalam scene.

Paket disusun dan diperiksa secara statis, belum menjalankan Unity Editor untuk pengujian langsung.
