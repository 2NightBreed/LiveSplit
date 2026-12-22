using LiveSplit.Model;
using System.Windows.Forms;
using System.Xml;

namespace LiveSplit.UI.Components.GroupEnd;

public class GroupEndComponent : LogicComponent
{
    public override string ComponentName => "-- Group End --";

    public GroupEndSettings Settings { get; set; }

    public GroupEndComponent()
    {
        Settings = new GroupEndSettings();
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
