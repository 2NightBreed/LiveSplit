using LiveSplit.Model;
using System.Windows.Forms;
using System.Xml;

namespace LiveSplit.UI.Components.GroupStart;

public class GroupStartComponent : LogicComponent
{
    public override string ComponentName => "-- Group Start --";

    public GroupStartSettings Settings { get; set; }

    public GroupStartComponent()
    {
        Settings = new GroupStartSettings();
    }

    public override void Dispose()
    {

    }

    public override XmlNode GetSettings(XmlDocument document)
    {
        return Settings.GetSettings(document);
    }

    public override Control GetSettingsControl(LayoutMode mode)
    {
        return Settings;
    }

    public override void SetSettings(XmlNode settings)
    {
        Settings.SetSettings(settings);
    }

    public override void Update(IInvalidator invalidator, LiveSplitState state, float width, float height, LayoutMode mode)
    {

    }
}
