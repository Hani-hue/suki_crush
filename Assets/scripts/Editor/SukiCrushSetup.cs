using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SukiCrush.EditorTools
{
    /// <summary>Membuat ulang aset kitab, prefab candy, dan 4 scene. Menu: SukiCrush > Setup Project.</summary>
    public static class SukiCrushSetup
    {
        [MenuItem("SukiCrush/Setup Project (buat ulang scene)")]
        public static void Run()
        {
            ImportSprites();

            Directory.CreateDirectory("Assets/Resources/Kitab");
            Directory.CreateDirectory("Assets/Prefabs");
            AssetDatabase.Refresh();
            Kitab(1, k => k.damageBonus = new[] { 0.5f, 0.75f, 1f });
            Kitab(2, k => k.healPerTurn = new[] { 0.05f, 0.07f, 0.1f });
            Kitab(3, k => k.defBonus = new[] { 50f, 75f, 100f });
            Kitab(4, k => { k.enemyDebuff = new[] { 0.5f, 0.6f, 0.7f }; k.bossDebuff = new[] { 0.25f, 0.3f, 0.35f }; });
            Kitab(5, k => k.reviveHp = new[] { 0.5f, 0.6f, 0.75f });

            var prefab = CandyPrefab();
            Scene(Scenes.Menu, () => new GameObject("MainMenuUI").AddComponent<MainMenuUI>());
            Scene(Scenes.Levels, () => new GameObject("LevelSelectUI").AddComponent<LevelSelectUI>());
            Scene(Scenes.Game, () =>
            {
                var board = new GameObject("Board").AddComponent<BoardView>();
                board.transform.position = new Vector3(3.65f, -0.55f, 0);
                board.SetPrefab(prefab);
                new GameObject("BattleController").AddComponent<BattleController>().SetBoard(board);
            });
            Scene(Scenes.Result, () => new GameObject("ResultUI").AddComponent<ResultUI>());

            EditorBuildSettings.scenes = System.Array.ConvertAll(
                new[] { Scenes.Menu, Scenes.Levels, Scenes.Game, Scenes.Result },
                n => new EditorBuildSettingsScene(ScenePath(n), true));
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath(Scenes.Menu));
            Debug.Log("SukiCrush: setup selesai");
        }

        /// <summary>Atur import semua gambar di Resources sebagai sprite.</summary>
        [MenuItem("SukiCrush/Atur Import Gambar")]
        public static void ImportSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = path.Contains("/Candies/") || path.Contains("/VFX/Bingkai") || path.Contains("/UI/Kit/");   // foto diperkecil di papan, mipmap mencegah bergerigi
                ti.alphaIsTransparency = true;
                bool box = path.EndsWith("kotak.png");
                ti.spritePixelsPerUnit = box ? 128 : 100;
                ti.spriteBorder = box ? Vector4.one * 32 : Border(System.IO.Path.GetFileName(path));
                if (path.Contains("/UI/Kit/")) ti.textureCompression = TextureImporterCompression.Uncompressed;   // jaga tepi tajam
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(s);
                ti.SaveAndReimport();
            }
        }

        /// <summary>Tepi 9-slice kit UI. Tengahnya disisakan tipis supaya garis dua nada tetap di tengah.</summary>
        static Vector4 Border(string file) =>
            file.StartsWith("Button") ? new Vector4(60, 60, 60, 60) :
            file.StartsWith("Panel") ? new Vector4(60, 60, 60, 60) :
            file.StartsWith("Bar") ? new Vector4(20, 20, 20, 20) : Vector4.zero;

        static string ScenePath(string n) => $"Assets/Scenes/{n}.unity";

        static void Kitab(int chapter, System.Action<KitabData> fill)
        {
            string path = $"Assets/Resources/Kitab/Chapter{chapter}.asset";
            var k = AssetDatabase.LoadAssetAtPath<KitabData>(path);
            if (k != null) return;   // jangan timpa hasil tuning
            k = ScriptableObject.CreateInstance<KitabData>();
            k.chapter = chapter;
            k.title = "Kitab Chapter " + chapter;
            fill(k);
            AssetDatabase.CreateAsset(k, path);
        }

        static CandyView CandyPrefab()
        {
            var box = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/kotak.png");
            var root = new GameObject("Candy");
            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = Vector2.one;
            var view = root.AddComponent<CandyView>();

            SpriteRenderer Quad(string n, float scale, int order)
            {
                var sr = new GameObject(n).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(root.transform, false);
                sr.transform.localScale = Vector3.one * scale;
                sr.sprite = box;
                sr.sortingOrder = order;
                return sr;
            }
            TextMesh Text(string n, float y, float size, FontStyle style)
            {
                var t = new GameObject(n).AddComponent<TextMesh>();
                t.transform.SetParent(root.transform, false);
                t.transform.localPosition = new Vector3(0, y, 0);
                t.anchor = TextAnchor.MiddleCenter;
                t.alignment = TextAlignment.Center;
                t.fontSize = 64;
                t.characterSize = size;
                t.fontStyle = style;
                return t;
            }

            view.Setup(Quad("Body", 0.9f, 1), Quad("Frame", 1.04f, 0),
                Text("Number", 0f, 0.095f, FontStyle.Bold),
                Text("SpecialTag", -0.33f, 0.028f, FontStyle.Bold),
                Text("MutationTag", 0.33f, 0.028f, FontStyle.Bold));
            var saved = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Candy.prefab");
            Object.DestroyImmediate(root);
            return saved.GetComponent<CandyView>();
        }

        static void Scene(string name, System.Action build)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            UIKit.FitCamera(cam);
            build();
            EditorSceneManager.SaveScene(scene, ScenePath(name));
        }
    }
}
