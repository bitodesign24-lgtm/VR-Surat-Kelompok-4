#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Instal bank 30 surat pada SCENE 4 yang SUDAH dibuat oleh menu nomor 12.
/// Tidak mengedit Scene 1-3. Membuat backup Scene 4 sebelum memodifikasinya.
/// Semua surat menjadi objek Quad dengan collider di Hierarchy (editable).
/// </summary>
public static class VRSuratPdf30Installer
{
    private const string Root = "Assets/VRSurat/";
    private const string ScenePath = Root + "Scenes/Scene04_AnalisisSurat.unity";
    private const string TexturePath = Root + "Textures/Scene4/PDF30/";
    private const string MaterialPath = Root + "Generated/Scene4_Materials/PDF30/";
    private static readonly int[] Categories = {
        7,0,1,2,5,3,2,2,3,3,
        4,1,5,6,6,6,3,1,3,7,
        7,4,2,7,0,4,5,4,1,7
    };
    private static readonly string[] Types = {
        "Surat Dinas", "Surat Undangan Rapat", "Surat Permohonan Kerja Sama",
        "Surat Keputusan", "Surat Kuasa", "Surat Pengantar", "Surat Perintah Kerja",
        "Surat Tugas", "Surat Penawaran Barang", "Surat Pesanan Barang",
        "Surat Pemberitahuan", "Surat Permintaan Data", "Surat Konfirmasi",
        "Surat Klarifikasi", "Surat Pengaduan", "Surat Tanggapan Pengaduan",
        "Surat Penagihan", "Surat Permohonan Pembayaran", "Surat Perjanjian Kerja Sama",
        "Surat Rekomendasi", "Surat Keterangan", "Surat Edaran",
        "Surat Peringatan", "Surat Apresiasi", "Surat Undangan Pelatihan",
        "Surat Pengumuman", "Surat Pemberian Izin", "Surat Pembatalan",
        "Surat Permohonan Audiensi", "Surat Pribadi Formal"
    };
    private static readonly string[] GroupNames = {
        "Undangan dan Kegiatan", "Permohonan dan Permintaan", "Keputusan dan Penugasan",
        "Niaga dan Transaksi", "Pemberitahuan dan Edaran", "Konfirmasi dan Wewenang",
        "Pengaduan dan Tanggapan", "Dinas dan Dukungan Formal"
    };

