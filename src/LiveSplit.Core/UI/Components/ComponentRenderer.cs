using LiveSplit.Model;
using LiveSplit.Options;
using LiveSplit.UI.Components.GroupEnd;
using LiveSplit.UI.Components.GroupStart;
using LiveSplit.UI.Components.SplitAt;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace LiveSplit.UI.Components;

public class ComponentRenderer
{
    public static bool HasValidGroups(IEnumerable<IComponent> components)
    {
        int depth = 0;
        foreach (IComponent component in components)
        {
            if (component is GroupStartComponent)
            {
                depth++;
            }
            else if (component is GroupEndComponent && --depth < 0)
            {
                return false;
            }
        }

        return depth == 0;
    }

    public IEnumerable<IComponent> VisibleComponents { get; set; }
    public bool SplitAtEnabled { get; set; }
    internal int FirstLineWeight { get; set; } = 1000;
    internal int FirstLineSpacing { get; set; }
    internal float LineSpacingDivisor { get; set; } = 1000f;

    public float OverallSize = 10f;

    public float MinimumWidth
        => !VisibleComponents.Any() ? 0 : VisibleComponents.Max(x => x.MinimumWidth);

    public float MinimumHeight
        => !VisibleComponents.Any() ? 0 : VisibleComponents.Max(x => x.MinimumHeight);

    protected bool errorInComponent;

    private readonly Dictionary<IComponent, FontOverrides> _overrideLookup = [];

    private void DrawVerticalComponent(int index, Graphics g, LiveSplitState state, float width, float height, Region clipRegion)
    {
        IComponent component = VisibleComponents.ElementAt(index);
        float topPadding = Math.Min(GetPaddingAbove(index), component.PaddingTop) / 2f;
        float bottomPadding = Math.Min(GetPaddingBelow(index), component.PaddingBottom) / 2f;
        g.IntersectClip(new RectangleF(0, topPadding, width, component.VerticalHeight - topPadding - bottomPadding));

        using Matrix currentTransform = g.Transform;
        float[] transform = currentTransform.Elements;
        float scaleX = Math.Abs(transform[0]);
        float scaleY = Math.Abs(transform[3]);
        int separatorOffset = component.VerticalHeight * scaleY < 3 ? 1 : 0;

        if (clipRegion.IsVisible(new RectangleF(
            currentTransform.OffsetX,
            -separatorOffset + currentTransform.OffsetY - (topPadding * scaleY),
            width * scaleX,
            (separatorOffset * 2f) + (scaleY * (component.VerticalHeight + bottomPadding)))))
        {
            component.DrawVertical(g, state, width, clipRegion);
        }

        g.TranslateTransform(0.0f, component.VerticalHeight - (bottomPadding * 2f));
    }

    private void DrawHorizontalComponent(int index, Graphics g, LiveSplitState state, float width, float height, Region clipRegion)
    {
        IComponent component = VisibleComponents.ElementAt(index);
        float leftPadding = Math.Min(GetPaddingToLeft(index), component.PaddingLeft) / 2f;
        float rightPadding = Math.Min(GetPaddingToRight(index), component.PaddingRight) / 2f;
        g.IntersectClip(new RectangleF(leftPadding, 0, component.HorizontalWidth - leftPadding - rightPadding, height));

        using Matrix currentTransform = g.Transform;
        float[] transform = currentTransform.Elements;
        float scaleX = Math.Abs(transform[0]);
        float scaleY = Math.Abs(transform[3]);
        int separatorOffset = component.HorizontalWidth * scaleX < 3 ? 1 : 0;

        if (clipRegion.IsVisible(new RectangleF(
            -separatorOffset + currentTransform.OffsetX - (leftPadding * scaleX),
            currentTransform.OffsetY,
            (separatorOffset * 2f) + (scaleX * (component.HorizontalWidth + rightPadding)),
            height * scaleY)))
        {
            component.DrawHorizontal(g, state, height, clipRegion);
        }

        g.TranslateTransform(component.HorizontalWidth - (rightPadding * 2f), 0.0f);
    }

    private float GetPaddingAbove(int index)
    {
        while (index > 0)
        {
            index--;
            IComponent component = VisibleComponents.ElementAt(index);
            if (component is GroupRendering.Divider)
            {
                return 0f;
            }

            if (component.VerticalHeight != 0)
            {
                return component.PaddingBottom;
            }
        }

        return 0f;
    }

