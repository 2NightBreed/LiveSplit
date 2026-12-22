using LiveSplit.Model;
using LiveSplit.UI.Components.GroupEnd;
using LiveSplit.UI.Components.GroupStart;
using LiveSplit.UI.Components.SplitAt;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;

namespace LiveSplit.UI.Components;

internal static class GroupRendering
{
    private sealed class Frame
    {
        public GroupStartComponent Start { get; set; }
        public IComponent Component { get; set; }
        public List<Frame> Children { get; } = [];
    }

    public static Session CreateRenderer(IEnumerable<IComponent> components, bool splitAtEnabled, LayoutMode mode)
    {
        if (!components.Any(x => x is GroupStartComponent))
        {
            return null;
        }

        var source = components.ToList();
        if (!ComponentRenderer.HasValidGroups(source))
        {
            return null;
        }

        var frames = new Stack<Frame>();
        frames.Push(new Frame());
        foreach (IComponent component in source)
        {
            if (component is GroupStartComponent start)
            {
                frames.Push(new Frame { Start = start });
            }
            else if (component is GroupEndComponent)
            {
                Frame frame = frames.Pop();
                if (frame.Children.Count < 2)
                {
                    frames.Peek().Children.AddRange(frame.Children);
                    continue;
                }

                frames.Peek().Children.Add(frame);
            }
            else
            {
                frames.Peek().Children.Add(new Frame { Component = component });
            }
        }

        Frame root = frames.Pop();
        if (!root.Children.Any(x => x.Start != null))
        {
            return null;
        }

        var session = new Session();
        bool completed = false;
        try
        {
            EnableTwoRows(root.Children, false, session);
            List<IComponent> rendered = BuildComponents(root.Children, 0, mode, splitAtEnabled);
            SetStackSpacing(rendered, mode, splitAtEnabled);
            session.Renderer = new ComponentRenderer { VisibleComponents = rendered, SplitAtEnabled = splitAtEnabled };
            completed = true;
            return session;
        }
        finally
        {
            if (!completed)
            {
                session.Dispose();
            }
        }
    }

    private static void EnableTwoRows(IEnumerable<Frame> children, bool grouped, Session session)
    {
        foreach (Frame child in children)
        {
            if (child.Start != null)
            {
                EnableTwoRows(child.Children, true, session);
            }
            else if (grouped)
            {
                session.EnableTwoRows(child.Component);
            }
        }
    }

    internal sealed class Session : IDisposable
    {
        private readonly List<(object Settings, PropertyInfo Property, bool Original)> _overrides = [];

        public ComponentRenderer Renderer { get; set; }

        public void EnableTwoRows(IComponent component)
        {
            // Existing component plugins expose this setting without a shared interface.
            PropertyInfo settingsProperty = component.GetType().GetProperty("Settings",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (settingsProperty == null || !settingsProperty.CanRead || settingsProperty.GetIndexParameters().Length != 0)
            {
                return;
            }

            PropertyInfo rowsProperty = settingsProperty.PropertyType.GetProperty("Display2Rows", BindingFlags.Instance | BindingFlags.Public);
            if (rowsProperty == null || rowsProperty.PropertyType != typeof(bool)
                || rowsProperty.GetGetMethod() == null || rowsProperty.GetSetMethod() == null
                || rowsProperty.GetIndexParameters().Length != 0)
            {
                return;
            }

            object settings = settingsProperty.GetValue(component);
            if (settings == null)
            {
                throw new InvalidOperationException($"The settings for {component.GetType().FullName} are null.");
            }

            bool original = (bool)rowsProperty.GetValue(settings);
            if (!original)
            {
                _overrides.Add((settings, rowsProperty, original));
                rowsProperty.SetValue(settings, true);
            }
        }

        public void Dispose()
        {
            var failures = new List<Exception>();
            for (int i = _overrides.Count - 1; i >= 0; i--)
            {
                var (settings, property, original) = _overrides[i];
                try
                {
                    property.SetValue(settings, original);
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }
            }

            _overrides.Clear();
            if (failures.Count > 0)
            {
                throw new AggregateException("Could not restore grouped component settings.", failures);
            }
        }
    }

