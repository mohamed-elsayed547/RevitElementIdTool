using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Autodesk.Navisworks.Api.Plugins;

namespace RevitElementIdTool
{
    [Plugin(
        name: "RevitElementIdDockPane",
        developer: "ADSK",
        DisplayName = "Revit Element ID",
        ToolTip = "Extract, copy, and zoom to Revit Element IDs")]
    [DockPanePlugin(
        width: 320,
        height: 440,
        FixedSize = false,
        AutoScroll = true)]
    public class RevitElementIdDockPanePlugin : DockPanePlugin
    {
        public override Control CreateControlPane()
        {
            var wpfView = new RevitElementIdPaneView();

            var host = new ElementHost
            {
                Dock = DockStyle.Fill,
                Child = wpfView
            };

            return host;
        }

        public override void DestroyControlPane(Control pane)
        {
            if (pane is ElementHost host)
            {
                host.Child = null;
                host.Dispose();
            }
            else
            {
                pane?.Dispose();
            }
        }
    }
}
