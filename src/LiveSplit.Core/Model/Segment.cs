using LiveSplit.Model.Comparisons;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace LiveSplit.Model;

[Serializable]
public class Segment : ISegment
{
    public Image Icon { get; set; }
    public Image OriginalIcon { get; set; }
    public string OriginalIconPath { get; set; }
    public Image LastSubsplitIcon { get; set; }
    public Image OriginalLastSubsplitIcon { get; set; }
    public string OriginalLastSubsplitIconPath { get; set; }
    public string Name { get; set; }
    public bool IsLastSubSplit => Name.StartsWith("{");
    public Time PersonalBestSplitTime
    {
        get => Comparisons[Run.PersonalBestComparisonName];
        set => Comparisons[Run.PersonalBestComparisonName] = value;
    }
    public IComparisons Comparisons { get; set; }
    public Time BestSegmentTime { get; set; }
    public Time SplitTime { get; set; }
    public SegmentHistory SegmentHistory { get; set; }
    public Dictionary<string, string> CustomVariableValues { get; private set; }

    public Segment(
        string name, Time pbSplitTime = default,
        Time bestSegmentTime = default, Image icon = null,
        Image lastSubsplitIcon = null, Time splitTime = default)
    {
        Comparisons = new CompositeComparisons();
        Name = name;
        PersonalBestSplitTime = pbSplitTime;
        BestSegmentTime = bestSegmentTime;
        SplitTime = splitTime;
        Icon = icon;
        LastSubsplitIcon = lastSubsplitIcon;
        SegmentHistory = [];
        CustomVariableValues = [];
    }

    public Segment Clone()
    {
        SegmentHistory newSegmentHistory = SegmentHistory.Clone();

        return new Segment(Name)
        {
            BestSegmentTime = BestSegmentTime,
            SplitTime = SplitTime,
            Icon = Icon,
            OriginalIcon = OriginalIcon,
            OriginalIconPath = OriginalIconPath,
            LastSubsplitIcon = LastSubsplitIcon,
            OriginalLastSubsplitIcon = OriginalLastSubsplitIcon,
            OriginalLastSubsplitIconPath = OriginalLastSubsplitIconPath,
            SegmentHistory = newSegmentHistory,
            CustomVariableValues = CustomVariableValues.ToDictionary(x => x.Key, x => x.Value),
            Comparisons = (IComparisons)Comparisons.Clone()
        };
    }

    object ICloneable.Clone()
    {
        return Clone();
    }
}
