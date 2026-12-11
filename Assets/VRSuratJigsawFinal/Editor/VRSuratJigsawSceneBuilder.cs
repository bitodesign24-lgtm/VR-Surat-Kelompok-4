#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;

/// <summary>
/// Menu 32: menyalin Scene08 yang ada (tidak menimpa), lalu membuat gameplay jigsaw
/// siap pakai dengan UI, 3 level, 24 gambar jigsaw, penilaian, tombol dan scene flow.
/// Menu 33: opsional menggantikan Scene08_Puzzle dengan hasil baru, backup otomatis.
/// </summary>
public static class VRSuratJigsawSceneBuilder
{
    const string Root = "Assets/VRSuratJigsawFinal";
    const string Art = Root + "/Art/";
    const string SceneDir = "Assets/VRSurat/Scenes/";
    const string Original = SceneDir + "Scene08_Puzzle.unity";
    const string NewScene = SceneDir + "Scene08_Puzzle_Jigsaw_Final.unity";
    const string BackupBase = SceneDir + "Scene08_Puzzle_KOTAK_CADANGAN";
    static Font font;
    static readonly Color Navy = Hex("#142D59");
    static readonly Color Ink = Hex("#193658");
    static readonly Color Secondary = Hex("#567398");
    static readonly Color White = Color.white;
    static readonly Color Blue = Hex("#1F6DCE");
    static readonly Color Teal = Hex("#0B957B");
    static readonly Color Light = Hex("#EDF5FF");
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h,out Color col);return col; }

    [MenuItem("VR-SURAT/32 - BUAT Scene 8 JIGSAW FINAL (3 LEVEL)")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorUtility.DisplayDialog("Stop Play", "Hentikan Play Mode dahulu.","OK"); return; }
        if (!File.Exists(Original))
        { EditorUtility.DisplayDialog("Scene 8 tidak ditemukan", "Harus ada Assets/VRSurat/Scenes/Scene08_Puzzle.unity. Buka proyek VR-SURAT yang benar.","OK"); return; }
        if (!File.Exists(Art + "Pieces/L0_P00.png"))
        { EditorUtility.DisplayDialog("Paket belum terpasang", "Salin folder Assets dari ZIP ke folder UTAMA proyek Unity.","OK"); return; }
        if (File.Exists(NewScene))
        {
            EditorUtility.DisplayDialog("Scene sudah dibuat", "Scene08_Puzzle_Jigsaw_Final sudah ada. Tidak ditimpa supaya pekerjaanmu aman. Klik dua kali scene tersebut untuk membukanya.","OK");
            EditorSceneManager.OpenScene(NewScene,OpenSceneMode.Single);
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            Directory.CreateDirectory(SceneDir);
            ConfigureSprites();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) throw new Exception("Font LegacyRuntime.ttf tidak tersedia pada Unity ini.");

            Scene source = EditorSceneManager.OpenScene(Original,OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source,NewScene,true))
                throw new Exception("Gagal menduplikat scene Puzzle lama.");
            Scene scene = EditorSceneManager.OpenScene(NewScene,OpenSceneMode.Single);

            // Jangan menghancurkan UI lama: nonaktifkan saja dalam scene hasil duplikasi.
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                string name=root.name.ToLowerInvariant();
                if (name.StartsWith("ui - scene 8 puzzle") || name.StartsWith("jigsaw - gameplay baru") ||
                    name.StartsWith("ui - jigsaw final")) root.SetActive(false);
            }

            Camera camera=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(c=>c.CompareTag("MainCamera"));
            if (camera == null)
                camera=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>(true)).FirstOrDefault();
            if (camera == null)
            {
                GameObject go=new GameObject("Main Camera - Desktop Puzzle");
                camera=go.AddComponent<Camera>(); camera.tag="MainCamera";
                camera.transform.position=new Vector3(0f,1.65f,-3.55f);
                camera.transform.rotation=Quaternion.identity;
                go.AddComponent<AudioListener>();
            }

            GameObject rootUi=NewUI("UI - JIGSAW FINAL (Canvas World Space)",null,new Vector2(1600,1000),Vector2.zero);
            Canvas canvas=rootUi.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=camera;
            canvas.sortingOrder=40;
            rootUi.AddComponent<CanvasScaler>().dynamicPixelsPerUnit=100;
            rootUi.AddComponent<GraphicRaycaster>();
            AddTrackedRaycaster(rootUi);
            RectTransform rootRect=(RectTransform)rootUi.transform;
            Vector3 fwd=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up);
            if (fwd.sqrMagnitude<.1f) fwd=Vector3.forward;
            fwd.Normalize();
            rootRect.position=camera.transform.position+fwd*3.25f+Vector3.up*.02f;
            rootRect.rotation=Quaternion.LookRotation(fwd,Vector3.up);
            rootRect.localScale=Vector3.one*.00255f;
            EnsureEventSystem(scene);

            BuildUi(rootRect);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,NewScene)) throw new Exception("Gagal menyimpan Scene Jigsaw Final.");
            RegisterNewScene();
            Selection.activeGameObject=rootUi;
            SceneView view=SceneView.lastActiveSceneView;
            if (view != null)
            { view.pivot=rootRect.position;view.rotation=rootRect.rotation;view.size=3.2f;view.Repaint(); }
            Debug.Log("[VR-SURAT] Jigsaw Final dibuat: " + NewScene);
            EditorUtility.DisplayDialog("JIGSAW FINAL SIAP!", "Scene baru berhasil dibuat:\n"+NewScene+
                "\n\n3 level + potongan jigsaw + kecohan + UI + skor + tombol.\n\n"+
                "Uji dengan Play. Untuk mengaktifkan dari Scene 3, klik VR-SURAT > 33 setelah hasilnya sesuai.\n\n"+
                "Scene 8 lama belum berubah.","OK");
        }
        catch(Exception e)
        {
            Debug.LogError("[VR-SURAT JIGSAW] " + e);
            EditorUtility.DisplayDialog("Gagal membuat scene",e.Message+"\nBuka Console untuk melihat error.","OK");
        }
    }

    [MenuItem("VR-SURAT/33 - AKTIFKAN Jigsaw sebagai Scene 8 (BACKUP)")]
    public static void Activate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Stop Play","Hentikan Play Mode dahulu.","OK");return; }
        if (!File.Exists(NewScene)) { EditorUtility.DisplayDialog("Belum ada scene Jigsaw","Klik menu 32 dahulu.","OK");return; }
        if (!EditorUtility.DisplayDialog("Aktifkan Jigsaw?","Scene08_Puzzle lama akan dicadangkan otomatis. Scene Jigsaw baru menjadi Scene08_Puzzle agar tombol dari Scene 3 tetap berfungsi. Lanjut?","Ya, aktifkan","Batal")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string backup=BackupBase+".unity";
        int i=2;
        while(File.Exists(backup)) backup=BackupBase+"_"+(i++)+".unity";
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if (File.Exists(Original))
            {
                string err=AssetDatabase.MoveAsset(Original,backup);
                if (!string.IsNullOrEmpty(err)) throw new Exception("Backup gagal: "+err);
            }
            string err2=AssetDatabase.MoveAsset(NewScene,Original);
            if (!string.IsNullOrEmpty(err2))
            {
                if (File.Exists(backup) && !File.Exists(Original)) AssetDatabase.MoveAsset(backup,Original);
                throw new Exception("Rename jigsaw gagal: "+err2);
            }
            List<EditorBuildSettingsScene> ls=EditorBuildSettings.scenes
                .Where(s=>s.path!=NewScene && s.path!=Original && s.path!=backup).ToList();
            ls.Add(new EditorBuildSettingsScene(Original,true));
            EditorBuildSettings.scenes=ls.ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Original,OpenSceneMode.Single);
            EditorUtility.DisplayDialog("Jigsaw aktif", "Game dari Scene 3 sekarang akan memanggil Scene08_Puzzle JIGSAW.\n\nScene sebelumnya tersimpan pada:\n"+backup,"OK");
        }
        catch(Exception e) { Debug.LogError(e);EditorUtility.DisplayDialog("Gagal mengaktifkan",e.Message,"OK"); }
    }

    static void ConfigureSprites()
    {
        string absolute=Path.GetFullPath(Art);
        int imported=0;
        foreach(string absolutePath in Directory.GetFiles(absolute,"*.png",SearchOption.AllDirectories))
        {
            string path=absolutePath.Replace('\\','/');
            int assetIdx=path.IndexOf("Assets/",StringComparison.Ordinal);
            if (assetIdx<0) continue;
            path=path.Substring(assetIdx);
            TextureImporter ti=AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti==null) continue;
            bool sliced=path.Contains("/UI/") && !path.Contains("Guide_");
            if(ti.textureType!=TextureImporterType.Sprite || ti.spriteImportMode!=SpriteImportMode.Single ||
               ti.mipmapEnabled || (sliced && ti.spriteBorder.x < 20))
            {
                ti.textureType=TextureImporterType.Sprite;
                ti.spriteImportMode=SpriteImportMode.Single;
                ti.alphaIsTransparency=true;
                ti.mipmapEnabled=false;
                ti.spritePixelsPerUnit=100;
                ti.spriteBorder=sliced ? new Vector4(22,22,22,22) : Vector4.zero;
                ti.SaveAndReimport();imported++;
            }
        }
        Debug.Log("[Jigsaw] Import sprite diperbarui: "+imported);
    }

    static Sprite Sprite(string subpath)
    {
        Sprite s=AssetDatabase.LoadAssetAtPath<Sprite>(Art+subpath+".png");
        if (s==null) throw new FileNotFoundException("Gambar belum terimpor: "+Art+subpath+".png");
        return s;
    }

    static GameObject NewUI(string name,Transform parent,Vector2 size,Vector2 xy)
    {
        GameObject o=new GameObject(name,typeof(RectTransform));
        if(parent!=null) o.transform.SetParent(parent,false);
        RectTransform r=(RectTransform)o.transform;
        r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);
        r.sizeDelta=size;r.anchoredPosition=xy;r.localRotation=Quaternion.identity;r.localScale=Vector3.one;
        return o;
    }

    static Image CreateUIImage(string name,Transform parent,string sprite,Vector2 size,Vector2 xy,bool sliced=true)
    {
        GameObject o=NewUI(name,parent,size,xy);
        Image im=o.AddComponent<Image>();
        im.sprite=Sprite("UI/"+sprite);
        im.type=sliced?Image.Type.Sliced:Image.Type.Simple;
        im.raycastTarget=false;
        return im;
    }

    static Image RawSprite(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 xy,bool raycast=false)
    {
        GameObject o=NewUI(name,parent,size,xy);
        Image im=o.AddComponent<Image>(); im.sprite=sprite;im.type=Image.Type.Simple;
        im.raycastTarget=raycast;return im;
    }

    static Text Text(string name,Transform parent,string value,int size,Color color,Vector2 rectSize,Vector2 xy,
                     TextAnchor anchor=TextAnchor.MiddleLeft,FontStyle style=FontStyle.Normal)
    {
        GameObject o=NewUI(name,parent,rectSize,xy);
        Text t=o.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color;
        t.fontStyle=style;t.alignment=anchor;t.supportRichText=false;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;
        return t;
    }

    static Button Button(string name,Transform parent,string sprite,string label,Vector2 size,Vector2 xy,
                         int fontSize=22,Color? textColor=null)
    {
        Image img=CreateUIImage(name,parent,sprite,size,xy);
        img.raycastTarget=true;
        Button button=img.gameObject.AddComponent<Button>();
        button.targetGraphic=img;
        ColorBlock cb=button.colors;cb.fadeDuration=.08f;
        cb.highlightedColor=new Color(.80f,.91f,1f);
        cb.pressedColor=new Color(.68f,.86f,1f);
        cb.selectedColor=new Color(.87f,.94f,1f);button.colors=cb;
        Text(name+" - Teks",img.transform,label,fontSize,textColor??Ink,size-Vector2.one*10,Vector2.zero,
            TextAnchor.MiddleCenter,FontStyle.Bold);
        return button;
    }

    static void BuildUi(RectTransform canvas)
    {
        CreateUIImage("Latar keseluruhan",canvas,"sky",new Vector2(1600,1000),Vector2.zero);
        CreateUIImage("Header Biru Navy",canvas,"navy",new Vector2(1550,110),new Vector2(0,432));
        Text("LOGO - VR SURAT",canvas,"VR / SURAT",30,White,new Vector2(235,65),new Vector2(-605,432),
            TextAnchor.MiddleLeft,FontStyle.Bold);
        Text("JUDUL - PUZZLE JIGSAW",canvas,"PUZZLE JIGSAW",38,White,new Vector2(465,70),new Vector2(-205,432),
            TextAnchor.MiddleLeft,FontStyle.Bold);
        Text("Keterangan Header",canvas,"SUSUN DOKUMEN  •  3 TINGKAT KESULITAN",18,Hex("#C1DAFF"),
            new Vector2(530,55),new Vector2(455,432),TextAnchor.MiddleCenter);

        CreateUIImage("PANEL KIRI - PAPAN JIGSAW",canvas,"surface",new Vector2(646,752),new Vector2(-465,0));
        CreateUIImage("PANEL KANAN - BAKI POTONGAN",canvas,"surface",new Vector2(840,752),new Vector2(350,0));
        CreateUIImage("Label Kiri",canvas,"navy",new Vector2(584,52),new Vector2(-465,319));
        Text("Judul Area Susun",canvas,"01  /  AREA SUSUN PUZZLE",24,White,new Vector2(565,45),new Vector2(-454,319),
            TextAnchor.MiddleCenter,FontStyle.Bold);
        CreateUIImage("Label Kanan",canvas,"navy",new Vector2(774,52),new Vector2(350,319));
        Text("Judul Potongan",canvas,"02  /  PILIH & SUSUN POTONGAN",24,White,new Vector2(738,45),new Vector2(350,319),
            TextAnchor.MiddleCenter,FontStyle.Bold);

        // Area board exactly 410x580, center=(-465,-10); image and slots share coordinates.
        CreateUIImage("Bingkai Area Papan",canvas,"tray",new Vector2(436,600),new Vector2(-465,-10));
        Image guide=RawSprite("GAMBAR PANDUAN SLOT JIGSAW",canvas,Sprite("UI/Guide_Level_0"),
            new Vector2(410,580),new Vector2(-465,-10));
        // Board center (-465,-10); slot positions use the same coordinate system.

        Text("LABEL - Pilih Level",canvas,"PILIH LEVEL",20,Secondary,new Vector2(225,30),new Vector2(40,265),TextAnchor.MiddleLeft,FontStyle.Bold);
        CreateUIImage("Zona Pilihan Level",canvas,"sky",new Vector2(765,78),new Vector2(350,215));

        VRSuratJigsawGame game=canvas.gameObject.AddComponent<VRSuratJigsawGame>();
        game.dragSurface=canvas;
        game.boardImage=guide;
        game.titleText=canvas.GetComponentsInChildren<Text>(true).First(t=>t.gameObject.name=="JUDUL - PUZZLE JIGSAW");

        game.levelButtons=new Button[3];
        string[] levels={"MUDAH  •  4","SEDANG  •  6+2","SULIT  •  8+4"};
        for(int i=0;i<3;i++)
        {
            Button b=Button("LEVEL " + (i+1) + " - " + levels[i],canvas,"outline",levels[i],new Vector2(235,56),
                new Vector2(85+i*255,215),21);
            UnityEventTools.AddIntPersistentListener(b.onClick,game.SetLevel,i);
            game.levelButtons[i]=b;
        }

        Text("SURAT AKTIF",canvas,"SURAT 01  |  DOKUMEN MUDAH",22,Ink,
            new Vector2(625,37),new Vector2(350,154),TextAnchor.MiddleCenter,FontStyle.Bold);
        game.documentText=canvas.GetComponentsInChildren<Text>(true).First(t=>t.gameObject.name=="SURAT AKTIF");

        CreateUIImage("Latar Baki",canvas,"tray",new Vector2(773,410),new Vector2(350,-85));
        CreateUIImage("Informasi Petunjuk",canvas,"pill",new Vector2(765,42),new Vector2(350,-281));
        game.helpText=Text("BANTUAN LEVEL",canvas,"SUSUN 4 POTONGAN ASLI",19,Secondary,
            new Vector2(740,40),new Vector2(350,-281),TextAnchor.MiddleCenter,FontStyle.Bold);

        GameObject layer=NewUI("POTONGAN JIGSAW - 3 LEVEL (EDITABLE)",canvas,new Vector2(1600,1000),Vector2.zero);
        game.levels=new VRSuratJigsawGame.LevelData[3];
        int[] count={4,6,8};int[] decoys={0,2,4};int[] rows={2,3,4};
        string[] levelNames={"Mudah","Sedang","Sulit"};
        for(int lev=0;lev<3;lev++)
        {
            GameObject group=NewUI("LEVEL " + levelNames[lev].ToUpper() + " - " + count[lev] + " ASLI + " + decoys[lev]+" KECOHAN",layer.transform,
                new Vector2(1600,1000),Vector2.zero);
            var data=new VRSuratJigsawGame.LevelData();
            data.levelName=levelNames[lev];data.group=group;
            data.puzzleCount=count[lev];data.decoyCount=decoys[lev];
            data.boardGuide=Sprite("UI/Guide_Level_"+lev);
            data.fullLetter=Sprite("Letters/Surat_Level_"+(lev+1));
            int total=count[lev]+decoys[lev];
            data.allPieces=new VRSuratJigsawPieceUI[total];
            int trayCols=lev==0?2:4;int trayRows=(total+trayCols-1)/trayCols;
            float cellW=410f/2;float cellH=580f/rows[lev];
            float rawW=cellW+48f, rawH=cellH+48f;
            float trayScale=Mathf.Min(.81f, (740f/trayCols-12f)/rawW,(380f/trayRows-12f)/rawH);
            for(int i=0;i<total;i++)
            {
                bool fake=i>=count[lev];
                string path="Pieces/L"+lev+"_"+(fake ? "D" + (i-count[lev]).ToString("00") : "P"+i.ToString("00"));
                int shuffledIndex=(i*7+3) % total;
                // bijective permutation for 4/8/12: stride 7 is coprime to each total.
                float tx=350f-370f+(shuffledIndex%trayCols+.5f)*(740f/trayCols);
                float ty=-85f+186f-(shuffledIndex/trayCols+.5f)*(372f/trayRows);
                int col=i%2,row=i/2;
                float sx=-465f-205f+(col+.5f)*cellW;
                float sy=-10f+290f-(row+.5f)*cellH;
                Sprite asset=Sprite(path);
                // Actual sprite may differ by +/-1 pixel owing to rounding of cell dims.
                Vector2 actual=new Vector2(asset.rect.width,asset.rect.height);
                Image img=RawSprite((fake?"KECOHAN ":"POTONGAN ASLI ")+(i+1).ToString("00"),
                    group.transform,asset,actual,new Vector2(tx,ty),true);
                VRSuratJigsawPieceUI piece=img.gameObject.AddComponent<VRSuratJigsawPieceUI>();
                piece.game=game;piece.rect=(RectTransform)img.transform;piece.pieceImage=img;
                piece.slotId=fake?-1:i;
                piece.trayPosition=new Vector2(tx,ty);
                piece.snapPosition=new Vector2(sx,sy);
                piece.actualSize=actual;
                piece.trayScale=trayScale;
                piece.rect.localScale=new Vector3(trayScale,trayScale,1f);
                data.allPieces[i]=piece;
            }
            // Slot click overlay; user can select a loose piece, then click a board slot.
            // Place slots before pieces in hierarchy so the pieces render above them.
            for(int i=0;i<count[lev];i++)
            {
                int col=i%2,row=i/2;
                Vector2 xy=new Vector2(-465f-205f+(col+.5f)*cellW,-10f+290f-(row+.5f)*cellH);
                GameObject obj=NewUI("SLOT BENAR "+(i+1).ToString("00")+" - KLIK UNTUK PASANG",
                    group.transform,new Vector2(cellW-13,cellH-13),xy);
                Image invisible=obj.AddComponent<Image>();
                invisible.color=new Color(1,1,1,.004f);
                invisible.raycastTarget=true;
                Button btn=obj.AddComponent<Button>();
                btn.targetGraphic=invisible;
                UnityEventTools.AddIntPersistentListener(btn.onClick,game.ClickSlot,i);
                obj.transform.SetAsFirstSibling();
            }
            game.levels[lev]=data;
            group.SetActive(lev==0);
        }
        // Draw a readable board outline over the board behind loose pieces.
        

        CreateUIImage("BAR FOOTER",canvas,"navy",new Vector2(1545,84),new Vector2(0,-445));
        game.messageText=Text("PESAN FEEDBACK",canvas,"Pilih potongan lalu klik slot / tarik ke papan.",20,White,
            new Vector2(770,60),new Vector2(-350,-445),TextAnchor.MiddleCenter);
        Text("LABEL PROGRES",canvas,"TERPASANG",17,Hex("#B4D1F7"),new Vector2(120,35),new Vector2(135,-445),TextAnchor.MiddleCenter);
        game.countText=Text("JUMLAH TERPASANG",canvas,"0 / 4",24,White,new Vector2(100,45),new Vector2(242,-445),
            TextAnchor.MiddleCenter,FontStyle.Bold);
        game.scoreText=Text("SKOR",canvas,"SKOR  0",22,White,new Vector2(170,45),new Vector2(415,-445),TextAnchor.MiddleCenter,FontStyle.Bold);
        game.mistakeText=Text("KESALAHAN",canvas,"SALAH  0",20,White,new Vector2(140,45),new Vector2(560,-445),TextAnchor.MiddleCenter);
        game.timeText=Text("TIMER",canvas,"00:00",23,White,new Vector2(120,45),new Vector2(688,-445),
            TextAnchor.MiddleCenter,FontStyle.Bold);
        CreateUIImage("BAR PROGRES - LATAR",canvas,"sky",new Vector2(715,13),new Vector2(-376,-390));
        game.progressFill=CreateUIImage("BAR PROGRES - ISI",canvas,"success",new Vector2(715,13),new Vector2(-376,-390));
        game.progressFill.type=Image.Type.Filled;game.progressFill.fillMethod=Image.FillMethod.Horizontal;
        game.progressFill.fillOrigin=0;game.progressFill.fillAmount=0;
        Button restart=Button("TOMBOL - ULANGI",canvas,"outline","ULANGI",new Vector2(140,50),new Vector2(44,-329),18);
        UnityEventTools.AddPersistentListener(restart.onClick,game.RestartLevel);
        Button preview=Button("TOMBOL - LIHAT SURAT",canvas,"outline","LIHAT SURAT",new Vector2(172,50),new Vector2(227,-329),18);
        UnityEventTools.AddPersistentListener(preview.onClick,game.ShowPreview);
        Button back=Button("TOMBOL - KEMBALI LEVEL",canvas,"primary","KEMBALI",new Vector2(155,50),new Vector2(411,-329),18,White);
        UnityEventTools.AddPersistentListener(back.onClick,game.GoToLevelSelect);
        Button finish=Button("TOMBOL - GAME OVER",canvas,"outline","SELESAI",new Vector2(163,50),new Vector2(596,-329),18);
        UnityEventTools.AddPersistentListener(finish.onClick,game.GoToGameOver);

        // Preview overlay (created before win overlay; hidden by default)
        Image shade=RawSprite("POPUP - LIHAT SURAT",canvas,Sprite("UI/navy"),new Vector2(1560,930),Vector2.zero,true);
        shade.color=new Color(.06f,.14f,.29f,.93f);
        game.previewPanel=shade.gameObject;
        CreateUIImage("KARTU PREVIEW",shade.transform,"surface",new Vector2(670,804),Vector2.zero);
        Text("JUDUL PREVIEW",shade.transform,"REFERENSI SURAT UTUH",30,Ink,new Vector2(570,60),new Vector2(0,354),
            TextAnchor.MiddleCenter,FontStyle.Bold);
        game.previewImage=RawSprite("GAMBAR SURAT UTUH",shade.transform,Sprite("Letters/Surat_Level_1"),
            new Vector2(435,616),new Vector2(0,2));
        Button closePrev=Button("TUTUP PREVIEW",shade.transform,"primary","TUTUP PREVIEW",new Vector2(245,55),new Vector2(0,-353),20,White);
        UnityEventTools.AddPersistentListener(closePrev.onClick,game.HidePreview);
        shade.gameObject.SetActive(false);

        Image win=RawSprite("POPUP - PUZZLE SELESAI",canvas,Sprite("UI/navy"),new Vector2(1560,930),Vector2.zero,true);
        win.color=new Color(.06f,.14f,.29f,.94f);
        game.winPanel=win.gameObject;
        CreateUIImage("KARTU HASIL",win.transform,"surface",new Vector2(700,510),Vector2.zero);
        Text("ICON HASIL",win.transform,"✓",82,Teal,new Vector2(200,90),new Vector2(0,163),TextAnchor.MiddleCenter,FontStyle.Bold);
        game.winTitle=Text("JUDUL HASIL",win.transform,"PUZZLE SELESAI!",40,Navy,new Vector2(600,70),new Vector2(0,80),TextAnchor.MiddleCenter,FontStyle.Bold);
        game.winDetails=Text("RINCIAN HASIL",win.transform,"Kamu berhasil menyusun surat!",23,Secondary,
            new Vector2(610,140),new Vector2(0,-14),TextAnchor.MiddleCenter);
        game.nextLevelButton=Button("TOMBOL LANJUT LEVEL",win.transform,"primary","LANJUT LEVEL",new Vector2(300,64),new Vector2(0,-127),24,White);
        UnityEventTools.AddPersistentListener(game.nextLevelButton.onClick,game.NextLevel);
        Button closeResult=Button("TOMBOL TUTUP HASIL",win.transform,"outline","KEMBALI KE PAPAN",new Vector2(300,50),new Vector2(0,-198),19);
        UnityEventTools.AddPersistentListener(closeResult.onClick,game.CloseResult);
        win.gameObject.SetActive(false);
    }

    static void AddTrackedRaycaster(GameObject canvas)
    {
        Type t=FindComponentType("TrackedDeviceGraphicRaycaster");
        if (t!=null) canvas.AddComponent(t);
    }

    static void EnsureEventSystem(Scene scene)
    {
        EventSystem e=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<EventSystem>(true)).FirstOrDefault();
        if(e==null)
        {
            GameObject go=new GameObject("EventSystem - JIGSAW");
            e=go.AddComponent<EventSystem>();
        }
        if (!e.gameObject.activeSelf) e.gameObject.SetActive(true);
        BaseInputModule[] modules=e.GetComponents<BaseInputModule>();
        Type xr=FindComponentType("XRUIInputModule");
        Type input=FindComponentType("InputSystemUIInputModule");
        // XRI memakai XRUIInputModule; bila modul desktop sudah ada, ganti di
        // scene duplikat ini saja (Scene08 asli tetap aman).
        if (xr!=null && !modules.Any(m=>m!=null && m.GetType()==xr))
        {
            foreach(BaseInputModule module in modules) if(module!=null) module.enabled=false;
            e.gameObject.AddComponent(xr);
        }
        else if (modules.Length==0)
            e.gameObject.AddComponent(input??typeof(StandaloneInputModule));
    }
    static Type FindComponentType(string shortName)
    {
        foreach(Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try{types=a.GetTypes();}catch(ReflectionTypeLoadException e){types=e.Types;}
            foreach(Type t in types) if(t!=null && t.Name==shortName && typeof(Component).IsAssignableFrom(t)) return t;
        }
        return null;
    }
    static void RegisterNewScene()
    {
        List<EditorBuildSettingsScene> list=EditorBuildSettings.scenes.ToList();
        if(!list.Any(s=>s.path==NewScene)) list.Add(new EditorBuildSettingsScene(NewScene,true));
        EditorBuildSettings.scenes=list.ToArray();
    }
}
#endif
