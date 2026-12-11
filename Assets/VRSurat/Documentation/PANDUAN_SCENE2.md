# VR-SURAT | Menambahkan Scene 2 ke Scene 1 (Unity 6)

Tujuan: memasang scene **Scene02_PilihGame** di proyek Unity 6 V3/V4 yang sudah berisi **Scene01_MainMenu**. Paket ini **bukan proyek Unity mandiri**. Jangan buka folder patch menggunakan Add project from disk.

## Langkah aman

1. Buka proyek Scene 1, berhenti dari Play Mode, tekan `Ctrl+S`, lalu **tutup Unity**.
2. Buat salinan cadangan folder proyek Scene 1 di File Explorer.
3. Ekstrak ZIP tambahan. Di dalam ZIP terdapat folder `Assets` (dan petunjuk).
4. **Salin folder `Assets` dari ZIP ke folder utama proyek** yang memiliki `Assets`, `Packages`, dan `ProjectSettings`. Pilih merge folder. Jika ditanya penggantian file `VRSuratMenuController.cs`, izinkan; perubahan pada script itu hanya mengarahkan **Mulai Game** ke Scene 2. Jangan sampai menjadi `Assets/Assets`.
5. Buka proyek lamamu dari Unity Hub. Tunggu proses impor script, lalu periksa Console. Jika ada error merah, selesaikan dulu.
6. Di menu atas Unity pilih **VR-SURAT > 04 - BUAT Scene 2 + Hubungkan Scene 1**. Konfirmasi dialog.
7. Unity otomatis membuat `Assets/VRSurat/Scenes/Scene02_PilihGame.unity`, menyalin kelompok **ENVIRONMENT** dari Scene 1 yang ada di proyekmu, membuat kamera dan kartu mode, menyimpan file Scene 2, dan mendaftarkan kedua scene pada Scene List. Scene 1 **tidak dibangun ulang**.
8. Klik tab **Scene**. Di Hierarchy akan ada: `ENVIRONMENT - ... (salinan EDITABLE Scene 1)`, `PLAYER - Desktop Preview`, dan `UI - Scene 2`.
9. Untuk menguji navigasi lengkap, buka `Assets/VRSurat/Scenes/Scene01_MainMenu.unity` (double click), tekan **Play**, lalu klik **Mulai Game**. Scene 2 akan muncul. Klik **Sorter** atau **Puzzle**, lalu tombol **Pilih Mode Lagi** atau **Menu Utama**.
10. Untuk membuka Scene 2 kapan saja saat Edit Mode, double-click `Scene02_PilihGame.unity` atau pilih **VR-SURAT > 05 - Buka Scene 2 (Pilih Game)**.

## Kontrol desktop

- `W/A/S/D`: bergerak; `Shift`: berlari.
- Tahan **klik kanan** lalu geser mouse: lihat sekeliling.
- **Klik kiri** pada card: pilih mode.
- `Esc`: kembali ke pemilihan mode, lalu ke Menu Utama.

## Fitur dan batasan

- Dua mode tersedia sebagai pilihan. Mode terpilih disimpan di `PlayerPrefs` dengan key `VRSurat_SelectedMode`, nilai `Sorter` atau `Puzzle` untuk dipakai Scene 3.
- Scene 2 hanya untuk memilih mode, sesuai storyboard PRD halaman 4. **Gameplay Sorter/Puzzle dan pemilihan level Scene 3 belum dibuat**; kedua kartu menampilkan panel informasi tahap selanjutnya.
- Semua objek tersimpan dalam `.unity` scene dan dapat diedit di Hierarchy/Scene tanpa Play. Saat mengedit Scene 2, jangan mengulang menu 04: membangun ulang Scene 2 akan menimpa perubahan yang sudah kamu buat di Scene 2.
- Paket memberi input mouse/keyboard untuk uji PC. Ini **belum implementasi penuh XR Interaction Toolkit Meta Quest**; controller `Press()` dapat dihubungkan ke XRI di tahap berikutnya.
- Scene1 tidak dihapus atau diganti. **Namun**, installer mengganti file script `VRSuratMenuController.cs` dengan versi kompatibel yang mengarahkan Start ke Scene2. Cadangkan jika sebelumnya mengedit script tersebut sendiri.
- Jika saat Play tombol tidak bisa diklik, periksa **Edit > Project Settings > Player > Other Settings > Active Input Handling**. Pilih `Both` atau `Input Manager (Old)` sesuai proyek.

## Mengatasi kendala

- **Menu VR-SURAT > 04 tidak muncul:** periksa `Assets/VRSurat/Editor/VRSuratScene2Builder.cs`, dan Console merah. Unity tidak memuat menu editor jika script gagal kompilasi.
- **Scene 2 belum muncul:** menu 04 harus dijalankan sekali dalam Edit Mode. Cek folder `Assets/VRSurat/Scenes`.
- **Mulai Game masih menampilkan overlay Scene 1:** periksa apakah `Assets/VRSurat/Scripts/VRSuratMenuController.cs` dari patch sudah mengganti versi lama; cek `File > Build Profiles > Scene List` berisi kedua scene; jalankan menu 04.
- **Gambar UI tak terlihat:** periksa texture `Assets/VRSurat/Textures/Scene2`, pastikan GameObject pada `UI - Scene 2` aktif dan arah kamera menghadap +Z.
- **Tidak bisa WASD:** pastikan `VRSuratDesktopMovement` sudah ada pada Player Scene 2 (otomatis dibuat), dan Game tab sedang fokus.
- **Hindari pink material:** gunakan pipeline sama seperti Scene 1. Shader UI dipilih otomatis untuk Built-in atau URP.

## Tes minimum

1. Scene 1 Play -> Mulai Game -> Scene 2.
2. Scene 2 -> Sorter -> muncul keterangan "MODE SORTER TERPILIH".
3. Pilih mode lagi -> Puzzle -> muncul keterangan Puzzle.
4. Menu Utama -> kembali ke Scene 1.
5. Di luar Play, buka Scene02 dan pilih objek apa pun di Hierarchy, lalu ubah posisi/rotasi/ukuran di Inspector.
