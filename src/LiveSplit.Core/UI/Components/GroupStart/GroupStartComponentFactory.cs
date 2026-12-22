using LiveSplit.Model;
using System;

namespace LiveSplit.UI.Components.GroupStart;

public class GroupStartComponentFactory : IComponentFactory
{
    public string ComponentName => "New Group Start";

    public string Description => "Places components following this component and before a Group End component into a new row or column (depending on horizontal or vertical layout) of the split layout ";

    public ComponentCategory Category => ComponentCategory.Other;

    public IComponent Create(LiveSplitState state) => new GroupStartComponent();

    public string UpdateName => throw new NotSupportedException();

    public string XMLURL => throw new NotSupportedException();

    public string UpdateURL => throw new NotSupportedException();

    public Version Version => throw new NotSupportedException();
}
