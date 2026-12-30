using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Principal;

namespace CompanyPaisa.Agent.Setup;

/// <summary>
/// "setup install" and "setup uninstall": what CompanyPaisaSetup.exe runs once this version is in its folder. The answers
/// come in as JSON (<see cref="SetupRequest"/>), never as arguments, which every program on the PC can see.
/// </summary>
[SupportedOSPlatform("windows")]
public static class SetupCommand
{
    public static async Task<int> RunAsync(string[] args, TextReader input, Action<string> say, CancellationToken ct = default)
    {
        try
        {
            using (var me = WindowsIdentity.GetCurrent())
                if (!new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator))
                    throw new SetupException("Setup needs administrator rights.");

            var instance = args.SkipWhile(a => a != "--instance").Skip(1).FirstOrDefault() ?? "";
            if (instance.Any(c => !char.IsAsciiLetterOrDigit(c))) throw new SetupException("--instance takes letters and digits only.");
            var service = new WindowsWorkerService(instance);
            var installer = new WorkerInstaller(service, new SignInTaskAgent(), new SetupChecks(), new WindowsSecretProtector(wholePc: true), service.Folders, say);
            switch (args)
            {
                case ["install", ..]:
                    await installer.InstallAsync(SetupRequest.Read(await input.ReadToEndAsync(ct)), Environment.ProcessPath!, Version, instance, ct);
                    return 0;
                case ["uninstall", ..]:
                    installer.Uninstall(args.Contains("--delete-data"));
                    return 0;
                default:
                    say("Use: setup install | setup uninstall [--delete-data]");
                    return 2;
            }
        }
        catch (Exception ex) when (ex is SetupException or IOException or UnauthorizedAccessException)
        {
            say(ex.Message);
            return 1;
        }
    }

    public static string Version => typeof(SetupCommand).Assembly.GetName().Version!.ToString(3);
}
