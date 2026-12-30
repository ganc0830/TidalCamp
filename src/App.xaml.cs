using System.IO;
using System.Windows;

namespace TidalCamp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--self-test", var log])
        {
            try
            {
                using var writer = new StreamWriter(new FileStream(log, FileMode.CreateNew));
                try
                {
                    var checks = CampTests.Run(Islands.All);
                    checks.AddRange(Travel.Check());
                    checks.AddRange(MapTests.Run());
                    checks.AddRange(TrialTests.Run());
                    writer.WriteLine($"TidalCamp 1.3.0 | {checks.Count} tests passed");
                    foreach (var check in checks) writer.WriteLine("PASS  " + check);
                    Shutdown(0);
                }
                catch(Exception error) { writer.WriteLine(error); Shutdown(1); }
            }
            catch(IOException) { Shutdown(2); }
            catch(UnauthorizedAccessException) { Shutdown(2); }
            return;
        }
        new MainWindow().Show();
    }
}