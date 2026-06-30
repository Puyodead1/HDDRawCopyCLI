using System;
using System.Threading.Tasks;
using RawCopy.App;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (!CliCommandLine.TryParse(args, out CliCommandLine options, out string error))
        {
            Console.Error.WriteLine(error ?? "Invalid command line.");
            return 1;
        }
        if (options.ShowHelp)
        {
            Console.WriteLine(CliCommandLine.HelpText);
            return 0;
        }
        if (!options.IsCliCommand)
        {
            Console.Error.WriteLine("No command specified. Use --help for usage.");
            return 1;
        }
        AppSettingsStore settings = new AppSettingsStore();
        return await CliRunner.RunAsync(options, settings).ConfigureAwait(false);
    }
}