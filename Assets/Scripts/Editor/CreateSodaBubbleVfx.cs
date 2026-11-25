using System.IO;
using UnityEditor;
using UnityEngine;

public static class CreateSodaBubbleVfx
{
    private const string ArtFolder = "Assets/Art/VFX";
    private const string PrefabFolder = "Assets/Prefabs/VFX";

    
    private static readonly string[] Pattern =
    {
        "..####..",
        ".#....#.",
        "#.#....#",
        "#......#",
        "#......#",
        "#......#",
        ".#....#.",
        "..####.."
    };

    [MenuItem("Stuck Shift/VFX/Create Soda Bubble Prefab")]
    private static void Create()
    {
        EnsureFolder("Assets/Art", "VFX");
        EnsureFolder("Assets/Prefabs", "VFX");

       
        string texPath = ArtFolder + "/Bubble_Pixel.png";
        int h = Pattern.Length;
        int w = Pattern[0].Length;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int row = 0; row < h; row++)
        {
            for (int x = 0; x < w; x++)
            {
                bool on = Pattern[row][x] == '#';
                tex.SetPixel(x, h - 1 - row, on ? Color.white : new Color(1f, 1f, 1f, 0f));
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

        Texture2D bubbleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        
        string matPath = ArtFolder + "/Mat_Particle_Pixel.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.mainTexture = bubbleTex;
        EditorUtility.SetDirty(mat);

        
        var go = new GameObject("VFX_Move_Soda");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);   
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.82f, 0.35f),   
            new Color(1f, 1f, 0.90f));     
        main.gravityModifier = -0.1f;     
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 50;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) }); 

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 20f;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.3f;
        noise.frequency = 1f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.7f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 1f)));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = mat;
        rend.sortingOrder = 5;

        string prefabPath = PrefabFolder + "/VFX_Move_Soda.prefab";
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