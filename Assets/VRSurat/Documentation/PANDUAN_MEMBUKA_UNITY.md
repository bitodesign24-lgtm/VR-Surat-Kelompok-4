# VR-SURAT Scene 1 — Unity 6 (V3: Physics + Audio FIX)

## PENYEBAB ERROR SEBELUMNYA

Dalam dua ZIP awal, `Packages/manifest.json` berisi `{"dependencies":{}}`,
sehingga modul bawaan **Audio** dan **Physics** tidak diaktifkan.
Itu menimbulkan CS0103 `AudioListener`, `Physics`, `QueryTriggerInteraction`,
dan CS1069 `RaycastHit` ketika Unity 6 mengompilasi script menu.

Di **V3**, manifest sudah diperbaiki dengan `com.unity.modules.audio`,
`com.unity.modules.physics`, `com.unity.modules.imageconversion`, `imgui`,
`ui`, `uielements`, dan `jsonserialize`, semuanya `1.0.0`.
Tidak ada ketergantungan XR sebelum tahap integrasi Meta Quest.

## CARA BUKA BARU

1. TUTUP Unity proyek sebelumnya. Jangan ekstrak ZIP baru di atas folder lama.
2. Ekstrak `VR_SURAT_Scene1_Unity6_V3.zip` ke folder baru.
3. Di Unity Hub: `Add > Add project from disk`. Pilih folder yang berisi `Assets/`, `Packages/`, `ProjectSettings/`.
4. Pilih Unity Editor `6000.0.80f1` yang kamu pakai.
5. Setelah masuk Unity, tunggu semua proses import/compile.
6. Pembuat Scene 1 akan mencoba membuat file `.unity` secara otomatis.
7. Jika tab masih `Untitled`, pilih **VR-SURAT > 01 - Buat atau Perbarui Scene 1 (Menu Utama)**.
8. Buka `Assets/VRSurat/Scenes/Scene01_MainMenu.unity` jika belum terbuka.
9. Klik tab **Scene**, bukan Game, kemudian perluas Hierarchy di kiri.

## HIERARCHY

Scene01_MainMenu
- `ENVIRONMENT - Ruang Kantor dan Arsip`
  - Lantai, dinding, rak arsip, meja, kursi, tanaman, dekorasi, lampu
- `PLAYER - XR Rig Root (Meta Quest Ready)`
  - `Main Camera - Tampilan Pemain` (kamera desktop saat ini)
- `UI - Menu 3D (tombol raycast)`
  - `HOME - Menu Utama` : papan judul dan tombol
  - `OVERLAY - Panel Lanjutan` : panel Pilih Game, Pengaturan, Cara Main

Objek bisa dilihat dan diedit **di Scene Mode sebelum menekan Play**.
Jika ingin menampilkan panel yang nonaktif dalam Scene Mode, aktifkan
GameObject `OVERLAY` di Inspector, lalu nonaktifkan `HOME`.
Kembalikan statusnya agar tampilan menu awal normal saat Play.

## UJI TOMBOL DI UNITY

Klik tab Game, tekan Play, klik tombol dengan mouse:
- Mulai Game > Pilih Sorter / Puzzle (placeholder Scene 2)
- Pengaturan > nyalakan/matikan audio
- Cara Main > tutorial
- Kembali > Main Menu

**Perhatian:** Unity 6 Editor tidak tersedia di lingkungan pembuat paket.
Isi paket telah diperiksa secara statis, bukan diklaim sudah dijalankan
di Unity Editor. Integrasi Meta Quest XR Interaction Toolkit belum dilakukan.

## PERBAIKAN LANGSUNG FOLDER LAMA (TANPA EKSTRAK ZIP BARU)

Jika mau menggunakan proyek V2 yang sudah ada: tutup Unity, lalu ganti
file `<folder proyek>/Packages/manifest.json` dengan `manifest.json`
dari V3 (atau isi dari `PATCH_MANIFEST/manifest.json` yang disertakan
terpisah). Hapus `Packages/packages-lock.json` lama jika diperlukan.
Buka Unity kembali, tunggu kompilasi, pilih menu `VR-SURAT > 01`.
