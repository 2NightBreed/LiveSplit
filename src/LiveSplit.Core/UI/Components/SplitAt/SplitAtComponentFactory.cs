using LiveSplit.Model;
using System;

namespace LiveSplit.UI.Components.SplitAt;

public class SplitAtComponentFactory : IComponentFactory
{
    public string ComponentName => "New Row / Column";

    public string Description => "Places components following this component into a new row or column (depending on horizontal or vertical layout)";

    public ComponentCategory Category => ComponentCategory.Other;

    public IComponent Create(LiveSplitState state) => new SplitAtComponent();

    public string UpdateName => throw new NotSupportedException();

    public string XMLURL => throw new NotSupportedException();

    public string UpdateURL => throw new NotSupportedException();

    public Version Version => throw new NotSupportedException();
}