    private float GetPaddingBelow(int index)
    {
        while (index < VisibleComponents.Count() - 1)
        {
            index++;
            IComponent component = VisibleComponents.ElementAt(index);
            if (component is GroupRendering.Divider)
            {
                return 0f;
            }

            if (component.VerticalHeight != 0)
            {
                return component.PaddingTop;
            }
        }

        return 0f;
    }

    private float GetPaddingToLeft(int index)
    {
        while (index > 0)
        {
            index--;
            IComponent component = VisibleComponents.ElementAt(index);
            if (component is GroupRendering.Divider)
            {
                return 0f;
            }

            if (component.HorizontalWidth != 0)
            {
                return component.PaddingLeft;
            }
        }

        return 0f;
    }

    private float GetPaddingToRight(int index)
    {
        while (index < VisibleComponents.Count() - 1)
        {
            index++;
            IComponent component = VisibleComponents.ElementAt(index);
            if (component is GroupRendering.Divider)
            {
                return 0f;
            }

            if (component.HorizontalWidth != 0)
            {
                return component.PaddingRight;
            }
        }

        return 0f;
    }

    protected float GetHeightVertical(int index)
    {
        IComponent component = VisibleComponents.ElementAt(index);
        float bottomPadding = Math.Min(GetPaddingBelow(index), component.PaddingBottom) / 2f;
        return component.VerticalHeight - (bottomPadding * 2f);
    }

    protected float GetWidthHorizontal(int index)
    {
        IComponent component = VisibleComponents.ElementAt(index);
        float rightPadding = Math.Min(GetPaddingToRight(index), component.PaddingRight) / 2f;
        return component.HorizontalWidth - (rightPadding * 2f);
    }

    public void CalculateOverallSize(LayoutMode mode)
    {
        using GroupRendering.Session grouped = GroupRendering.CreateRenderer(VisibleComponents, SplitAtEnabled, mode);
        if (grouped != null)
        {
            grouped.Renderer.CalculateOverallSize(mode);
            OverallSize = grouped.Renderer.OverallSize;
            return;
        }

        float totalSize = 0f;
        float totalSize2 = 1f;
        int index = 0;
        foreach (IComponent component in VisibleComponents)
        {
            if (mode == LayoutMode.Vertical)
            {
                totalSize += GetHeightVertical(index);
            }
            else
            {
                totalSize += GetWidthHorizontal(index);
            }

            index++;

            if (ShouldSplitAt(component))
            {
                totalSize2 = Math.Max(totalSize2, totalSize);
                totalSize = 0;
            }
        }

        OverallSize = Math.Max(totalSize, totalSize2);
    }

