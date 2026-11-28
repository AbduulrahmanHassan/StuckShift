using UnityEngine;

/// <summary>
/// A reusable colour set for the key background. Create one per look:
/// Project window > right-click > Create > Key Background > Color Palette.
/// </summary>
[CreateAssetMenu(fileName = "KeyColorPalette", menuName = "Key Background/Color Palette")]
public class KeyColorPalette : ScriptableObject
{
    [Tooltip("Just a label for you.")]
    public string paletteName = "New Palette";

    [Header("Keys")]
    [Tooltip("Colour of the farthest layer (usually dark).")]
    public Color farColor = new Color(0.10f, 0.11f, 0.22f, 1f);
    [Tooltip("Colour of the nearest layer (usually lighter).")]
    public Color nearColor = new Color(0.50f, 0.56f, 0.85f, 1f);

    [Header("Walls")]
    [Tooltip("Also recolour the playfield walls with this palette (needs PlayfieldWalls linked to the generator).")]
    public bool tintWalls = true;
    [Tooltip("Colour applied to the wall sprites. White keeps the sprite's own colours.")]
    public Color wallColor = new Color(0.20f, 0.22f, 0.42f, 1f);

    [Header("Camera")]
    [Tooltip("Also change the camera's background colour to match. " +
             "The camera needs Clear Flags = Solid Color to show it.")]
    public bool overrideCameraBackground = false;
    public Color cameraBackground = new Color(0.04f, 0.05f, 0.11f, 1f);
}
