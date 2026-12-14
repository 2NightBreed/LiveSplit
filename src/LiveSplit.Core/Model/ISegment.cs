using LiveSplit.Model.Comparisons;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace LiveSplit.Model;

public interface ISegment : ICloneable
{
    Image Icon { get; set; }
    Image OriginalIcon { get; set; }
    string OriginalIconPath { get; set; }
    Image LastSubsplitIcon { get; set; }
    Image OriginalLastSubsplitIcon { get; set; }
    string OriginalLastSubsplitIconPath { get; set; }
    string Name { get; set; }
    bool IsLastSubSplit { get; }
    Time PersonalBestSplitTime { get; set; }
    IComparisons Comparisons { get; set; }
    Time BestSegmentTime { get; set; }
    Time SplitTime { get; set; }
    SegmentHistory SegmentHistory { get; set; }
    /// <summary>
    ///     A dictionary mapping custom variable names to values.
    /// </summary>
    Dictionary<string, string> CustomVariableValues { get; }
}