    public void Render(Graphics g, LiveSplitState state, float width, float height, LayoutMode mode, Region clipRegion)
    {
        using GroupRendering.Session grouped = GroupRendering.CreateRenderer(VisibleComponents, SplitAtEnabled, mode);
        if (grouped != null)
        {
            var before = new HashSet<IComponent>(state.Layout.LayoutComponents.Select(x => x.Component));
            grouped.Renderer.Render(g, state, width, height, mode, clipRegion);
            before.ExceptWith(state.Layout.LayoutComponents.Select(x => x.Component));
            if (before.Count > 0)
            {
                VisibleComponents = VisibleComponents.Where(x => !before.Contains(x)).ToList();
            }

            return;
        }

        if (!errorInComponent)
        {
            try
            {
                using Region clip = g.Clip;
                using Matrix transform = g.Transform;
                if (FirstLineSpacing != 0)
                {
                    if (mode == LayoutMode.Vertical)
                    {
                        g.TranslateTransform(GetSpacing(width, FirstLineSpacing), 0);
                    }
                    else
                    {
                        g.TranslateTransform(0, GetSpacing(height, FirstLineSpacing));
                    }
                }

                using Matrix initialTransform = g.Transform;
                var orig = initialTransform.Elements;
                var crashedComponents = new List<IComponent>();
                Dictionary<IComponent, FontOverrides> overrideLookup = BuildOverrideLookup(state);
                int index = 0;

                float[] lineSizes;
                if (mode == LayoutMode.Vertical)
                {
                    lineSizes = GetLineSizes(width);
                }
                else
                {
                    lineSizes = GetLineSizes(height);
                }

                int lineIndex = 0;
                foreach (IComponent component in VisibleComponents)
                {
                    try
                    {
                        using Matrix currentTransform = g.Transform;
                        g.Transform = transform;
                        g.Clip = clip;
                        g.Transform = currentTransform;
                        ApplyFontOverrides(overrideLookup, component, state.LayoutSettings, out Font origTimer, out Font origTimes, out Font origText);
                        if (ShouldSplitAt(component))
                        {
                            lineIndex++;
                            g.Transform = ChangeTransformMove(g.Transform, orig, mode, lineSizes[lineIndex - 1], width, height, component);
                        }

                        try
                        {
                            if (mode == LayoutMode.Vertical)
                            {
                                DrawVerticalComponent(index, g, state, lineSizes[lineIndex], height, clipRegion);
                            }
                            else
                            {
                                DrawHorizontalComponent(index, g, state, width, lineSizes[lineIndex], clipRegion);
                            }
                        }
                        finally
                        {
                            FontOverrides.Restore(state.LayoutSettings, origTimer, origTimes, origText);
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Error(e);
                        crashedComponents.Add(component);
                        errorInComponent = true;
                    }

                    index++;
                }

                if (crashedComponents.Count > 0)
                {
                    var remainingComponents = VisibleComponents.ToList();
                    crashedComponents.ForEach(x =>
                    {
                        remainingComponents.Remove(x);
                        state.Layout.LayoutComponents = [.. state.Layout.LayoutComponents.Where(y => y.Component != x)];
                    });
                    VisibleComponents = remainingComponents;
                }

                g.Transform = transform;
                g.Clip = clip;
            }
            finally
            {
                errorInComponent = false;
            }
        }
    }

    protected void InvalidateVerticalComponent(int index, LiveSplitState state, IInvalidator invalidator, float width, float height, float scaleFactor)
    {
        IComponent component = VisibleComponents.ElementAt(index);
        float topPadding = Math.Min(GetPaddingAbove(index), component.PaddingTop) / 2f;
        float bottomPadding = Math.Min(GetPaddingBelow(index), component.PaddingBottom) / 2f;
        float totalHeight = scaleFactor * (component.VerticalHeight - topPadding - bottomPadding);
        float updateHeight = component is GroupRendering.Group ? scaleFactor * component.VerticalHeight : totalHeight;
        component.Update(invalidator, state, width, updateHeight, LayoutMode.Vertical);
        invalidator.Transform.Translate(0.0f, scaleFactor * (component.VerticalHeight - (bottomPadding * 2f)));
    }

    protected void InvalidateHorizontalComponent(int index, LiveSplitState state, IInvalidator invalidator, float width, float height, float scaleFactor)
    {
        IComponent component = VisibleComponents.ElementAt(index);
        float leftPadding = Math.Min(GetPaddingToLeft(index), component.PaddingLeft) / 2f;
        float rightPadding = Math.Min(GetPaddingToRight(index), component.PaddingRight) / 2f;
        float totalWidth = scaleFactor * (component.HorizontalWidth - leftPadding - rightPadding);
        float updateWidth = component is GroupRendering.Group ? scaleFactor * component.HorizontalWidth : totalWidth;
        component.Update(invalidator, state, updateWidth, height, LayoutMode.Horizontal);
        invalidator.Transform.Translate(scaleFactor * (component.HorizontalWidth - (rightPadding * 2f)), 0.0f);
    }

    public void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode)
    {
        using GroupRendering.Session grouped = GroupRendering.CreateRenderer(VisibleComponents, SplitAtEnabled, mode);
        if (grouped != null)
        {
            grouped.Renderer.OverallSize = OverallSize;
            grouped.Renderer.Update(invalidator, state, width, height, mode);
            return;
        }

        float[] lineSizes;
        if (mode == LayoutMode.Vertical)
        {
            lineSizes = GetLineSizes(width);
        }
        else
        {
            lineSizes = GetLineSizes(height);
        }

        System.Drawing.Drawing2D.Matrix oldTransform = invalidator.Transform.Clone();
        var oldTransformElements = oldTransform.Elements;
        if (FirstLineSpacing != 0)
        {
            if (mode == LayoutMode.Vertical)
            {
                invalidator.Transform.Translate(GetSpacing(width, FirstLineSpacing), 0);
            }
            else
            {
                invalidator.Transform.Translate(0, GetSpacing(height, FirstLineSpacing));
            }
        }

        float scaleFactor = mode == LayoutMode.Vertical
            ? height / OverallSize
            : width / OverallSize;
        Dictionary<IComponent, FontOverrides> overrideLookup = BuildOverrideLookup(state);

        int lineIndex = 0;
        for (int ind = 0; ind < VisibleComponents.Count(); ind++)
        {
            IComponent component = VisibleComponents.ElementAt(ind);
            ApplyFontOverrides(overrideLookup, component, state.LayoutSettings, out Font origTimer, out Font origTimes, out Font origText);
            if (ShouldSplitAt(component))
            {
                lineIndex++;
                invalidator.Transform = ChangeTransformMove(invalidator.Transform, oldTransformElements, mode, lineSizes[lineIndex - 1], width, height, component);
            }

            try
            {
                if (mode == LayoutMode.Vertical)
                {
                    InvalidateVerticalComponent(ind, state, invalidator, lineSizes[lineIndex], height, scaleFactor);
                }
                else
                {
                    InvalidateHorizontalComponent(ind, state, invalidator, width, lineSizes[lineIndex], scaleFactor);
                }
            }
            finally
            {
                FontOverrides.Restore(state.LayoutSettings, origTimer, origTimes, origText);
            }
        }

        invalidator.Transform = oldTransform;
    }

