using System;
using System.Drawing;
using System.Windows.Forms.Integration;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Windows;

[assembly: ExtensionApplication(typeof(CadAiAssistant.PluginApp))]
[assembly: CommandClass(typeof(CadAiAssistant.PluginCommands))]

namespace CadAiAssistant
{
    public class PluginApp : IExtensionApplication
    {
        public static PaletteSet MainPaletteSet { get; private set; }
        public static AiPaletteControl PaletteContent { get; private set; }

        public void Initialize()
        {
            try
            {
                var doc = Application.DocumentManager.MdiActiveDocument;
                doc?.Editor?.WriteMessage("\n==============================================");
                doc?.Editor?.WriteMessage("\n🚀 CAD AI Assistant loaded successfully!");
                doc?.Editor?.WriteMessage("\nOpening AI Panel on the left...");
                doc?.Editor?.WriteMessage("\n==============================================\n");

                // Auto-open docked on the LEFT when AutoCAD starts
                Application.Idle += OnApplicationIdle;
            }
            catch { }
        }

        private void OnApplicationIdle(object sender, EventArgs e)
        {
            Application.Idle -= OnApplicationIdle;
            try
            {
                EnsurePaletteCreated();
                MainPaletteSet.Dock = DockSides.Left;
                MainPaletteSet.Visible = true;
            }
            catch { }
        }

        public void Terminate()
        {
            if (MainPaletteSet != null)
            {
                MainPaletteSet.Visible = false;
                MainPaletteSet.Dispose();
                MainPaletteSet = null;
            }
        }

        public static void EnsurePaletteCreated()
        {
            if (MainPaletteSet == null)
            {
                // Unique GUID for AutoCAD to remember settings & state
                var guid = new Guid("9F39B5BF-341C-437C-ABB1-48637E58465E");
                MainPaletteSet = new PaletteSet("CAD AI Assistant", guid)
                {
                    MinimumSize = new Size(320, 500),
                    Size = new Size(380, 650),
                    Style = PaletteSetStyles.ShowAutoHideButton |
                            PaletteSetStyles.ShowCloseButton |
                            PaletteSetStyles.ShowPropertiesMenu,
                    Dock = DockSides.Left // Always default to LEFT
                };

                PaletteContent = new AiPaletteControl();

                // Host the WPF control in ElementHost
                var host = new ElementHost
                {
                    Dock = System.Windows.Forms.DockStyle.Fill,
                    Child = PaletteContent
                };

                MainPaletteSet.Add("CAD AI", host);

                try
                {
                    Application.DocumentManager.DocumentActivated += (s, e) =>
                    {
                        try
                        {
                            PaletteContent?.Dispatcher.BeginInvoke(new Action(() =>
                            {
                                PaletteContent.OnActiveDrawingChanged();
                            }));
                        }
                        catch { }
                    };
                }
                catch { }
            }
        }
    }

    public class PluginCommands
    {
        [CommandMethod("AICAD")]
        public void ShowAiPalette()
        {
            try
            {
                PluginApp.EnsurePaletteCreated();
                PluginApp.MainPaletteSet.Dock = DockSides.Left;
                PluginApp.MainPaletteSet.Visible = true;
            }
            catch (System.Exception ex)
            {
                var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
                ed?.WriteMessage("\nخطأ أثناء فتح البانل: " + ex.Message);
            }
        }

        [CommandMethod("AICAD_CONFIG")]
        public void OpenAiConfig()
        {
            try
            {
                ConfigManager.Clear();
                PluginApp.EnsurePaletteCreated();
                PluginApp.MainPaletteSet.Dock = DockSides.Left;
                PluginApp.MainPaletteSet.Visible = true;
            }
            catch (System.Exception ex)
            {
                var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
                ed?.WriteMessage("\nخطأ في إعادة ضبط الإعدادات: " + ex.Message);
            }
        }
    }
}
