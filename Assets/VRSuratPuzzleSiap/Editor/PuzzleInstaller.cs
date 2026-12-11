using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VRSurat.PuzzleSiap
{
    internal static class PuzzleInstaller
    {
        private const string Root = "Assets/VRSuratPuzzleSiap";
        private static readonly Color Navy = new Color32(14, 58, 113, 255);
        private static readonly Color Panel = new Color32(23, 76, 136, 255);
        private static readonly Color Edge = new Color32(111, 189, 237, 255);
        private static readonly Color Ink = new Color32(16, 53, 91, 255);

        private const string Destination = Root + "/Scene08_Puzzle_Ruangan.unity";

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorSceneManager.sceneOpened -= Opened;
            EditorSceneManager.sceneOpened += Opened;
            EditorApplication.delayCall += () => Prepare(SceneManager.GetActiveScene());
        }

        private static void Opened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == Destination) EditorApplication.delayCall += () => Prepare(scene);
        }

        private static void Prepare(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded ||
                scene.path != Destination || SceneManager.GetActiveScene() != scene) return;
            var marker = scene.GetRootGameObjects().FirstOrDefault(o => o.name == "Siapkan Puzzle");
            if (!marker) return;
            var paths = AssetDatabase.FindAssets("Scene03_PilihLevel t:Scene")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => Path.GetFileNameWithoutExtension(p) == "Scene03_PilihLevel" ? 0 : 1);
            foreach (var path in paths)
            {
                var source = SceneManager.GetSceneByPath(path);
                bool temporary = !source.isLoaded;
                if (temporary) source = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var roots = source.GetRootGameObjects();
                    if (!roots.Any(IsEnvironment) || !roots.Any(IsRig)) continue;
                    foreach (var obj in roots.Where(r => IsEnvironment(r) || IsVrRoot(r) ||
                        HasComponent(r, "Light", "XRDeviceSimulator", "XRInteractionSimulator")))
                    {
                        var copy = UnityEngine.Object.Instantiate(obj);
                        copy.name = obj.name;
                        SceneManager.MoveGameObjectToScene(copy, scene);
                    }
                    var cam = scene.GetRootGameObjects().Where(IsRig)
                        .SelectMany(o => o.GetComponentsInChildren<Camera>(true)).First();
                    var module = FindType("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
                    EnsureEventSystem(scene, module ?? typeof(StandaloneInputModule));
                    BuildScene(scene, cam, FindType("UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster"));
                    UnityEngine.Object.DestroyImmediate(marker);
                    Save(scene, Destination);
                    return;
                }
                finally { if (temporary) EditorSceneManager.CloseScene(source, true); }
            }
            Dialog("Scene03_PilihLevel dengan ENVIRONMENT dan XR Origin belum ditemukan. Impor folder ini ke proyek VR-SURAT yang berisi scene tersebut, lalu buka kembali Scene08_Puzzle_Ruangan.");
        }

        private static Type FindType(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(name);
                if (type != null) return type;
            }
            return null;
        }

        private static bool HasComponent(GameObject root, params string[] names)
        {
            return root.GetComponentsInChildren<Component>(true).Any(c => c != null && names.Contains(c.GetType().Name));
        }

        private static bool IsRig(GameObject root)
        {
            return HasComponent(root, "XROrigin", "XRRig");
        }

        private static bool IsEnvironment(GameObject root)
        {
            return root.name.StartsWith("ENVIRONMENT", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsVrRoot(GameObject root)
        {
            return IsRig(root) || HasComponent(root, "XRInteractionManager", "InputActionManager", "EventSystem");
        }

        private static void EnsureEventSystem(Scene scene, Type inputModuleType)
        {
            var systems = scene.GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<EventSystem>(true)).ToArray();
            var system = systems.FirstOrDefault(s => s.isActiveAndEnabled);
            if (system == null) system = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            foreach (var other in systems)
                if (other != system) other.enabled = false;
            foreach (var module in system.GetComponents<BaseInputModule>())
                if (module.GetType() != inputModuleType) module.enabled = false;

            var chosen = (BaseInputModule)system.GetComponent(inputModuleType);
            if (chosen == null)
            {
                chosen = (BaseInputModule)system.gameObject.AddComponent(inputModuleType);
                inputModuleType.GetMethod("AssignDefaultActions", Type.EmptyTypes)?.Invoke(chosen, null);
            }
            chosen.enabled = true;
        }

        private static void BuildScene(Scene scene, Camera camera, Type trackedRaycaster)
        {
            var ui = new GameObject("VR-SURAT Puzzle", typeof(RectTransform), typeof(Canvas), typeof(PuzzleScene));
            var canvas = ui.GetComponent<Canvas>();
            var rect = (RectTransform)ui.transform;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            rect.sizeDelta = new Vector2(1000, 563);
            rect.localScale = Vector3.one * .002f;
            var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            var origin = camera.transform.position;
            if (trackedRaycaster != null && camera.transform.localPosition.y < .15f)
                origin.y = Mathf.Max(origin.y, 1.5f);
            rect.position = origin + forward * 2.0f;
            rect.rotation = Quaternion.LookRotation(forward, Vector3.up);
            ui.AddComponent<GraphicRaycaster>();
            if (trackedRaycaster != null) ui.AddComponent(trackedRaycaster);
            if (!scene.GetRootGameObjects().Any(o => IsEnvironment(o) || o.name == "Lantai Puzzle"))
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Lantai Puzzle";
                floor.transform.position = new Vector3(origin.x, origin.y - 1.65f, origin.z) + forward;
                floor.transform.localScale = new Vector3(8, .1f, 8);
                floor.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                var light = new GameObject("Lampu Puzzle", typeof(Light)).GetComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(45, -30, 0);
            }

            var puzzle = ui.GetComponent<PuzzleScene>();
            var texturePaths = Directory.GetFiles(Root + "/Art", "Surat_*.png")
                .Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            puzzle.letters = texturePaths.Select(LoadReadable).ToArray();
            var background = Box(rect, "Panel Referensi", 0, 0, 1000, 563).gameObject.AddComponent<RawImage>();
            background.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Panel.png");
            background.raycastTarget = false;

            PanelBox(rect, "Surat Asli", 75, 114, 226, 301);
            PanelBox(rect, "Papan Puzzle", 316, 97, 316, 324);
            PanelBox(rect, "Potongan Puzzle", 643, 114, 282, 301);
            Label(rect, "Surat asli", "SURAT ASLI", 84, 121, 208, 32, 20, Color.white, TextAnchor.MiddleCenter);
            Label(rect, "Rak", "POTONGAN PUZZLE", 650, 121, 268, 32, 20, Color.white, TextAnchor.MiddleCenter);
            Label(rect, "Petunjuk surat", "Gunakan Hint Surat", 87, 205, 202, 105, 16, Color.white, TextAnchor.MiddleCenter);
            puzzle.original = Box(rect, "Gambar Surat Asli", 102, 160, 172, 215).gameObject.AddComponent<RawImage>();
            puzzle.original.raycastTarget = false;
            puzzle.original.texture = puzzle.letters.FirstOrDefault();
            puzzle.original.enabled = false;

            puzzle.board = Box(rect, "Posisi Potongan", 363, 111, 224, 280);
            puzzle.rack = Box(rect, "Rak Potongan", 654, 157, 260, 249);
            puzzle.hint = Action(rect, "HINT SURAT", 82, 433, 193, 42);
            puzzle.hintCount = Label(rect, "Jumlah Hint", "", 293, 433, 245, 42, 21, Ink, TextAnchor.MiddleLeft);
            puzzle.progress = Label(rect, "Progres", "Surat 1/30", 600, 433, 156, 42, 21, Ink, TextAnchor.MiddleRight);
            puzzle.home = Action(rect, "Menu", 793, 433, 125, 42);
            puzzle.feedback = Label(rect, "Umpan Balik", "Pilih potongan, lalu arahkan ke tempatnya di papan.",
                86, 483, 824, 33, 19, Ink, TextAnchor.MiddleLeft);
        }

        private static Texture2D LoadReadable(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static void PanelBox(RectTransform parent, string name, float x, float y, float w, float h)
        {
            Fill(Box(parent, name, x, y, w, h), Edge);
            Fill(Box(parent, name + " Latar", x + 3, y + 3, w - 6, h - 6), Panel);
        }

        private static Text Label(RectTransform parent, string name, string value, float x, float y, float w,
            float h, int size, Color color, TextAnchor align)
        {
            var label = Box(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
#if UNITY_2022_2_OR_NEWER
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            label.text = value;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = align;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private static Image Fill(RectTransform rect, Color color, bool clickable = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = clickable;
            return image;
        }

        private static Button Action(RectTransform parent, string title, float x, float y, float w, float h)
        {
            var rect = Box(parent, title, x, y, w, h);
            var image = Fill(rect, Navy, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(rect, "Label", title, 0, 0, w, h, 20, Color.white, TextAnchor.MiddleCenter);
            return button;
        }

        private static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                Dialog("Unity gagal menyimpan scene puzzle.");
                return;
            }

            var scenes = EditorBuildSettings.scenes;
            if (!scenes.Any(s => s.path == path))
                EditorBuildSettings.scenes = scenes.Concat(new[] { new EditorBuildSettingsScene(path, true) }).ToArray();
            Selection.activeGameObject = scene.GetRootGameObjects().First(o => o.GetComponent<PuzzleScene>() != null);
            Debug.Log("VR-SURAT: scene puzzle siap di " + path);
        }

        private static void Dialog(string message)
        {
            EditorUtility.DisplayDialog("VR-SURAT Puzzle", message, "OK");
        }
    }
}