    private Dictionary<IComponent, FontOverrides> BuildOverrideLookup(LiveSplitState state)
    {
        _overrideLookup.Clear();
        foreach (ILayoutComponent layoutComponent in state.Layout.LayoutComponents)
        {
            if (layoutComponent is LayoutComponent componentWithOverrides
                && componentWithOverrides.FontOverrides.HasOverrides)
            {
                _overrideLookup[componentWithOverrides.Component] = componentWithOverrides.FontOverrides;
            }
        }

        return _overrideLookup;
    }

    private static void ApplyFontOverrides(Dictionary<IComponent, FontOverrides> lookup, IComponent component, LayoutSettings settings, out Font origTimer, out Font origTimes, out Font origText)
    {
        if (lookup.TryGetValue(component, out FontOverrides overrides))
        {
            overrides.ApplyTo(settings, out origTimer, out origTimes, out origText);
        }
        else
        {
            origTimer = settings.TimerFont;
            origTimes = settings.TimesFont;
            origText = settings.TextFont;
        }
    }

    private bool ShouldSplitAt(IComponent comp)
    {
        return comp is GroupRendering.Divider || (SplitAtEnabled && comp is SplitAtComponent);
    }

    private static int SplitWeight(IComponent component)
    {
        return component is GroupRendering.Divider divider
            ? divider.Weight
            : ((SplitAtComponent)component).Settings.Weight;
    }

    private static int SplitSpacing(IComponent component)
    {
        return component is GroupRendering.Divider divider
            ? divider.Spacing
            : ((SplitAtComponent)component).Settings.Spacing;
    }

    private float[] GetLineSizes(float size)
    {
        int lines = 1;
        float spacing = GetSpacing(size, FirstLineSpacing);
        int totalWeight = FirstLineWeight;
        foreach (IComponent comp in VisibleComponents)
        {
            if (ShouldSplitAt(comp))
            {
                lines++;
                spacing += GetSpacing(size, SplitSpacing(comp));
                totalWeight += SplitWeight(comp);
            }
        }

        if (lines == 1)
        {
            return new float[] { size };
        }
        else
        {
            float normalizedSize = totalWeight > 0 ? Math.Max(0, size - spacing) / totalWeight : 0;
            float[] result = new float[lines];
            result[0] = normalizedSize * FirstLineWeight;
            int index = 1;
            foreach (IComponent comp in VisibleComponents)
            {
                if (ShouldSplitAt(comp))
                {
                    result[index] = normalizedSize * SplitWeight(comp);
                    index++;
                }
            }

            return result;
        }
    }

    private float GetSpacing(float size, int spacing)
    {
        return spacing / LineSpacingDivisor * size;
    }

    private Matrix ChangeTransformMove(Matrix transform, float[] orig, LayoutMode mode, float move, float width, float height, IComponent comp)
    {
        float[] curr = transform.Elements;

        if (mode == LayoutMode.Vertical)
        {
            transform = new Matrix(curr[0], curr[1], curr[2], curr[3], curr[4], orig[5]);
            transform.Translate(move + GetSpacing(width, SplitSpacing(comp)), 0);
        }
        else
        {
            transform = new Matrix(curr[0], curr[1], curr[2], curr[3], orig[4], curr[5]);
            transform.Translate(0, move + GetSpacing(height, SplitSpacing(comp)));
        }

        return transform;
    }
}
