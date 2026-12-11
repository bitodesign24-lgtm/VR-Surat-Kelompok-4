#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Menu 17: buat Scene08_Puzzle di proyek Scene 1-4 milik pengguna.
/// Tidak pernah mengubah file Scene01-04. Scene08 dibuat di Editor dan disimpan sebagai .unity.
/// Semua potongan, slot dan tombol ada di Hierarchy sebelum Play.
/// </summary>
public static class VRSuratScene8PuzzleBuilder
{
    private const string Root = "Assets/VRSurat";
    private const string Scene4 = Root + "/Scenes/Scene04_AnalisisSurat.unity";
    private const string Scene3 = Root + "/Scenes/Scene03_PilihLevel.unity";
    private const string Scene8 = Root + "/Scenes/Scene08_Puzzle.unity";
    private const string TexDir = Root + "/Textures/Scene8/";
    private const string LetterDir = Root + "/Resources/PuzzleLetters/";
    private const string MatDir = Root + "/Generated/Scene08_Materials/";
    private const string MeshDir = Root + "/Generated/Scene08_Meshes/";
    private static readonly Dictionary<string,Material> Cache = new Dictionary<string,Material>();
    private static Type grabType, simpleType;

    [MenuItem("VR-SURAT/17 - BUAT Scene 8 Puzzle (tanpa mengubah Scene 1-4)")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Hentikan Play Mode", "Hentikan Play Mode terlebih dahulu.", "OK");
            return;
        }
        if (!File.Exists(Scene3) || !File.Exists(Scene4))
        {
            EditorUtility.DisplayDialog("Scene belum lengkap", "Scene03_PilihLevel dan Scene04_AnalisisSurat harus sudah ada di:\nAssets/VRSurat/Scenes", "OK");
            return;
        }
        if (!File.Exists(TexDir + "p8_header.png") || !File.Exists(LetterDir + "Surat_30.png"))
        {
            EditorUtility.DisplayDialog("Aset Scene 8 belum ditemukan",
                "Salin folder Assets dari paket Scene 8 ke folder UTAMA proyek Unity yang berisi Assets, Packages, dan ProjectSettings.\nJangan membuat Assets/VRSurat/Assets Scene 8.", "OK");
            return;
        }
        if (File.Exists(Scene8))
        {
            AddToSceneList();
            EditorUtility.DisplayDialog("Scene 8 sudah ada", "Scene08_Puzzle.unity sudah tersedia. Untuk menjaga perubahanmu, pembuat scene TIDAK menimpanya. Gunakan menu VR-SURAT > 18 untuk membuka.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(MeshDir);
            AssetDatabase.Refresh();
            Cache.Clear();
            grabType = ResolveXRType("XRGrabInteractable");
            simpleType = ResolveXRType("XRSimpleInteractable");

            // Baca saja Scene 4 sebagai sumber lingkungan + XR Origin buatan pengguna.
            Scene source = EditorSceneManager.OpenScene(Scene4, OpenSceneMode.Single);
            Scene destination = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(destination);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.75f,.78f,.81f,1f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            bool hasRoom = false, hasXR = false;
            foreach (GameObject origin in source.GetRootGameObjects())
            {
                string n = origin.name.ToLowerInvariant();
                bool copy = false;
                if (!hasRoom && n.StartsWith("environment")) { copy = true; hasRoom = true; }
                else if (!hasXR && n.StartsWith("xr origin")) { copy = true; hasXR = true; }
                else if (n == "xrinteractionmanager" || n == "xr interaction manager" ||
                         n.StartsWith("xr device simulator") || n == "eventsystem") copy = true;
                if (!copy) continue;
                GameObject duplicate = UnityEngine.Object.Instantiate(origin);
                duplicate.name = origin.name;
                SceneManager.MoveGameObjectToScene(duplicate, destination);
            }
            EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(destination);
            if (hasXR && !SceneHasXRManager(destination))
            {
                Type managerType = ResolveXRType("XRInteractionManager");
                if (managerType != null)
                    new GameObject("XR Interaction Manager").AddComponent(managerType);
            }

            Camera cam = null;
            if (hasXR)
            {
                foreach (GameObject root in destination.GetRootGameObjects())
                {
                    if (!root.name.StartsWith("XR Origin",StringComparison.OrdinalIgnoreCase)) continue;
                    cam = root.GetComponentsInChildren<Camera>(true).FirstOrDefault();
                    if (cam == null) continue;
                    cam.gameObject.tag = "MainCamera";
                    cam.gameObject.SetActive(true);
                    // Posisikan mata VR di depan papan tanpa mengasumsikan tinggi Camera Offset prefab.
                    // HMD / XR Device Simulator masih dapat memperbarui pose ketika Play.
                    root.transform.rotation = Quaternion.identity;
                    Vector3 targetEye = new Vector3(0f,1.68f,-3.35f);
                    root.transform.position += targetEye - cam.transform.position;
                    break;
                }
            }
            if (cam == null) cam = AddDesktopCamera();
            BuildPuzzle(cam);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(destination);
            if (!EditorSceneManager.SaveScene(destination,Scene8))
                throw new IOException("Gagal menyimpan " + Scene8);
            AddToSceneList();
            EditorSceneManager.OpenScene(Scene8,OpenSceneMode.Single);
            FocusScene();
            Debug.Log("[VR-SURAT Scene 8] SELESAI. Scene08_Puzzle tersimpan. Scene 1-4 aman. XR Grab: " + (grabType != null ? "tersedia" : "belum terpasang") + ".");
            EditorUtility.DisplayDialog("Scene 8 berhasil dibuat",
                "Scene08_Puzzle.unity sudah dibuat dan didaftarkan di Scene List.\n\n" +
                "Alur: Scene 1 > Pilih Puzzle di Scene 2 > Pilih Level di Scene 3 > Mulai Level > Scene 8.\n\n" +
                "Scene 1-4 dan perubahan manualmu tidak ditimpa.\n" +
                "XR Origin: " + (hasXR ? "disalin dari Scene 4 (termasuk tangan jika sudah disimpan)." : "tidak ditemukan, tersedia kamera desktop.") + "\n" +
                "XR Grab: " + (grabType != null ? "aktif pada potongan." : "belum tersedia, mouse tetap bisa dipakai."), "OK");
        }
        catch(Exception e)
        {
            Debug.LogError("[VR-SURAT Scene 8] Gagal: " + e);
            EditorUtility.DisplayDialog("Scene 8 gagal dibuat", e.Message + "\n\nPeriksa error merah pertama di Console.", "OK");
        }
    }

