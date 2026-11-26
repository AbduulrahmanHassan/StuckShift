using System.IO;
using UnityEditor;
using UnityEngine;

public static class CreateHairStringsVfx
{
    private const string ArtFolder = "Assets/Art/VFX";
    private const string PrefabFolder = "Assets/Prefabs/VFX";

    private const int FrameSize = 6;  
    private const int FrameCount = 4;

    
    private static readonly string[][] Frames =
    {
        new[] 
        {
            "..##..",
            ".#....",
            "..#...",
            "...#..",
            ".##...",
            "#....."
        },
        new[] 
        {
            ".###..",
            "#...#.",
            "#.....",
            ".#....",
            "..##..",
            "....#."
        },
        new[] 
        {
            "....##",
            "...#..",
            "..#...",
            "..#...",
            ".#....",
            "#....."
        },
        new[] 
        {
            "..#...",
            ".##...",
            ".#....",
            ".#....",
            ".##...",
            "..###."
        }
    };

    [MenuItem("Stuck Shift/VFX/Create Hair Strings Prefab")]
    private static void Create()
    {
        EnsureFolder("Assets/Art", "VFX");
        EnsureFolder("Assets/Prefabs", "VFX");

        
        string texPath = ArtFolder + "/Hair_Pixel.png";
        int w = FrameSize * FrameCount;
        int h = FrameSize;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));

        for (int f = 0; f < FrameCount; f++)
        {
            for (int row = 0; row < FrameSize; row++)
            {
                for (int x = 0; x < FrameSize; x++)
                {
                    if (Frames[f][row][x] == '#')
                        tex.SetPixel(f * FrameSize + x, h - 1 - row, Color.white);
                }
            }
        }
        tex.Apply();
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(texPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        Texture2D hairTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        
        string matPath = ArtFolder + "/Mat_Particle_Hair.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.mainTexture = hairTex;
        EditorUtility.SetDirty(mat);

        
        var go = new GameObject("VFX_Move_Hair");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);  
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.45f);      
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.30f, 0.18f, 0.10f),   
            new Color(0.62f, 0.45f, 0.30f));  
        main.gravityModifier = 0.6f;         
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) }); 

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;               
        noise.frequency = 0.8f;
        noise.scrollSpeed = 0.4f;

        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.mode = ParticleSystemAnimationMode.Grid;
        tsa.numTilesX = FrameCount;
        tsa.numTilesY = 1;
        tsa.animation = ParticleSystemAnimationType.SingleRow;
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        tsa.cycleCount = 1;

        
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = mat;
        rend.sortingOrder = 5;

        string prefabPath = PrefabFolder + "/VFX_Move_Hair.prefab";
        PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Debug.Log("Created " + prefabPath);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}