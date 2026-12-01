using UnityEngine;
using Verse;

namespace ColonyHistory;

// The tab's size as a share of its usual size; saved under the same keys UI Rethemed - Core's TabSize uses
public sealed class WindowSize
{
    public readonly FloatRange widthRange;
    public readonly FloatRange heightRange;
    public readonly bool canFit;
    public bool fitWidth;
    public float widthScale = 1f;
    public bool fitHeight;
    public float heightScale = 1f;
    private Vector2 sizedFor;

    public WindowSize(FloatRange width, FloatRange height, bool canFit)
    {
        widthRange = width;
        heightRange = height;
        this.canFit = canFit;
    }

    public bool IsDefault => !fitWidth && !fitHeight && widthScale == 1f && heightScale == 1f;

    public void Look()
    {
        Scribe_Values.Look(ref fitWidth, "fitWidth", false);
        Scribe_Values.Look(ref widthScale, "widthScale", 1f);
        Scribe_Values.Look(ref fitHeight, "fitHeight", false);
        Scribe_Values.Look(ref heightScale, "heightScale", 1f);
        widthScale = Mathf.Clamp(widthScale, widthRange.min, widthRange.max);
        heightScale = Mathf.Clamp(heightScale, heightRange.min, heightRange.max);
        fitWidth &= canFit;
        fitHeight &= canFit;
    }

    public Vector2 Size(Vector2 usual)
    {
        float x = fitWidth ? UI.screenWidth : Mathf.Min(UI.screenWidth, usual.x * widthScale);
        float y = fitHeight ? UI.screenHeight : Mathf.Min(UI.screenHeight, usual.y * heightScale);
        return new Vector2(x, y);
    }

    public void Follow(Window window, Vector2 wanted)
    {
        if (wanted == sizedFor) return;
        sizedFor = wanted;
        window.Notify_ResolutionChanged();
    }

    public void Reset()
    {
        fitWidth = false;
        fitHeight = false;
        widthScale = 1f;
        heightScale = 1f;
    }
}
