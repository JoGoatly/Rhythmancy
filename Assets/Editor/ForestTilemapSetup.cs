using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace RhythmWitchClone.EditorTools
{
    public static class ForestTilemapSetup
    {
        const string Folder = "Assets/Art/ForestTiles";
        const string Source = "Assets/Art/Handdrawn/Map-Assets/";
        static readonly string[] Scenes = { "Tutorial", "Tutorial Level", "SafeZone", "Stage2", "Stage3", "Stage4", "Stage5" };

        [MenuItem("Tools/Rhythmancy/Create Forest Tilemaps")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                CreateTiles();
                CreatePalette();
                foreach (var name in Scenes)
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
                    var root = GameObject.Find("Handdrawn Forest Map");
                    if (root == null) throw new InvalidOperationException(name + ": forest missing");
                    ConvertGround(root.transform);
                    EditorSceneManager.SaveScene(scene);
                }
                AssetDatabase.SaveAssets();
                Validate();
                Debug.Log("FOREST_TILEMAP_OK: seven scenes, 480 ground cells each, eight ground tiles and seven decoration tiles.");
            }
            finally { if (!Application.isBatchMode) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        static void CreateTiles()
        {
            Directory.CreateDirectory(Folder);
            string sheet = Folder + "/Ground.jpeg";
            if (!File.Exists(sheet)) File.Copy(Source + "Map-Background.jpeg", sheet);
            AssetDatabase.Refresh();
            var importer = (TextureImporter)AssetImporter.GetAtPath(sheet);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var sprites = new SpriteMetaData[8];
            for (int y = 0; y < 2; y++) for (int x = 0; x < 4; x++)
                sprites[y * 4 + x] = new SpriteMetaData {
                    name = $"Ground_{x}_{y}", pivot = Vector2.one * .5f,
                    rect = new Rect(x * width / 4, y * height / 2,
                        (x + 1) * width / 4 - x * width / 4, (y + 1) * height / 2 - y * height / 2)
                };
#pragma warning disable CS0618
            importer.spritesheet = sprites;
#pragma warning restore CS0618
            importer.SaveAndReimport();
            foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>())
                SaveTile(sprite.name, sprite, new Vector2(3, 2.7f));
            foreach (string name in new[] { "Baum", "Busch01", "Busch2", "Blume", "Stein01", "Stein2", "NotenStein" })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Source + name + ".png");
                if (sprite == null) throw new InvalidOperationException("Missing sprite " + name);
                float heightInWorld = name == "Baum" ? 4 : name == "Blume" ? .5f : 1;
                SaveTile(name, sprite, new Vector2(heightInWorld * sprite.bounds.size.x / sprite.bounds.size.y, heightInWorld));
            }
        }

        static void SaveTile(string name, Sprite sprite, Vector2 size)
        {
            string path = Folder + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            tile.transform = Matrix4x4.Scale(new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1));
            tile.flags = TileFlags.LockTransform;
            EditorUtility.SetDirty(tile);
        }

        static void CreatePalette()
        {
            const string path = Folder + "/Forest Palette.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            GridPaletteUtility.CreateNewPalette(Folder, "Forest Palette", GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Manual, new Vector3(3, 2.7f, 1), GridLayout.CellSwizzle.XYZ);
            var palette = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map = palette.GetComponentInChildren<Tilemap>();
                for (int y = 0; y < 2; y++) for (int x = 0; x < 4; x++)
                    map.SetTile(new Vector3Int(x,y,0), AssetDatabase.LoadAssetAtPath<Tile>($"{Folder}/Ground_{x}_{y}.asset"));
                string[] props = { "Baum", "Busch01", "Busch2", "Blume", "Stein01", "Stein2", "NotenStein" };
                for (int i = 0; i < props.Length; i++)
                    map.SetTile(new Vector3Int(i,-3,0), AssetDatabase.LoadAssetAtPath<Tile>($"{Folder}/{props[i]}.asset"));
                PrefabUtility.SaveAsPrefabAsset(palette, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(palette); }
        }

        public static void CapturePreview()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial Level.unity");
            var camera = Camera.main;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.gameObject.SetActive(false);
            var target = new RenderTexture(1600, 900, 24);
            target.Create();
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Captures");
            File.WriteAllBytes("Captures/forest-tilemap.png", image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }

        // Also called by the existing map builder so rebuilding artwork retains real tilemaps.
        public static void ConvertGround(Transform root)
        {
            if (root.Find("Forest Grid") != null) return;
            if (AssetDatabase.LoadAssetAtPath<Tile>(Folder + "/Ground_0_0.asset") == null) CreateTiles();
            var grass = root.Cast<Transform>().Where(t => t.name.StartsWith("Grass ", StringComparison.Ordinal)).ToArray();
            if (grass.Length != 60) throw new InvalidOperationException("Expected 60 legacy ground sprites, found " + grass.Length);
            Vector3 corner = grass.Select(t => t.position).Aggregate(Vector3.Min) - new Vector3(6, 0, 2.7f);
            var grid = new GameObject("Forest Grid", typeof(Grid)).GetComponent<Grid>();
            grid.transform.SetParent(root, false);
            grid.transform.position = corner;
            grid.transform.rotation = Quaternion.Euler(90, 0, 0);
            grid.cellSize = new Vector3(3, 2.7f, 1);
            var map = new GameObject("Ground Tilemap", typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();
            map.transform.SetParent(grid.transform, false);
            map.GetComponent<TilemapRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Handdrawn/Drawing-Map-Background.mat");
            var tiles = new Tile[4, 2];
            for (int y = 0; y < 2; y++) for (int x = 0; x < 4; x++)
                tiles[x,y] = AssetDatabase.LoadAssetAtPath<Tile>($"{Folder}/Ground_{x}_{y}.asset");
            for (int y = 0; y < 20; y++) for (int x = 0; x < 24; x++)
                map.SetTile(new Vector3Int(x,y,0), tiles[x % 4,y % 2]);
            foreach (var old in grass) Object.DestroyImmediate(old.gameObject);
        }

        public static void Validate()
        {
            foreach (string name in Scenes)
            {
                EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
                var root = GameObject.Find("Handdrawn Forest Map").transform;
                var map = root.GetComponentInChildren<Tilemap>();
                if (map == null || map.GetUsedTilesCount() != 8) throw new Exception(name + ": missing tiles");
                int count = 0;
                foreach (var cell in map.cellBounds.allPositionsWithin)
                    if (map.HasTile(cell)) { count++; if (map.GetSprite(cell) == null) throw new Exception("Missing sprite"); }
                if (count != 480 || root.Cast<Transform>().Any(t => t.name.StartsWith("Grass ")))
                    throw new Exception(name + ": incorrect ground conversion");
                if (root.Find("Walkable ground").GetComponent<BoxCollider>() == null)
                    throw new Exception(name + ": ground collision missing");
                Debug.Log("FOREST_TILEMAP_VALIDATED: " + name + " (480 cells)");
            }
        }
    }
}
