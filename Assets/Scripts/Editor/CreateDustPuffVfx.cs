using System.IO;
using UnityEditor;
using UnityEngine;

public static class CreateDustPuffVfx
{
    private const string ArtFolder = "Assets/Art/VFX";
    private const string PrefabFolder = "Assets/Prefabs/VFX";

    
    private static readonly string[] Pattern =
    {
        "..+##+..",
        ".+####+.",
        "+######+",
        "+######+",
        ".+####+.",
        "..+++++."
    };

    [MenuItem("Stuck Shift/VFX/Create Dust Puff Prefab")]
    private static void Create()
    {
        EnsureFolder("Assets/Art", "VFX");
        EnsureFolder("Assets/Prefabs", "VFX");

        
        string texPath = ArtFolder + "/Dust_Pixel.png";
        int h = Pattern.Length;
        int w = Pattern[0].Length;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int row = 0; row < h; row++)
        {
            for (int x = 0; x < w; x++)
            {
                char c = Pattern[row][x];
                Color px = c == '#' ? Color.white
                         : c == '+' ? new Color(1f, 1f, 1f, 0.5f)
                         : new Color(1f, 1f, 1f, 0f);
                tex.SetPixel(x, h - 1 - row, px);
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

        Texture2D dustTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        
        string matPath = ArtFolder + "/Mat_Particle_Dust.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.mainTexture = dustTex;
        EditorUtility.SetDirty(mat);

        
        var go = new GameObject("VFX_Move_Dust");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);  
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);     
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.35f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.82f, 0.78f, 0.70f),   
            new Color(0.65f, 0.65f, 0.65f));  
        main.gravityModifier = -0.02f;        
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 6) }); 

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 65f;                    
        shape.radius = 0.4f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.dampen = 0.15f;                 
        drag.limit = 0.5f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(1f, 1.3f)));        

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = mat;
        rend.sortingOrder = 4;               

        string prefabPath = PrefabFolder + "/VFX_Move_Dust.prefab";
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