    [MenuItem("VR-SURAT/15 - MASUKKAN 30 Surat PDF ke Scene 4")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play Mode", "Matikan Play sebelum memasukkan bank surat PDF.", "OK");
            return;
        }
        if (!File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Scene 4 belum ada", "Jalankan dulu VR-SURAT > 12 - BUAT Scene 4. Setelah Scene 4 muncul, jalankan menu 15.", "OK");
            return;
        }
        for (int i=1;i<=30;i++)
        {
            string p = TexturePath + "Surat_" + i.ToString("00") + ".png";
            if (!File.Exists(p))
            {
                EditorUtility.DisplayDialog("Dokumen PDF belum lengkap", "Tidak ditemukan: " + p + "\n\nPastikan installer telah menyalin folder Assets yang benar.", "OK");
                return;
            }
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Hindari menimpa perubahan manual bila bank telah dipasang.
        EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        VRSuratScene4Controller manager = UnityEngine.Object.FindFirstObjectByType<VRSuratScene4Controller>();
        if (manager == null || manager.letterCards == null || manager.letterCards.Length == 0 || manager.letterCards[0] == null)
        {
            EditorUtility.DisplayDialog("Data Scene 4 tidak lengkap", "Tidak ditemukan VRSuratScene4Controller beserta setidaknya satu dokumen.\n\nJangan jalankan generator ulang tanpa cadangan. Kirim screenshot Inspector Scene 4.", "OK");
            return;
        }
        if (manager.usePdfLetterBank && manager.letterCards.Length == 30)
        {
            EditorUtility.DisplayDialog("Bank PDF sudah terpasang", "Scene 4 sudah memiliki 30 surat. Perubahan manualmu tidak disentuh.", "OK");
            return;
        }
        try
        {
            string backupDir = Root + "Scenes/Backups/";
            Directory.CreateDirectory(backupDir);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backup = backupDir + "Scene04_Sebelum_30Surat_" + stamp + ".unity";
            File.Copy(ScenePath,backup,false);
            AssetDatabase.Refresh();
            Directory.CreateDirectory(MaterialPath);

            GameObject[] originals = manager.letterCards;
            GameObject first = originals[0];
            Transform parent = first.transform.parent;
            List<GameObject> newCards = new List<GameObject>(30);
            for (int i=0;i<30;i++)
            {
                GameObject card;
                if (i < originals.Length && originals[i] != null) card = originals[i];
                else card = UnityEngine.Object.Instantiate(first,parent,false);
                card.name = "SURAT PDF " + (i+1).ToString("00") + " - " + Types[i];
                card.transform.localPosition = new Vector3(0f,1.00f,-.33f);
                card.transform.localRotation = Quaternion.identity;
                card.transform.localScale = new Vector3(1.45f,1.99f,1f);
                Renderer renderer = card.GetComponent<Renderer>();
                if (renderer == null) throw new Exception("Objek surat tidak memiliki Renderer: " + card.name);
                renderer.sharedMaterial = MaterialFor("Surat_"+(i+1).ToString("00")+".png");
                VRSuratScene4Interactable it = card.GetComponent<VRSuratScene4Interactable>();
                if (it == null) it = card.AddComponent<VRSuratScene4Interactable>();
                it.controller=manager;
                it.type=VRSuratScene4Interactable.TargetType.Document;
                it.categoryId=Categories[i];
                it.CaptureScale();
                card.SetActive(i==0);
                newCards.Add(card);
            }
            manager.letterCards = newCards.ToArray();
            manager.letterCategoryIds=(int[])Categories.Clone();
            manager.usePdfLetterBank=true;
            manager.pdfBankSource="30_Surat_Masuk_Berbagai_Jenis_PT(1).pdf";
            if (manager.categoryBoxes == null || manager.categoryBoxes.Length < 8)
                throw new Exception("Scene 4 harus memiliki 8 kotak kategori untuk mode PDF30.");
            for (int i=0;i<8;i++)
            {
                GameObject box=manager.categoryBoxes[i];
                if (box==null) throw new Exception("Kategori " + i + " kosong.");
                box.name="KATEGORI " + (i+1) + " - " + GroupNames[i];
                Renderer rend=box.GetComponent<Renderer>();
                if (rend==null) throw new Exception("Renderer kategori tidak ditemukan.");
                rend.sharedMaterial=MaterialFor("Kategori_"+i.ToString("00")+".png");
                VRSuratScene4Interactable interactable=box.GetComponent<VRSuratScene4Interactable>();
                if (interactable!=null) interactable.categoryId=i;
            }
            GameObject info=GameObject.Find("Instruksi klik atau drag");
            if (info!=null)
            {
                Renderer ir=info.GetComponent<Renderer>();
                if (ir!=null) ir.sharedMaterial=MaterialFor("Petunjuk_PDF30.png");
            }
            EditorUtility.SetDirty(manager);
            Scene scene=EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Gagal menyimpan scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("[VR-SURAT PDF30] BERHASIL: 30 dokumen PDF dan 8 kategori dipasang di Scene 4. Backup: " + backup);
            EditorUtility.DisplayDialog("BERHASIL - 30 surat PDF", 
                "Bank 30 surat PDF sudah terpasang di Scene 4.\n\n"+
                "• Mudah: 3 kategori / 5 surat\n"+
                "• Sedang: 5 kategori / 7 surat\n"+
                "• Sulit: 8 kategori / 10 surat\n\n"+
                "Klik surat saat Play untuk membacanya lebih besar. Tutup dokumen, lalu pilih kategori.\n\n"+
                "Backup Scene 4: " + backup + "\nScene 1-3 tidak diubah.", "OK");
        }
        catch (Exception e)
        {
            Debug.LogError("[VR-SURAT PDF30] " + e);
            EditorUtility.DisplayDialog("Gagal memasukkan dokumen",e.Message + "\n\nBackup Scene 4 tersedia jika penyalinan sudah dimulai.","OK");
        }
    }

    private static Material MaterialFor(string filename)
    {
        string baseName=Path.GetFileNameWithoutExtension(filename);
        string materialPath=MaterialPath+"PDF30_"+baseName+".mat";
        Material found=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (found!=null) return found;
        string path=TexturePath+filename;
        Texture2D tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex==null) { AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate); tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
        if (tex==null) throw new Exception("PNG tidak bisa diimpor Unity: "+path);
        bool urp=GraphicsSettings.currentRenderPipeline!=null;
        Shader shader=Shader.Find(urp?"Universal Render Pipeline/Unlit":"Unlit/Transparent");
        if (shader==null) shader=Shader.Find("Unlit/Transparent");
        if (shader==null) shader=Shader.Find("Sprites/Default");
        if (shader==null) throw new Exception("Shader Unlit tidak ditemukan. Cek Render Pipeline proyek.");
        Material mat=new Material(shader);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",tex);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",tex);
        if (urp && mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface",1f);
            mat.SetFloat("_Blend",0f);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite",0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue=3000;
        }
        AssetDatabase.CreateAsset(mat,materialPath);
        return mat;
    }
}
#endif