    [MenuItem("VR-SURAT/18 - BUKA Scene 8 Puzzle")]
    public static void Open()
    {
        if (!File.Exists(Scene8))
        {
            EditorUtility.DisplayDialog("Scene 8 belum ada", "Jalankan menu 17 terlebih dahulu.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Scene8,OpenSceneMode.Single);
        FocusScene();
    }

    [MenuItem("VR-SURAT/19 - CEK Puzzle dan Build Profiles")]
    public static void Check()
    {
        bool registered = EditorBuildSettings.scenes.Any(s => s.path == Scene8 && s.enabled);
        string message = "Scene 3: " + (File.Exists(Scene3)?"ADA":"BELUM ADA") +
            "\nScene 4: " + (File.Exists(Scene4)?"ADA":"BELUM ADA") +
            "\nScene 8: " + (File.Exists(Scene8)?"ADA":"BELUM DIBUAT") +
            "\nScene 8 di Scene List: " + (registered?"YA":"BELUM") +
            "\nJumlah dokumen PNG: " + Enumerable.Range(1,30).Count(i=>File.Exists(LetterDir+"Surat_"+i.ToString("00")+".png")) + "/30";
        EditorUtility.DisplayDialog("Cek Puzzle",message,"OK");
    }

    private static void AddToSceneList()
    {
        List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
        int index = list.FindIndex(s => s.path == Scene8);
        if (index >= 0) list[index] = new EditorBuildSettingsScene(Scene8,true);
        else list.Add(new EditorBuildSettingsScene(Scene8,true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static Camera AddDesktopCamera()
    {
        Transform player = Group("PLAYER - Desktop (tanpa XR)",null);
        GameObject go = new GameObject("Main Camera - Puzzle");
        go.tag = "MainCamera";
        go.transform.SetParent(player,false);
        go.transform.position = new Vector3(0f,1.75f,-3.5f);
        Camera c = go.AddComponent<Camera>();
        c.fieldOfView = 66f;
        c.nearClipPlane = .04f;
        go.AddComponent<AudioListener>();
        return c;
    }

    private static void BuildPuzzle(Camera cam)
    {
        Transform ui = Group("UI - SCENE 8 PUZZLE (EDITABLE)",null);
        VRSuratPuzzleController controller = ui.gameObject.AddComponent<VRSuratPuzzleController>();
        controller.playerCamera = cam;
        Transform stage = Group("GAMEPLAY - Papan dan Potongan",ui);
        Transform tray = Group("BAKI POTONGAN ACAK",stage);
        Transform board = Group("PAPAN PENYUSUNAN",stage);
        Transform buttons = Group("TOMBOL PUZZLE",stage);
        Transform header = Group("JUDUL DAN PROGRES",stage);
        Transform preview = Group("PREVIEW SURAT UTUH (BUKA TUTUP)",ui);
        Transform result = Group("HASIL PUZZLE",ui);
        controller.puzzleStage = stage.gameObject;
        controller.resultStage = result.gameObject;
        controller.fullLetterPreview = preview.gameObject;
        controller.boardCenter = new Vector3(.9f,1.55f,-.36f);
        controller.trayCenter = new Vector3(-1.04f,1.55f,-.40f);
        controller.boardWidth = 1.44f;
        controller.boardHeight = 2.02f;

        Quad("Papan Judul Puzzle", "p8_header.png",new Vector3(0f,3.06f,-.25f),new Vector2(3.65f,.55f),header);
        Quad("Petunjuk Controller Mouse", "p8_help.png",new Vector3(0f,2.69f,-.26f),new Vector2(3.60f,.28f),header);
        Quad("Judul Baki", "p8_tray.png",new Vector3(-1.04f,2.48f,-.27f),new Vector2(1.75f,.28f),header);
        Quad("Judul Papan", "p8_board.png",new Vector3(.90f,2.48f,-.27f),new Vector2(1.75f,.28f),header);
        Quad("Latar Baki", "p8_traybg.png",new Vector3(-1.04f,1.51f,-.23f),new Vector2(1.77f,2.12f),tray);
        Quad("Latar Papan", "p8_boardbg.png",new Vector3(.90f,1.51f,-.23f),new Vector2(1.77f,2.12f),board);
        Quad("Kotak Informasi Progres", "p8_statusbg.png",new Vector3(0f,3.47f,-.30f),new Vector2(3.95f,.30f),header);
        controller.progressText = MakeText("HUD - Level Surat Skor Waktu",new Vector3(-1.89f,3.445f,-.34f),.032f,header,Color.white);
        Quad("Kotak Feedback", "p8_messagebg.png",new Vector3(0f,.32f,-.29f),new Vector2(3.90f,.29f),header);
        controller.noticeText = MakeText("FEEDBACK - Benar Salah dan Instruksi",new Vector3(-1.86f,.293f,-.35f),.036f,header,new Color(.95f,.99f,1f));

        Transform slots = Group("SLOT - masing-masing punya ID",board);
        controller.slotTransforms = new Transform[9];
        for(int i=0;i<9;i++)
        {
            int col=i%2,row=i/2;
            Vector3 p = controller.boardCenter + new Vector3((col+.5f-1f)*.72f,(1f-row-.5f)*1.01f,0f);
            GameObject slot=Button("SLOT " + (i+1).ToString("00") + " - posisi " + i,
                "p8_slot.png",p,new Vector2(.70f,.97f),slots,controller,
                VRSuratPuzzleTarget.Kind.Slot,i);
            controller.slotTransforms[i]=slot.transform;
            if(i>=4) slot.SetActive(false);
        }

        Transform piecesRoot = Group("POTONGAN SURAT - 9 objek editable",tray);
        controller.pieces = new VRSuratPuzzlePiece[9];
        Texture2D example = AssetDatabase.LoadAssetAtPath<Texture2D>(LetterDir + "Surat_01.png");
        if(example==null) throw new FileNotFoundException("Dokumen surat 01 belum terimpor: " + LetterDir);
        for(int i=0;i<9;i++)
        {
            int pos = (i * 3 + 1) % 4;
            Vector3 p = controller.trayCenter + new Vector3(((pos%2)+.5f-1f)*.74f,(1f-(pos/2)-.5f)*1.04f,0f);
            GameObject tile = Quad("POTONGAN " + (i+1).ToString("00") + " - pindah ke SLOT " + (i+1).ToString("00"),
                null,p,new Vector2(.70f,.98f),piecesRoot);
            tile.GetComponent<MeshRenderer>().sharedMaterial = GetPDFMaterial();
            var mf = tile.GetComponent<MeshFilter>();
            string meshPath = MeshDir + "P8_Mesh_" + i.ToString("00") + ".asset";
            Mesh unique = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(unique==null)
            {
                unique=UnityEngine.Object.Instantiate(mf.sharedMesh);
                unique.name="P8_TileMesh_"+i.ToString("00");
                // Di Scene Mode tiap potongan berisi bagian berbeda dari surat asli.
                Vector2[] uv=unique.uv;
                Vector3[] v=unique.vertices;
                int tc=i%2,tr=i/2;
                for(int n=0;n<uv.Length;n++)
                    uv[n]=new Vector2((tc+Mathf.Clamp01(v[n].x+.5f))/2f,
                        1f-(tr+1f-Mathf.Clamp01(v[n].y+.5f))/2f);
                unique.uv=uv;
                AssetDatabase.CreateAsset(unique,meshPath);
            }
            mf.sharedMesh=unique;
            BoxCollider bc = tile.AddComponent<BoxCollider>();
            bc.size = new Vector3(1f,1f,.18f);
            Rigidbody rb=tile.AddComponent<Rigidbody>();
            rb.useGravity=false;
            rb.isKinematic=true;
            TryAddXR(tile,grabType);
            VRSuratPuzzlePiece piece=tile.AddComponent<VRSuratPuzzlePiece>();
            piece.puzzle=controller;
            piece.pieceId=i;
            piece.imageMesh=mf;
            piece.imageRenderer=tile.GetComponent<MeshRenderer>();
            controller.pieces[i]=piece;
            if (i>=4) tile.SetActive(false);
        }

        Button("KEMBALI - Scene 3", "p8_back.png",new Vector3(-1.19f,-.02f,-.33f),
            new Vector2(1.15f,.28f),buttons,controller,VRSuratPuzzleTarget.Kind.KembaliLevel);
        Button("LIHAT SURAT - zoom", "p8_prev.png",new Vector3(.11f,-.02f,-.33f),
            new Vector2(1.20f,.28f),buttons,controller,VRSuratPuzzleTarget.Kind.LihatSurat);
        GameObject next=Button("LANJUT SURAT - setelah lengkap", "p8_next.png",new Vector3(1.40f,-.02f,-.34f),
            new Vector2(1.12f,.28f),buttons,controller,VRSuratPuzzleTarget.Kind.Selanjutnya);
        controller.nextButton=next.GetComponent<VRSuratPuzzleTarget>();
        next.SetActive(false);

        Quad("Judul Preview", "p8_preview_title.png",new Vector3(0f,3.2f,-.75f),new Vector2(2.13f,.26f),preview);
        GameObject previewImage=Quad("SURAT LENGKAP - zoom 30 dokumen",null,new Vector3(0f,1.62f,-.77f),new Vector2(2.02f,2.85f),preview);
        previewImage.GetComponent<MeshRenderer>().sharedMaterial=GetPDFMaterial(true);
        controller.previewRenderer=previewImage.GetComponent<MeshRenderer>();
        Button("TUTUP SURAT - kembali ke Puzzle", "p8_close.png",new Vector3(1.18f,.18f,-.82f),
            new Vector2(1.00f,.27f),preview,controller,VRSuratPuzzleTarget.Kind.TutupSurat);

        Quad("Papan Hasil", "p8_resultbg.png",new Vector3(0f,1.63f,-.51f),new Vector2(3.45f,3.03f),result);
        controller.resultText=MakeText("HASIL - Skor Akurasi Waktu",new Vector3(-1.20f,2.43f,-.62f),.085f,result,Color.white);
        Button("ULANGI - Puzzle", "p8_restart.png",new Vector3(-.87f,.47f,-.64f),new Vector2(1.46f,.33f),result,controller,VRSuratPuzzleTarget.Kind.Ulangi);
        Button("MENU UTAMA - Scene 1", "p8_main.png",new Vector3(.88f,.47f,-.64f),new Vector2(1.46f,.33f),result,controller,VRSuratPuzzleTarget.Kind.MenuUtama);
        preview.gameObject.SetActive(false);
        result.gameObject.SetActive(false);
    }

    private static Transform Group(string name,Transform parent)
    {
        GameObject g=new GameObject(name);
        if(parent!=null)g.transform.SetParent(parent,false);
        return g.transform;
    }

    private static GameObject Quad(string name,string file,Vector3 pos,Vector2 size,Transform parent)
    {
        GameObject g=GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.name=name;
        g.transform.SetParent(parent,false);
        g.transform.position=pos;
        g.transform.rotation=Quaternion.identity;
        g.transform.localScale=new Vector3(size.x,size.y,1f);
        Collider original=g.GetComponent<Collider>();
        if(original!=null)UnityEngine.Object.DestroyImmediate(original);
        if(!string.IsNullOrEmpty(file))g.GetComponent<Renderer>().sharedMaterial=GetMaterial(file);
        return g;
    }

    private static GameObject Button(string name,string file,Vector3 pos,Vector2 size,
        Transform parent,VRSuratPuzzleController owner,VRSuratPuzzleTarget.Kind kind,int id=0)
    {
        GameObject g=Quad(name,file,pos,size,parent);
        var col=g.AddComponent<BoxCollider>();
        col.size=new Vector3(1f,1f,.08f);
        var t=g.AddComponent<VRSuratPuzzleTarget>();
        t.kind=kind;
        t.slotId=id;
        t.puzzle=owner;
        TryAddXR(g,simpleType);
        return g;
    }

    private static TextMesh MakeText(string name,Vector3 pos,float size,Transform parent,Color col)
    {
        GameObject g=new GameObject(name);
        g.transform.SetParent(parent,false);
        g.transform.position=pos;
        var txt=g.AddComponent<TextMesh>();
        txt.text="LEVEL MUDAH      SURAT 1/5      POTONGAN 0/4      SKOR 0";
        txt.fontSize=66;
        txt.characterSize=size;
        txt.anchor=TextAnchor.MiddleLeft;
        txt.alignment=TextAlignment.Left;
        txt.color=col;
        MeshRenderer renderer = txt.GetComponent<MeshRenderer>();
        if(renderer == null) renderer = g.AddComponent<MeshRenderer>();
        renderer.sortingOrder=20;
        return txt;
    }

    private static Material GetPDFMaterial(bool preview=false)
    {
        string key=preview?"PDFPreview":"PDFTile";
        if(Cache.TryGetValue(key,out Material cached))return cached;
        string path=MatDir+(preview?"P8_PDFPreview.mat":"P8_PDFTile.mat");
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null)
        {
            Texture2D t=AssetDatabase.LoadAssetAtPath<Texture2D>(LetterDir+"Surat_01.png");
            if(t==null)throw new FileNotFoundException("Surat_01.png tidak ditemukan");
            mat=NewUnlitMaterial();
            if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",t);
            if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",t);
            AssetDatabase.CreateAsset(mat,path);
        }
        Cache[key]=mat;return mat;
    }

    private static Material GetMaterial(string file)
    {
        if(Cache.TryGetValue(file,out Material existing))return existing;
        string path=MatDir+"P8_"+Path.GetFileNameWithoutExtension(file)+".mat";
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null)
        {
            Texture2D texture=AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir+file);
            if(texture==null)throw new FileNotFoundException("Texture UI Puzzle tidak ditemukan: "+file);
            mat=NewUnlitMaterial();
            if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",texture);
            if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",texture);
            AssetDatabase.CreateAsset(mat,path);
        }
        Cache[file]=mat;return mat;
    }

    private static Material NewUnlitMaterial()
    {
        bool urp=GraphicsSettings.currentRenderPipeline!=null;
        Shader shader=Shader.Find(urp?"Universal Render Pipeline/Unlit":"Unlit/Transparent");
        if(shader==null)shader=Shader.Find("Unlit/Transparent");
        if(shader==null)shader=Shader.Find("Sprites/Default");
        if(shader==null)shader=Shader.Find("Standard");
        if(shader==null)throw new InvalidOperationException("Shader material untuk Puzzle tidak tersedia.");
        Material mat=new Material(shader);
        if(urp && mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface",1f);
            mat.SetFloat("_Blend",0f);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite",0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue=3000;
        }
        mat.color=Color.white;
        return mat;
    }

    private static bool SceneHasXRManager(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Component c in root.GetComponentsInChildren<Component>(true))
                if (c != null && c.GetType().Name == "XRInteractionManager") return true;
        return false;
    }

    private static Type ResolveXRType(string shortName)
    {
        foreach(Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if(!asm.FullName.Contains("XR.Interaction.Toolkit"))continue;
            Type t=asm.GetType("UnityEngine.XR.Interaction.Toolkit.Interactables."+shortName)
                ??asm.GetType("UnityEngine.XR.Interaction.Toolkit."+shortName);
            if(t!=null && typeof(Component).IsAssignableFrom(t))return t;
        }
        return null;
    }

    private static void TryAddXR(GameObject go,Type type)
    {
        if(type==null)return;
        try
        {
            Component component=go.AddComponent(type);
            if(component==null)return;
            if(type.Name=="XRGrabInteractable")
            {
                SetProperty(component,"throwOnDetach",false);
                SetEnumProperty(component,"movementType","Instantaneous");
                SetEnumProperty(component,"selectMode","Single");
            }
        }
        catch(Exception e) { Debug.LogWarning("[VR-SURAT Puzzle] XR "+type.Name+" tidak dapat dipasang: "+e.Message); }
    }

    private static void SetProperty(Component c,string name,object value)
    {
        PropertyInfo p=c.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public);
        if(p!=null && p.CanWrite)try{p.SetValue(c,value,null);}catch{}
    }
    private static void SetEnumProperty(Component c,string name,string value)
    {
        PropertyInfo p=c.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public);
        if(p!=null && p.CanWrite && p.PropertyType.IsEnum)
            try{p.SetValue(c,Enum.Parse(p.PropertyType,value),null);}catch{}
    }

    private static void FocusScene()
    {
        SceneView view=SceneView.lastActiveSceneView;
        if(view!=null){view.pivot=new Vector3(0f,1.7f,-.45f);view.rotation=Quaternion.Euler(8f,0f,0f);view.size=4.8f;view.Repaint();}
    }
}
#endif
