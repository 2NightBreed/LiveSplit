using System;
using System.Windows.Forms;
using System.Xml;

namespace LiveSplit.UI.Components.GroupEnd;

public partial class GroupEndSettings : UserControl
{
    public GroupEndSettings()
    {
        InitializeComponent();
    }

    public XmlNode GetSettings(XmlDocument document)
    {
        var parent = document.CreateElement("Settings");
        CreateSettingsNode(document, parent);
        return parent;
    }

    public int GetSettingsHashCode()
    {
        return CreateSettingsNode(null, null);
    }

    public void SetSettings(XmlNode node) => throw new NotImplementedException();

    private int CreateSettingsNode(XmlDocument document, XmlElement parent)
    {
        return SettingsHelper.CreateSetting(document, parent, "Version", "1.0") ^
        SettingsHelper.CreateSetting(document, parent, "Type", "GroupEnd");
    }
}
