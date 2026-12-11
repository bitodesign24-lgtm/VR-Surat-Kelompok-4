# SCENE 4 — 30 SURAT PDF MILIKMU

Paket ini menambahkan **30 halaman surat dari PDF yang diunggah pengguna** sebagai **30 objek 3D editable** dalam Scene04_AnalisisSurat.unity.

## INSTALASI

1. Tutup Unity setelah menyimpan semua scene (Ctrl+S). Buat backup proyek.
2. Ekstrak ZIP, jalankan `PASANG_SCENE4_30_SURAT.bat`.
3. Pilih folder utama proyek Unity (folder yang berisi `Assets`, `Packages`, `ProjectSettings`). Jangan pilih `Assets`.
4. Buka kembali Unity. Jika belum ada `Scene04_AnalisisSurat` jalankan `VR-SURAT > 12 - BUAT Scene 4 (Analisis Surat) + Hubungkan Scene 3`.
5. Jalankan `VR-SURAT > 15 - MASUKKAN 30 Surat PDF ke Scene 4`. Jangan jalankan menu 12 lagi setelah mengedit Scene 4.
6. Buka `Assets/VRSurat/Scenes/Scene04_AnalisisSurat.unity`. Lihat Hierarchy > UI - Scene 4 > GAMEPLAY > DOKUMEN SURAT. Ada 30 objek.
7. Uji dari Scene 3 mode Sorter: klik **MULAI LEVEL**. Buka surat untuk membaca zoom, tutup, lalu pilih kategori.

## PERILAKU GAME

- Mudah = 3 kategori, 5 surat dari kumpulan yang sesuai.
- Sedang = 5 kategori, 7 surat.
- Sulit = 8 kategori, 10 surat.
- Setiap sesi mengambil sampel acak dari bank 30 surat; tidak semua 30 ditampilkan dalam satu sesi.
- Minimal satu surat mewakili tiap kategori aktif.
- Jawaban salah tidak menambah progres; jawaban benar lanjut surat berikutnya.
- Klik dokumen saat Play = tampilan baca yang bisa di-scroll, bukan operasi drag saat mode PDF30. Klik TUTUP/ESC, lalu klik kotak kategori. Mode mouse; XR Meta Quest belum terintegrasi penuh.

## PENTING: JENIS SURAT DAN KATEGORI

**Teks label `Jenis surat:` di bagian bawah PDF dihilangkan HANYA dari gambar yang dipakai dalam game**, agar jawaban tidak langsung terlihat. PDF asli pengguna **tidak diubah**.

Daftar kategori permainan adalah pengelompokan materi pedagogis yang dibuat untuk menjaga persyaratan 3/5/8 kotak dari PRD. **Kategori ini bukan nama jenis surat persis sebagaimana di PDF**. Harus disetujui pengajar sebelum menjadi kunci evaluasi resmi.

0. Undangan dan kegiatan (2 surat)
1. Permohonan dan permintaan (4 surat)
2. Keputusan dan penugasan (4 surat)
3. Niaga dan transaksi (5 surat)
4. Pemberitahuan dan edaran (4 surat)
5. Konfirmasi dan wewenang (3 surat)
6. Pengaduan dan tanggapan (3 surat)
7. Dinas dan dukungan formal (5 surat)

Rincian label asli dan pengelompokan masing-masing dokumen tersedia di `Assets/VRSurat/Textures/Scene4/PDF30/metadata_30_surat.json`. Jika dosen meminta kategori yang berbeda, ubah array `Categories` di `Assets/VRSurat/Editor/VRSuratPdf30Installer.cs` sebelum memasang, dan label kategori PNG bersangkutan.

## KEAMANAN EDIT SCENE

- Installer Windows membackup file kode lama ke `<folder proyek>/VRSurat_PDF30_FileBackups` sebelum mengganti.
- Menu Unity nomor 15 membackup **Scene04_AnalisisSurat.unity** di `Assets/VRSurat/Scenes/Backups`.
- Scene 1-3 tidak diedit oleh menu 15.
- Jangan jalankan ulang generator scene 12 setelah melakukan perubahan manual pada Scene 4.
- Setiap objek surat dapat diedit (position/rotation/scale/material) pada Scene View melalui Hierarchy.

## BATASAN

Tidak dapat menjalankan Unity Editor di lingkungan pembuatan paket, sehingga belum bisa memastikan error-free pada instalasi lokal. Bila ada error, kirim screenshot Console dan Hierarchy. Script ini menargetkan Unity 6.0 (6000.0.80f1) mengikuti proyek sebelumnya.
