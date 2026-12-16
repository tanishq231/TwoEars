using TwoEars.Core;

namespace TwoEars.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(new WasapiAudioDeviceCatalog(), new WasapiLoopbackRelay()));
    }
}
