# VR-SURAT — Scene 7 Game Over (Unity 6.0 / XR Interaction Toolkit 3.0.11)

**Fungsi:** Scene 7 seperti storyboard PRD halaman 7: Game Over, skor, pesan, Mulai Kuis, Menu Utama. Terdapat tombol tambahan Ulangi Level.

## 1. Masukkan paket ke proyek Unity yang SUDAH ADA

1. Hentikan Play dan tekan Ctrl+S di Unity, lalu tutup Unity.
2. Buat cadangan proyek Unity.
3. Ekstrak ZIP lengkap menggunakan Extract All.
4. Jalankan `PASANG_SCENE7_GAMEOVER.bat`.
5. Pada jendela Browse, pilih **folder proyek paling dalam yang berisi Assets, Packages, ProjectSettings**. Jangan pilih folder Assets atau VRSurat.
6. Buka kembali proyek Unity lewat Unity Hub.

Jika file BAT tidak bisa digunakan, salin folder `Assets` dari hasil ekstraksi ke **folder utama proyek Unity**, pilih Gabung/Merge. Folder hasil harus `Assets/VRSurat/Editor/VRSuratScene7Builder.cs`, BUKAN `Assets/VRSurat/Assets/VRSurat/...`.

## 2. Buat Scene 7 (tanpa menimpa scene lain)

- Setelah Console tidak ada error merah, buka menu **VR-SURAT > 20 - BUAT Scene 7 Game Over**.
- Scene otomatis dibuat di `Assets/VRSurat/Scenes/Scene07_GameOver.unity` dan dicentang di File > Build Profiles > Scene List.
- Double-click Scene07_GameOver. Objek `UI - SCENE 7 GAME OVER (SEMUA EDITABLE)` berada di Hierarchy dan dapat diedit sebelum menekan Play.
- Bila file Scene07 sudah ada, builder tidak menimpanya. Menu **22 - BUKA Scene 7 Game Over** untuk membuka.

## 3. Aktifkan Game Over otomatis (opsional, disarankan)

- **VR-SURAT > 21 - HUBUNGKAN Game Over ke Scene 4 dan Puzzle**.
- Ini menambahkan komponen `VRSuratGameOverWatcher` ke objek dengan `VRSuratScene4Controller` pada Scene 4, dan `VRSuratPuzzleController` pada Scene 8.
- Sebelum mengubah Scene 4/8, builder membuat backup di `Assets/VRSurat/Scenes/Backups`.
- Batas awal: Scene 4 Sorter **3 kali salah**; Scene 8 Puzzle **6 kali salah**. Angka tidak ditentukan oleh PRD; ini aturan permainan prototipe yang dapat diganti di Inspector `Max Mistakes` pada `VR Surat Game Over Watcher`.
- Kesalahan yang terhitung mencapai batas akan menyimpan skor dan statistik ke PlayerPrefs, lalu membuka Scene07_GameOver.
- Penghubung menggunakan pembacaan field controller dari versi script add-on VR-SURAT yang sebelumnya dibuat. Jika script gameplay telah dimodifikasi dan nama `totalWrong`/`mistakeCount` berubah, penghubung perlu disesuaikan. Ini tidak mengganti atau mengedit kode controller lama.
- Progres jawaban benar pada Sorter tetap dikendalikan script Sorter yang lama; jawaban salah tidak menambah progres.

## 4. Tombol Game Over

- **MULAI KUIS**: membuka `Scene09_Quiz` hanya jika file tersebut tersedia di Build Profiles > Scene List. Jika belum ada, akan muncul pesan "Scene 9 Kuis belum dibuat". Tombol tidak berpindah ke scene yang salah.
- **MENU UTAMA**: membuka `Scene01_MainMenu`.
- **ULANGI LEVEL**: kembali ke Scene04_AnalisisSurat untuk mode Sorter, atau Scene08_Puzzle untuk mode Puzzle. Pilihan level terakhir tetap disimpan.
- Mouse: Play > klik kiri tombol.
- Controller XR: dengan XR Origin + XR Interaction Manager yang benar, gunakan Select pada tombol 3D (XR Simple Interactable). XR Device Simulator dapat dipakai jika sudah dimasukkan ke Scene 4 sumber.

## 5. Kesesuaian PRD

- Panel GAME OVER dan tombol Mulai Kuis / Menu Utama mengikuti PRD halaman 7.
- FR-09 hasil benar, salah, skor, waktu; FR-10 Retry/Exit.
- Penambahan batas kesalahan bukan isi angka baku PRD dan dapat diubah.
- Scene 9 Kuis belum dibuat oleh paket ini.

## 6. Catatan dan masalah umum

- Game Over tidak muncul: pastikan sudah menjalankan menu 21, scene7 dicentang, dan kesalahan telah mencapai batas.
- Saat membuka Scene7 langsung dari Project sebelum ada hasil bermain, akan tampil Skor Anda: 0 / pratinjau, itu benar.
- Tombol gagal diklik: pastikan Scene7 di Scene List, Game View menerima fokus mouse, dan XR Origin serta simulator tersedia untuk controller.
- Warning atau error sebelumnya dari Scene4/Puzzle, misalnya Rigidbody kinematic Throw On Detach, perlu diperbaiki terpisah.
- Installer hanya menyalin file baru. Tidak mengganti manifest.json atau ProjectSettings.
- Tidak ada Unity Editor yang bisa dipakai untuk uji Play dalam lingkungan pembuatan paket ini; lakukan verifikasi langsung pada Unity 6000.0.80f1.
