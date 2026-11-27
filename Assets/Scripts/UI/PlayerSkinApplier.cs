using System;
using UnityEngine;

/// <summary>Remembers which costume the player picked (survives scene changes and restarts).</summary>
public static class SkinSelection
{
    private const string Key = "SelectedSkin";

    public static int Index
    {
        get => PlayerPrefs.GetInt(Key, 0);
        set
        {
            PlayerPrefs.SetInt(Key, value);
            PlayerPrefs.Save();
        }
    }
}

/// <summary>
/// Put this on the player (menu AND gameplay scene). It applies the saved costume on load.
/// Each costume is an Animator Controller (idle + sleep animations with the 'Sleeping' bool),
/// or just a single sprite if you don't have animations for it yet.
/// </summary>
public class PlayerSkinApplier : MonoBehaviour
{
    [Serializable]
    public class CloakColors
    {
        public Color fill = Color.white;
        public Color outline = new Color(0.1f, 0.05f, 0.1f);
    }

    [Serializable]
    public class Skin
    {
        public string displayName = "Default";
        [Tooltip("Animator Controller for this costume (idle + sleep).")]
        public RuntimeAnimatorController animator;
        [Tooltip("Used only if no Animator Controller is set.")]
        public Sprite staticSprite;
        [Tooltip("One entry per object in 'Cloaks' (same order). Element 0 colours the first Hair2D, element 1 the second.")]
        public CloakColors[] cloakColors = new CloakColors[2];
        [Tooltip("Colour for the extra sprites / line renderers below, and the fallback for any Hair2D without its own entry.")]
        public Color cloakColor = Color.white;
        [Tooltip("Fallback outline colour (generated parts only).")]
        public Color cloakOutlineColor = new Color(0.1f, 0.05f, 0.1f);

        [Header("Gameplay Environment")]
        [Tooltip("Palette used by the procedural keyboard background and walls for this skin.")]
        public KeyColorPalette environmentPalette;
    }

    [SerializeField] private Skin[] skins;

    [Header("Body (optional)")]
    [Tooltip("The character's main SpriteRenderer. Set this if the cloak is a child, so the script doesn't pick the cloak by mistake.")]
    [SerializeField] private SpriteRenderer bodyRenderer;

    [Header("Cloak")]
    [Tooltip("Every object with a Hair2D script (cloak, hair, scarf...). They all get this skin's cloak colours.")]
    [SerializeField] private Hair2D[] cloaks;
    [Tooltip("Extra non-Hair2D sprites that should also get the cloak colour (optional). Every sprite that should get the cloak colour: the cloak, anchor pieces, clasp, ties...")]
    [SerializeField] private SpriteRenderer[] cloakRenderers;
    [Tooltip("Only if the cloak or its anchors are drawn with Line Renderers.")]
    [SerializeField] private LineRenderer[] cloakLines;

    [Header("Environment (Gameplay scene only)")]
    [Tooltip("Assign the KeyBackgroundGenerator in the gameplay scene. Leave empty in the Main Menu scene.")]
    [SerializeField] private KeyBackgroundGenerator environmentGenerator;

    private Animator anim;
    private SpriteRenderer sr;
    private int current;

    public string CurrentName =>
        (skins != null && skins.Length > 0) ? skins[current].displayName : string.Empty;

    private void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        sr = bodyRenderer != null ? bodyRenderer : GetComponentInChildren<SpriteRenderer>();

        if (skins == null || skins.Length == 0) return;
        current = Mathf.Clamp(SkinSelection.Index, 0, skins.Length - 1);
        Apply(current);
    }

    public void NextSkin()
    {
        if (skins == null || skins.Length == 0) return;
        current = (current + 1) % skins.Length;
        SkinSelection.Index = current;
        Apply(current);
    }

    public void SetSkin(int index)
    {
        if (skins == null || skins.Length == 0) return;
        current = Mathf.Clamp(index, 0, skins.Length - 1);
        SkinSelection.Index = current;
        Apply(current);
    }

    private void Apply(int index)
    {
        Skin skin = skins[index];

        if (skin.animator != null && anim != null)
        {
            anim.enabled = true;
            anim.runtimeAnimatorController = skin.animator;
        }
        else if (skin.staticSprite != null && sr != null)
        {
            if (anim != null) anim.enabled = false;
            sr.sprite = skin.staticSprite;
        }

        ApplyCloakColor(skin);

        // In the gameplay scene, select the palette matching this saved skin.
        // In the Main Menu scene, environmentGenerator should be left unassigned.
        if (environmentGenerator != null)
        {
            if (skin.environmentPalette != null)
                environmentGenerator.SetPaletteForNextGeneration(skin.environmentPalette);
            else
                Debug.LogWarning(
                    $"PlayerSkinApplier: Skin '{skin.displayName}' has no Environment Palette assigned.",
                    this
                );
        }
    }

    private void ApplyCloakColor(Skin skin)
    {
        Color color = skin.cloakColor;

        if (cloaks != null)
        {
            for (int i = 0; i < cloaks.Length; i++)
            {
                if (cloaks[i] == null) continue;

                bool hasOwn = skin.cloakColors != null && i < skin.cloakColors.Length && skin.cloakColors[i] != null;
                Color fill = hasOwn ? skin.cloakColors[i].fill : skin.cloakColor;
                Color outline = hasOwn ? skin.cloakColors[i].outline : skin.cloakOutlineColor;
                cloaks[i].SetColors(fill, outline);
            }
        }

        if (cloakRenderers != null)
            foreach (SpriteRenderer r in cloakRenderers)
                if (r != null) r.color = color;

        if (cloakLines != null)
            foreach (LineRenderer l in cloakLines)
                if (l != null) { l.startColor = color; l.endColor = color; }
    }
}