    private static List<IComponent> BuildComponents(List<Frame> children, int depth, LayoutMode mode, bool splitAtEnabled)
    {
        var result = new List<IComponent>();
        foreach (Frame child in children)
        {
            if (child.Start == null)
            {
                result.Add(child.Component);
                continue;
            }

            int groupDepth = depth + 1;
            bool splitChildren = groupDepth % 2 == 1;
            List<IComponent> grouped = BuildComponents(child.Children, groupDepth, mode, splitAtEnabled);
            if (!splitChildren)
            {
                SetStackSpacing(grouped, mode, splitAtEnabled);
            }

            result.Add(new Group(grouped, child.Start, splitChildren, splitAtEnabled, mode));
        }

        return result;
    }

    private static void SetStackSpacing(List<IComponent> components, LayoutMode mode, bool splitAtEnabled)
    {
        float lineSize = 0;
        float parentSize = 0;
        foreach (IComponent component in components)
        {
            if (splitAtEnabled && component is SplitAtComponent)
            {
                parentSize = Math.Max(parentSize, lineSize);
                lineSize = 0;
            }
            else
            {
                lineSize += mode == LayoutMode.Vertical ? component.VerticalHeight : component.HorizontalWidth;
            }
        }

        parentSize = Math.Max(parentSize, lineSize);
        foreach (Group group in components.OfType<Group>())
        {
            group.LeadingSpacing = parentSize * Math.Max(0, group.Spacing) / 1000f;
        }
    }

    internal sealed class Divider(int weight, int spacing) : LogicComponent
    {
        public int Weight { get; } = Math.Max(0, weight);
        public int Spacing { get; } = Math.Max(0, spacing);
        public override string ComponentName => "Group divider";
        public override Control GetSettingsControl(LayoutMode mode) => null;
        public override XmlNode GetSettings(XmlDocument document) => null;
        public override void SetSettings(XmlNode settings) { }
        public override void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode) { }
        public override void Dispose() { }
    }

    internal sealed class Group : IComponent
    {
        private readonly ComponentRenderer _renderer;
        private readonly List<IComponent> _children;
        private readonly float _scale;
        private readonly bool _splitChildren;
        private readonly LayoutMode _mode;

        public Group(List<IComponent> children, GroupStartComponent start, bool splitChildren, bool splitAtEnabled, LayoutMode mode)
        {
            _children = children;
            _splitChildren = splitChildren;
            _mode = mode;
            Weight = Math.Max(0, start.Settings.Weight);
            Spacing = Math.Max(0, start.Settings.Spacing);
            _scale = splitChildren ? Weight / 1000f : 1f;

            var rendered = new List<IComponent>();
            bool hasChild = false;
            bool explicitSplit = false;
            int firstWeight = 1000;
            int firstSpacing = 0;
            foreach (IComponent child in children)
            {
                if (splitChildren && splitAtEnabled && child is SplitAtComponent)
                {
                    rendered.Add(child);
                    explicitSplit = true;
                    continue;
                }

                int weight = child is Group group ? group.Weight : 1000;
                int spacing = child is Group spacedGroup ? spacedGroup.Spacing : 0;
                if (splitChildren && !hasChild)
                {
                    firstWeight = weight;
                    firstSpacing = spacing;
                }
                else if (splitChildren && !explicitSplit)
                {
                    rendered.Add(new Divider(weight, spacing));
                }

                rendered.Add(child);
                hasChild = true;
                explicitSplit = false;
            }

            float totalSpacing = firstSpacing;
            if (splitChildren)
            {
                foreach (IComponent component in rendered)
                {
                    if (component is Divider divider)
                    {
                        totalSpacing += divider.Spacing;
                    }
                    else if (splitAtEnabled && component is SplitAtComponent split)
                    {
                        totalSpacing += split.Settings.Spacing;
                    }
                }
            }

            _renderer = new ComponentRenderer
            {
                VisibleComponents = rendered,
                SplitAtEnabled = splitAtEnabled,
                FirstLineWeight = firstWeight,
                FirstLineSpacing = firstSpacing,
                LineSpacingDivisor = Math.Max(1000f, totalSpacing)
            };
        }

        public int Weight { get; }
        public int Spacing { get; }
        public float LeadingSpacing { get; set; }

