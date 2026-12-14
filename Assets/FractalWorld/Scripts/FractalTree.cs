using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grows a fractal tree at runtime.
/// Every cycle, each branch tip splits into two shorter, thinner branches,
/// so the tree has 2^(cycles + 1) - 1 branches in total.
/// Change "Cycles" (or any other value) in the Inspector, even during Play, and the tree is rebuilt.
/// </summary>
[DisallowMultipleComponent]
public class FractalTree : MonoBehaviour
{
    const int MaxCycles = 12; // 8191 branches; more than this gets slow

    [Header("Fractal")]
    [Tooltip("How many times every branch splits. 0 = only the trunk.")]
    [Range(0, MaxCycles)] public int cycles = 7;

    [Tooltip("Angle in degrees between a branch and each of its two children.")]
    [Range(0f, 90f)] public float branchAngle = 25f;

    [Tooltip("Child length = parent length x this value.")]
    [Range(0.3f, 0.9f)] public float lengthRatio = 0.72f;

    [Tooltip("Child width = parent width x this value.")]
    [Range(0.3f, 0.95f)] public float widthRatio = 0.68f;

    [Min(0.01f)] public float trunkLength = 2.4f;
    [Min(0.01f)] public float trunkWidth = 0.4f;

    [Header("Look")]
    public Color trunkColor = new Color(0.42f, 0.26f, 0.15f);
    public Color tipColor = new Color(1f, 0.55f, 0.75f);
    [Tooltip("Optional. Leave empty to use the built-in Sprites/Default shader.")]
    public Material branchMaterial;

    [Header("Info (read only)")]
    [SerializeField] int branchCount;

    readonly List<GameObject> branches = new List<GameObject>();
    Texture2D pixelTexture;
    Sprite unitSprite;
    Material fallbackMaterial;
    int builtSettings; // fingerprint of the settings the current tree was built with

    void Start() => Rebuild();

    // Every frame, compare the Inspector values with the ones the tree was built from.
    // If anything changed (e.g. you dragged "Cycles"), rebuild the tree.
    void Update()
    {
        if (SettingsFingerprint() != builtSettings) Rebuild();
    }

    [ContextMenu("Rebuild Now")]
    public void Rebuild()
    {
        if (!Application.isPlaying) return; // the fractal only exists at runtime

        cycles = Mathf.Clamp(cycles, 0, MaxCycles);
        Clear();
        EnsureResources();
        Grow(Vector2.zero, 90f, trunkLength, trunkWidth, 0);
        branchCount = branches.Count;
        builtSettings = SettingsFingerprint();
    }

    int SettingsFingerprint() =>
        System.HashCode.Combine(
            System.HashCode.Combine(cycles, branchAngle, lengthRatio, widthRatio, trunkLength, trunkWidth),
            trunkColor, tipColor, branchMaterial);

    // Recursive step: draw one branch, then split its tip into two children.
    void Grow(Vector2 start, float angle, float length, float width, int cycle)
    {
        float radians = angle * Mathf.Deg2Rad;
        Vector2 end = start + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * length;
        CreateBranch(start, end, angle, length, width, cycle);

        if (cycle >= cycles) return;

        float childLength = length * lengthRatio;
        float childWidth = width * widthRatio;
        Grow(end, angle + branchAngle, childLength, childWidth, cycle + 1);
        Grow(end, angle - branchAngle, childLength, childWidth, cycle + 1);
    }

    void CreateBranch(Vector2 start, Vector2 end, float angle, float length, float width, int cycle)
    {
        var branch = new GameObject($"Branch (cycle {cycle})");
        var t = branch.transform;
        t.SetParent(transform, false);
        t.localPosition = (start + end) * 0.5f;
        t.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
        // a little extra length so neighbouring branches overlap at the joints
        t.localScale = new Vector3(width, length + width * 0.5f, 1f);

        var sr = branch.AddComponent<SpriteRenderer>();
        sr.sprite = unitSprite;
        sr.sharedMaterial = branchMaterial != null ? branchMaterial : fallbackMaterial;
        sr.color = Color.Lerp(trunkColor, tipColor, cycles == 0 ? 0f : (float)cycle / cycles);
        sr.sortingOrder = cycle; // thinner branches draw on top of thicker ones

        branches.Add(branch);
    }

    void Clear()
    {
        foreach (var branch in branches)
            if (branch != null) Destroy(branch);
        branches.Clear();
        branchCount = 0;
    }

    // A 1x1 white sprite (1 unit square) that every branch stretches and tints.
    void EnsureResources()
    {
        if (unitSprite == null)
        {
            pixelTexture = new Texture2D(1, 1) { name = "FractalPixel", filterMode = FilterMode.Point };
            pixelTexture.SetPixel(0, 0, Color.white);
            pixelTexture.Apply();
            unitSprite = Sprite.Create(pixelTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            unitSprite.name = "FractalBranch";
        }

        if (branchMaterial == null && fallbackMaterial == null)
            fallbackMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    void OnDestroy()
    {
        if (unitSprite != null) Destroy(unitSprite);
        if (pixelTexture != null) Destroy(pixelTexture);
        if (fallbackMaterial != null) Destroy(fallbackMaterial);
    }
}
