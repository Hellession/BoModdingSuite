using System.CommandLine;
using System.Diagnostics;
using BoModdingSuite.Features;

namespace BoModdingSuite;

public static class Program
{
    public static void LogLineTimed(Stopwatch stopwatch, object? entry)
    {
        LogLineTimed(stopwatch.Elapsed.TotalSeconds, entry);
    }
    
    public static void LogLineTimed(double time, object? entry)
    {
        Console.WriteLine($"[{Math.Round(time, 2)}] " + entry);
    }
    
    public static int Main(string[] args)
    {
        var rootCmd = new RootCommand("Bounce On Modding Suite tool. If you wish to learn more about each command, you can use the --help option with each command!") { Unbundle.Construct(), PtbToJson.Construct(), JsonToPtb.Construct() };
        
        return rootCmd.Parse(args).Invoke();
    }
}
