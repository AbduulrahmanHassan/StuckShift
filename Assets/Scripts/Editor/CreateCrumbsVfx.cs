using System.IO;
using UnityEditor;
using UnityEngine;

public static class CreateCrumbsVfx
{
    private const string ArtFolder = "Assets/Art/VFX";
    private const string PrefabFolder = "Assets/Prefabs/VFX";

    private const int FrameSize = 5;   
    private const int FrameCount = 3;

    
    private static readonly string[][] Frames =
    {
        new[] // chunk
        {
            ".###.",
            "#####",
            "####+",
            "####+",
            ".++++"
        },
        new[] // shard
        {
            "#....",
            "###..",
            "####.",
            ".####",
            "..+++"
        },
        new[] // speck
        {
            ".....",
            ".##..",
            "####.",
            ".+++.",
            "....."
        }
    };

    [MenuItem("Stuck Shift/VFX/Create Crumbs Prefab")]
    private static void Create()
    {
        EnsureFolder("Assets/Art", "VFX");
        EnsureFolder("Assets/Prefabs", "VFX");

        
        string texPath = ArtFolder + "/Crumbs_Pixel.png";
        int w = FrameSize * FrameCount;
        int h = FrameSize;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int f = 0; f < FrameCount; f++)
        {
            for (int row = 0; row < FrameSize; row++)
            {
                for (int x = 0; x < FrameSize; x++)
                {
                    char c = Frames[f][row][x];
                    Color px = c == '#' ? Color.white
                             : c == '+' ? new Color(0.7f, 0.7f, 0.7f, 1f)
                             : new Color(1f, 1f, 1f, 0f);
                    tex.SetPixel(f * FrameSize + x, h - 1 - row, px);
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

        Texture2D crumbTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        
        string matPath = ArtFolder + "/Mat_Particle_Crumbs.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.mainTexture = crumbTex;
        EditorUtility.SetDirty(mat);

        
        var go = new GameObject("VFX_Move_Crumbs");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);          
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);       
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.80f, 0.66f, 0.42f),   
            new Color(0.55f, 0.38f, 0.20f));  
        main.gravityModifier = 2.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 7) }); 

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 45f;
        shape.radius = 0.3f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

       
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
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.8f, 1f),
            new Keyframe(1f, 0.5f)));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = mat;
        rend.sortingOrder = 5;

        string prefabPath = PrefabFolder + "/VFX_Move_Crumbs.prefab";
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