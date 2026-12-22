using LiveSplit.Model;
using System;

namespace LiveSplit.UI.Components.GroupEnd;

public class GroupEndComponentFactory : IComponentFactory
{
    public string ComponentName => "New Group End";

    public string Description => "Places components following this component but before a Group Start component into a new row or column (depending on horizontal or vertical layout) of the split layout";

    public ComponentCategory Category => ComponentCategory.Other;

    public IComponent Create(LiveSplitState state) => new GroupEndComponent();

    public string UpdateName => throw new NotSupportedException();

    public string XMLURL => throw new NotSupportedException();

    public string UpdateURL => throw new NotSupportedException();

    public Version Version => throw new NotSupportedException();
}
