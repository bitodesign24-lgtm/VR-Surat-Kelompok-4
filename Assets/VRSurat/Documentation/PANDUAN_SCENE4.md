# VR-SURAT — Scene 4: Analisis Surat (Unity 6)

Add-on ini **hanya menambahkan** `Scene04_AnalisisSurat.unity` ke proyek Unity yang telah memiliki Scene 1, Scene 2, Scene 3. Semua objek terlihat dan bisa diedit di tab Scene/Hierarchy. Tidak mengganti file scene sebelumnya.

## Cara paling gampang (Windows)

1. **Matikan Play**, simpan scene (`Ctrl+S`), **tutup Unity**, dan cadangkan folder proyek.
2. Ekstrak ZIP di Windows (jangan jalankan di dalam ZIP).
3. Klik dua kali `PASANG_SCENE4.bat`; pada dialog pilih **folder utama proyek Unity**, yaitu folder paling dalam yang berisi `Assets`, `Packages`, dan `ProjectSettings`. Installer akan menyalin file **hanya** ke `Assets/VRSurat/...`.
4. Buka Unity Hub, pilih proyek **yang sama** dengan Scene 1–3.
5. Tunggu impor selesai, Console harus tidak memiliki error merah.
6. Klik menu `VR-SURAT > 12 - BUAT Scene 4 (Analisis Surat) + Hubungkan Scene 3`.
7. Klik tab **Scene**. `Scene04_AnalisisSurat` tersedia di `Assets > VRSurat > Scenes` dan dapat diedit lewat Hierarchy.
8. Jika hendak melihat scene lagi, pilih `VR-SURAT > 13 - Buka Scene 4`.

## Cara manual jika .bat tidak bisa dijalankan

1. Ekstrak ZIP.
2. Salin folder **Assets** dari dalam ZIP ke **folder utama proyek Unity** (sejajar dengan `Packages` dan `ProjectSettings`), pilih **merge** bila diminta.
3. JANGAN memasukkan ZIP atau folder bernama `Assets Scene 4` ke `Assets/VRSurat`; hasil yang benar adalah `Assets/VRSurat/Editor/VRSuratScene4Builder.cs` dan `Assets/VRSurat/Textures/Scene4/...`.
4. Lanjutkan dengan langkah 4–8 di atas.

## Alur uji (desktop)

- `Scene01_MainMenu` → tombol **Mulai Game** → `Scene02_PilihGame`.
- Pilih **Sorter** → **Lanjut Pilih Level** → `Scene03_PilihLevel`.
- Pilih **Mudah/Sedang/Sulit** → **Mulai Level** → `Scene04_AnalisisSurat`.
- Klik gambar **surat** → klik kotak kategori. Atau tahan klik kiri surat, seret ke kotak tujuan, lalu lepaskan.
- **Benar**: feedback hijau, progres +1, skor +10, lanjut ke surat berikutnya. **Salah**: feedback merah, progres tetap, boleh coba lagi.
- Setelah surat pada level selesai, layar **Hasil Sesi** menampilkan skor, akurasi, benar, salah, dan durasi; ada tombol ulangi dan menu utama.

### Jumlah level

| Level | Kategori | Surat |
|---|---:|---:|
| Mudah | 3 | 5 |
| Sedang | 5 | 7 |
| Sulit | 8 | 10 |

Kategori latihan: Dinas, Pribadi, Niaga, Sosial, Lamaran, Undangan, Kuasa, Perjanjian. Isi surat adalah **contoh latihan buatan untuk game**, bukan kunci atau konten resmi guru. Review bersama pengajar sebelum ujian.

### Kode Input

- **Klik kiri** surat, lalu klik kategori untuk mengarsipkan.
- **Tahan klik kiri** pada surat, seret dan lepaskan di kotak kategori untuk drag-drop desktop.
- **WASD** berjalan dan **klik kanan + gerak mouse** melihat sekeliling, mengikuti kontrol Scene 1–3.
- **Esc** kembali ke Scene 3.

### Hal yang perlu diperhatikan

- Add-on ini untuk **mode Sorter**. Mode Puzzle pada Scene 3 mencari `Scene08_Puzzle` yang belum termasuk paket ini.
- Kontrol XR/Meta Quest belum dipasang di scene ini. `VRSuratScene4Interactable.Press()` siap disambungkan melalui XR Interaction Toolkit pada tahap VR berikutnya, tetapi saat ini gameplay desktop yang diimplementasikan.
- UI surat dan label kategori dibuat sebagai **tekstur PNG pada Quad 3D**, sehingga tampilan dan Collider dapat dipindah/diedit lewat Inspector. Untuk mengubah tulisan isi surat, edit gambar `Assets/VRSurat/Textures/Scene4/s4_letter_XX.png` lalu impor kembali.
- Generator **tidak akan menimpa** file `Scene04_AnalisisSurat.unity` apabila sudah dibuat. Jangan hapus file tersebut jika sudah mengedit objek.
- Tidak ada Scene 5–10 di paket ini. Feedback benar/salah dan hasil akhir masih ditangani di dalam Scene 4 (prototipe). Nantinya dapat dipisahkan ke scene tersendiri.
- Jika Scene 4 belum bisa dibuka dari Scene 3, cek `File > Build Profiles > Scene List`; pastikan `Scene04_AnalisisSurat` terdaftar dan dicentang.

## Objek di Hierarchy Scene 4

```text
Scene04_AnalisisSurat
├── ENVIRONMENT - Kantor Arsip (salinan editable Scene 3)
├── PLAYER - Desktop Preview (VR belum diaktifkan)
│   └── Main Camera - Scene 4
└── UI - Scene 4 (semua objek editable)
    ├── GAMEPLAY - Surat, kotak, dan tombol
    │   ├── KOTAK KATEGORI - aktif sesuai level
    │   │   └── Kategori 1 ... 8
    │   ├── DOKUMEN SURAT - 10 surat editable
    │   │   └── SURAT 01 ... 10
    │   ├── PAPAN INFORMASI - Judul & instruksi
    │   └── NAVIGASI - Kembali / Ulangi
    ├── FEEDBACK - Benar dan Salah
    └── HASIL SESI - tampil setelah semua benar
```

**Catatan teknis:** `Awake()` akan membaca `VRSurat_SelectedLevel` yang sebelumnya disimpan Scene 3. Jika Scene 4 dibuka **langsung** lewat Play tanpa pilihan sebelumnya, level default adalah Mudah. Scene 4 belum bisa diuji melalui Unity Editor di lingkungan pembuat paket, jadi mohon cek Console saat impor dan Play.
