using LiveSplit.Options;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using static System.Windows.Forms.TextRenderer;

namespace LiveSplit.UI;

public class SimpleLabel
{
    public sealed class TextSegment
    {
        public string Text { get; }
        public Color Color { get; }

        public TextSegment(string text, Color color)
        {
            Text = text ?? "";
            Color = color;
        }
    }

    public string Text { get; set; }
    public ICollection<TextSegment> TextSegments { get; set; }
    public ICollection<string> AlternateText { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public Font Font { get; set; }
    public Brush Brush { get; set; }
    public StringAlignment HorizontalAlignment { get; set; }
    public StringAlignment VerticalAlignment { get; set; }
    public Color ShadowColor { get; set; }
    public Color OutlineColor { get; set; }

    public bool HasShadow { get; set; }
    public bool IsMonospaced { get; set; }

    private StringFormat Format { get; set; }
    private readonly Dictionary<Color, SolidBrush> SegmentBrushes = new();

    public float ActualWidth { get; set; }

    public Color ForeColor
    {
        get => ((SolidBrush)Brush).Color;
        set
        {
            try
            {
                if (Brush is SolidBrush brush)
                {
                    brush.Color = value;
                }
                else
                {
                    Brush = new SolidBrush(value);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }

    public SimpleLabel(
        string text = "",
        float x = 0.0f, float y = 0.0f,
        Font font = null, Brush brush = null,
        float width = float.MaxValue, float height = float.MaxValue,
        StringAlignment horizontalAlignment = StringAlignment.Near,
        StringAlignment verticalAlignment = StringAlignment.Near,
        IEnumerable<string> alternateText = null)
    {
        Text = text;
        X = x;
        Y = y;
        Font = font ?? new Font("Arial", 1.0f);
        Brush = brush ?? new SolidBrush(Color.Black);
        Width = width;
        Height = height;
        HorizontalAlignment = horizontalAlignment;
        VerticalAlignment = verticalAlignment;
        IsMonospaced = false;
        HasShadow = true;
        ShadowColor = Color.FromArgb(128, 0, 0, 0);
        OutlineColor = Color.FromArgb(0, 0, 0, 0);
        ((List<string>)(AlternateText = [])).AddRange(alternateText ?? new string[0]);
        Format = new StringFormat
        {
            Alignment = HorizontalAlignment,
            LineAlignment = VerticalAlignment,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
            Trimming = StringTrimming.EllipsisCharacter
        };
    }

    public void Draw(Graphics g)
    {
        Format.Alignment = HorizontalAlignment;
        Format.LineAlignment = VerticalAlignment;

        if (!IsMonospaced)
        {
            string actualText = CalculateAlternateText(g, Width);
            if (TextSegments == null)
            {
                DrawText(actualText, g, X, Y, Width, Height, Format);
            }
            else
            {
                DrawTextSegments(actualText, g);
            }
        }
        else
        {
            var monoFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = VerticalAlignment
            };

            int measurement = MeasureCharacterActualWidth("0", g);
            float offset = Width;
            int charIndex = 0;
            SetActualWidth(g);
            string cutOffText = CutOff(g);

            offset = Width - MeasureActualWidth(cutOffText, g);
            if (HorizontalAlignment != StringAlignment.Far)
            {
                offset = 0f;
            }

            while (charIndex < cutOffText.Length)
            {
                float curOffset = 0f;
                char curChar = cutOffText[charIndex];

                curOffset = char.IsDigit(curChar)
                    ? measurement
                    : MeasureCharacterActualWidth(curChar.ToString(), g);

                DrawText(curChar.ToString(), g, X + offset - (curOffset / 2f), Y, curOffset * 2f, Height, monoFormat,
                    GetSegmentBrush(charIndex));

                charIndex++;
                offset += curOffset;
            }
        }
    }

    private void DrawTextSegments(string text, Graphics g)
    {
        var matches = new List<(int Index, int Length, Brush Brush)>();
        foreach (TextSegment segment in TextSegments)
        {
            if (segment.Text.Length == 0)
            {
                continue;
            }

            int searchStart = 0;
            while (searchStart < text.Length)
            {
                int index = text.IndexOf(segment.Text, searchStart, StringComparison.Ordinal);
                if (index < 0)
                {
                    break;
                }

                matches.Add((index, segment.Text.Length, GetSegmentBrush(segment.Color)));
                searchStart = index + segment.Text.Length;
            }
        }

        var selectedMatches = matches
            .OrderBy(match => match.Index)
            .ThenByDescending(match => match.Length)
            .Aggregate(
                new List<(int Index, int Length, Brush Brush)>(),
                (selected, match) =>
                {
                    if (selected.Count == 0 || match.Index >= selected[^1].Index + selected[^1].Length)
                    {
                        selected.Add(match);
                    }

                    return selected;
                });

        float textStart = HorizontalAlignment switch
        {
            StringAlignment.Center => X + (Width - ActualWidth) / 2f,
            StringAlignment.Far => X + Width - ActualWidth,
            _ => X
        };
        using var segmentFormat = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = VerticalAlignment,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
            Trimming = StringTrimming.EllipsisCharacter
        };

        int textIndex = 0;
        foreach ((int index, int length, Brush brush) in selectedMatches)
        {
            if (index > textIndex)
            {
                string unmatchedText = text[textIndex..index];
                float unmatchedOffset = g.MeasureString(text[..textIndex], Font, 9999, segmentFormat).Width;
                DrawText(unmatchedText, g, textStart + unmatchedOffset, Y, Width, Height, segmentFormat);
            }

            string matchedText = text[index..(index + length)];
            float matchedOffset = g.MeasureString(text[..index], Font, 9999, segmentFormat).Width;
            DrawText(matchedText, g, textStart + matchedOffset, Y, Width, Height, segmentFormat, brush);
            textIndex = index + length;
        }

        if (textIndex < text.Length)
        {
            string unmatchedText = text[textIndex..];
            float unmatchedOffset = g.MeasureString(text[..textIndex], Font, 9999, segmentFormat).Width;
            DrawText(unmatchedText, g, textStart + unmatchedOffset, Y, Width, Height, segmentFormat);
        }
    }

    private Brush GetSegmentBrush(int characterIndex)
    {
        if (TextSegments == null)
        {
            return Brush;
        }

        int segmentStart = 0;
        foreach (TextSegment segment in TextSegments)
        {
            int segmentEnd = segmentStart + segment.Text.Length;
            if (characterIndex >= segmentStart && characterIndex < segmentEnd)
            {
                return GetSegmentBrush(segment.Color);
            }

            segmentStart = segmentEnd;
        }

        return Brush;
    }

    private Brush GetSegmentBrush(Color color)
    {
        if (!SegmentBrushes.TryGetValue(color, out SolidBrush segmentBrush))
        {
            segmentBrush = new SolidBrush(color);
            SegmentBrushes.Add(color, segmentBrush);
        }

        return segmentBrush;
    }

    private void DrawText(string text, Graphics g, float x, float y, float width, float height, StringFormat format)
    {
        DrawText(text, g, x, y, width, height, format, Brush);
    }

    private void DrawText(string text, Graphics g, float x, float y, float width, float height, StringFormat format, Brush brush)
    {
        if (text != null)
        {
            if (g.TextRenderingHint == TextRenderingHint.AntiAlias && OutlineColor.A > 0)
            {
                float fontSize = GetFontSize(g);
                using var shadowBrush = new SolidBrush(ShadowColor);
                using var gp = new GraphicsPath();
                using var outline = new Pen(OutlineColor, GetOutlineSize(fontSize)) { LineJoin = LineJoin.Round };
                if (HasShadow)
                {
                    gp.AddString(text, Font.FontFamily, (int)Font.Style, fontSize, new RectangleF(x + 1f, y + 1f, width, height), format);
                    g.FillPath(shadowBrush, gp);
                    gp.Reset();
                    gp.AddString(text, Font.FontFamily, (int)Font.Style, fontSize, new RectangleF(x + 2f, y + 2f, width, height), format);
                    g.FillPath(shadowBrush, gp);
                    gp.Reset();
                }

                gp.AddString(text, Font.FontFamily, (int)Font.Style, fontSize, new RectangleF(x, y, width, height), format);
                g.DrawPath(outline, gp);
                g.FillPath(brush, gp);
            }
            else
            {
                if (HasShadow)
                {
                    using var shadowBrush = new SolidBrush(ShadowColor);
                    g.DrawString(text, Font, shadowBrush, new RectangleF(x + 1f, y + 1f, width, height), format);
                    g.DrawString(text, Font, shadowBrush, new RectangleF(x + 2f, y + 2f, width, height), format);
                }

                g.DrawString(text, Font, brush, new RectangleF(x, y, width, height), format);
            }
        }
    }

    private float GetOutlineSize(float fontSize)
    {
        return 2.1f + (fontSize * 0.055f);
    }

    private float GetFontSize(Graphics g)
    {
        if (Font.Unit == GraphicsUnit.Point)
        {
            return Font.Size * g.DpiY / 72;
        }

        return Font.Size;
    }

    public void SetActualWidth(Graphics g)
    {
        Format.Alignment = HorizontalAlignment;
        Format.LineAlignment = VerticalAlignment;

        ActualWidth = !IsMonospaced ? g.MeasureString(Text, Font, 9999, Format).Width : MeasureActualWidth(Text, g);
    }

    public string CalculateAlternateText(Graphics g, float width)
    {
        string actualText = Text;
        ActualWidth = g.MeasureString(Text, Font, 9999, Format).Width;
        foreach (string curText in AlternateText.OrderByDescending(x => x.Length))
        {
            if (width < ActualWidth)
            {
                actualText = curText;
                ActualWidth = g.MeasureString(actualText, Font, 9999, Format).Width;
            }
            else
            {
                break;
            }
        }

        return actualText;
    }

    private float MeasureActualWidth(string text, Graphics g)
    {
        int charIndex = 0;
        int measurement = MeasureCharacterActualWidth("0", g);
        int offset = 0;

        while (charIndex < text.Length)
        {
            char curChar = text[charIndex];

            if (char.IsDigit(curChar))
            {
                offset += measurement;
            }
            else
            {
                offset += MeasureCharacterActualWidth(curChar.ToString(), g);
            }

            charIndex++;
        }

        return offset;
    }
    
    // Intended to measure the width of a single character, taking into account DPI scaling
    // For longer strings, MeasureActualWidth should be used instead to keep digit spacing consistent
    private int MeasureCharacterActualWidth(string text, Graphics g)
    {
        int width = MeasureText(g, text, Font, new Size((int)(Width + 0.5f), (int)(Height + 0.5f)), TextFormatFlags.NoPadding).Width;
        
		if (Font.Unit != GraphicsUnit.Point)
        {
            width = (int)((width * 96f / g.DpiY) + 0.5f);
        }

        return width;
    }

    private string CutOff(Graphics g)
    {
        if (ActualWidth < Width)
        {
            return Text;
        }

        string cutOffText = Text;
        while (ActualWidth >= Width && !string.IsNullOrEmpty(cutOffText))
        {
            cutOffText = cutOffText[..^1];
            ActualWidth = MeasureActualWidth(cutOffText + "...", g);
        }

        if (ActualWidth >= Width)
        {
            return "";
        }

        return cutOffText + "...";
    }
}