        private float Size(LayoutMode mode)
        {
            if (Weight == 0)
            {
                return LeadingSpacing;
            }

            _renderer.CalculateOverallSize(mode);
            return (_renderer.OverallSize * _scale) + LeadingSpacing;
        }

        public float VerticalHeight => Size(LayoutMode.Vertical);
        public float HorizontalWidth => Size(LayoutMode.Horizontal);
        public float MinimumWidth => _children.Max(x => x.MinimumWidth);
        public float MinimumHeight => _children.Max(x => x.MinimumHeight);
        public float PaddingTop => LeadingSpacing > 0 && _mode == LayoutMode.Vertical ? 0 : Padding(true, true);
        public float PaddingBottom => Padding(false, true);
        public float PaddingLeft => LeadingSpacing > 0 && _mode == LayoutMode.Horizontal ? 0 : Padding(true, false);
        public float PaddingRight => Padding(false, false);
        public string ComponentName => "Group";
        public IDictionary<string, Action> ContextMenuControls => null;
        public Control GetSettingsControl(LayoutMode mode) => null;
        public XmlNode GetSettings(XmlDocument document) => null;
        public void SetSettings(XmlNode settings) { }
        public void Dispose() { }

        private float Padding(bool leading, bool vertical)
        {
            if (Weight == 0)
            {
                return 0;
            }

            Func<IComponent, float> value = vertical
                ? (leading ? x => x.PaddingTop : x => x.PaddingBottom)
                : (leading ? x => x.PaddingLeft : x => x.PaddingRight);
            bool primary = vertical == (_mode == LayoutMode.Vertical);
            if (!primary || _splitChildren)
            {
                return _children.Max(value);
            }

            IEnumerable<IComponent> nonempty = _children.Where(x => vertical ? x.VerticalHeight > 0 : x.HorizontalWidth > 0);
            IComponent edge = leading ? nonempty.FirstOrDefault() : nonempty.LastOrDefault();
            return edge == null ? 0 : value(edge);
        }

        public void DrawVertical(Graphics g, LiveSplitState state, float width, Region clipRegion)
        {
            Draw(g, state, width, 0, LayoutMode.Vertical, clipRegion);
        }

        public void DrawHorizontal(Graphics g, LiveSplitState state, float height, Region clipRegion)
        {
            Draw(g, state, 0, height, LayoutMode.Horizontal, clipRegion);
        }

        private void Draw(Graphics g, LiveSplitState state, float width, float height, LayoutMode mode, Region clipRegion)
        {
            if (_scale <= 0)
            {
                return;
            }

            GraphicsState saved = g.Save();
            try
            {
                if (mode == LayoutMode.Vertical)
                {
                    g.TranslateTransform(0, LeadingSpacing);
                    g.ScaleTransform(1, _scale);
                }
                else
                {
                    g.TranslateTransform(LeadingSpacing, 0);
                    g.ScaleTransform(_scale, 1);
                }

                _renderer.Render(g, state, width, height, mode, clipRegion);
            }
            finally
            {
                g.Restore(saved);
            }
        }

        public void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode)
        {
            if (_scale <= 0 || invalidator == null || width <= 0 || height <= 0)
            {
                return;
            }

            float size = Size(mode);
            float allocatedSize = mode == LayoutMode.Vertical ? height : width;
            float spacing = size > 0 ? allocatedSize * LeadingSpacing / size : 0;
            Matrix saved = invalidator.Transform;
            Matrix working = saved.Clone();
            invalidator.Transform = working;
            try
            {
                if (mode == LayoutMode.Vertical)
                {
                    invalidator.Transform.Translate(0, spacing);
                    invalidator.Transform.Scale(1, _scale);
                    height = (height - spacing) / _scale;
                }
                else
                {
                    invalidator.Transform.Translate(spacing, 0);
                    invalidator.Transform.Scale(_scale, 1);
                    width = (width - spacing) / _scale;
                }

                _renderer.Update(invalidator, state, width, height, mode);
            }
            finally
            {
                if (invalidator.Transform != working)
                {
                    invalidator.Transform.Dispose();
                }

                working.Dispose();
                invalidator.Transform = saved;
            }
        }
    }
}
