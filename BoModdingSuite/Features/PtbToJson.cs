using System.CommandLine;
using System.Diagnostics;
using BoModdingSuite.Model.Ptb;
using Newtonsoft.Json;

namespace BoModdingSuite.Features;

public static class PtbToJson
{
    public static Argument<FileInfo> InputArg { get; set; } = new ("inputPtbPath")
        { Description = "Location of the PTB file to convert to JSON." };
    public static Argument<string?> OutputArg { get; set; } = new ("outputPath")
        { Description = "Where to place the converted result. Finds vacant name in the same folder as input, if not provided.", Arity = ArgumentArity.ZeroOrOne};
    public static Option<bool> CompactOpt { get; set; } = new ("--compact", "-c") {Description = "Provide this argument to NOT beautify the output JSON."};
    public static Option<bool> OverwriteOpt { get; set; } = new ("--overwrite", "-o") {Description = "Provide this argument to allow the output file to be overwritten (first valid automatic file name will be overwritten)."};
    
    public static Command Construct()
    {
        //this is my first time using this library. Hopefully it doesn't end up enshittifying my app
        
        
        var result = new Command("ptbtojson",
            "Converts Phobic Tree Binary into JSON. Beautifies by default, unless '--compact' is requested.")
        {
            InputArg,
            OutputArg,
            CompactOpt,
            OverwriteOpt
        };
        result.SetAction(Run);
        return result;
    }
    
    public static int Run(ParseResult parseResult)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();
        try
        {
            //this is the first I am writing these arguments that should be supported at any position (-c or -o)
            //any argument can be one of those. Maybe I can handle arguments kind of like a queue?
            //proper arguments still have to be in the right order
            bool beautify = true;
            var targetFile = parseResult.GetValue(InputArg);
            if(targetFile == null)
                throw new ArgumentNullException(InputArg.Name, "Input PTB argument not provided.");
            if(!targetFile.Exists)
                throw new InvalidOperationException($"Input PTB file ({targetFile.FullName}) doesn't exist. Check your spelling.");
            string? outputPath = parseResult.GetValue(OutputArg);
            bool overwrite = parseResult.GetValue(OverwriteOpt);
            bool compact = parseResult.GetValue(CompactOpt);
            if (outputPath == null)
            {
                outputPath = Path.Join(targetFile.DirectoryName,
                    Path.GetFileNameWithoutExtension(targetFile.Name) + ".json");
                //I want to minimize accidental file overwrites. So let's try an alternate filename.
                outputPath = TryFindVacantNameFor(outputPath, overwrite);
            }
            else if(Directory.Exists(outputPath))
            {
                //outputPath 
                throw new InvalidOperationException($"The output path you've specified ({outputPath}) points to a folder, which cannot be replaced.");
            }
            else if(File.Exists(outputPath) && !overwrite)
            {
                //outputPath 
                throw new InvalidOperationException($"The output path you've specified ({outputPath}) already has a file. Not overwriting. Either remove some of those or allow overwrites with '-o' or '--overwrite'");
            }
            
            
            Program.LogLineTimed(stopwatch, beautify ? "Resulting JSON will be beautified (formatted). If you want a compact, but harder to read JSON, provide '-c' or '--compact' as an argument." : "Resulting JSON will be compact.");

            ConvertPtbToJson(targetFile.FullName, outputPath, compact, stopwatch);
            
            Program.LogLineTimed(stopwatch, "Operation complete.");
            return 0;
        }
        catch (Exception e)
        {
            Program.LogLineTimed(stopwatch, e.Message);
            //TODO: Remove when tool is complete
            Program.LogLineTimed(stopwatch, e.StackTrace);
        }

        return 1;
    }

    public static void ConvertPtbToJson(string ptbInputPath, string outputPath, bool compact = false, Stopwatch? stopwatch = null)
    {
        PtbNode result;
        try
        {
            result = PtbNode.ReadPtb(stopwatch, ptbInputPath);
        }
        catch (Exception e)
        {
            throw new InvalidOperationException("PTB Read: " + e.Message);
        }
        if(stopwatch != null)
            Program.LogLineTimed(stopwatch, $"Finished reading PTB file. Root node has {result.Length} children. Total amount of nodes: {result.GetTotalNodeCount()}");

        var jsonStr = JsonConvert.SerializeObject(result, compact ? Formatting.None : Formatting.Indented);
        File.WriteAllText(outputPath, jsonStr);
    }

    //TODO: Awkward place for a method used by different files
    public static string TryFindVacantNameFor(string fullPath, bool overwrite)
    {
        if ((!File.Exists(fullPath) || overwrite) && !Directory.Exists(fullPath))
            return fullPath;
        int suffix = 0;
        var directory = Path.GetDirectoryName(fullPath);
        var ext = Path.GetExtension(fullPath);
        var fileName = Path.GetFileNameWithoutExtension(fullPath);
        while ((File.Exists(fullPath) && !overwrite) || Directory.Exists(fullPath))
        {
            if(suffix>=51)
                throw new InvalidOperationException("Unable to find a vacant name for the output file (to avoid overwriting). Overwrites aren't allowed and there are 50 files or folders with names similar to the input file. Either remove some of those or allow overwrites with '-o' or '--overwrite'");
            suffix++;
            fullPath  = Path.Join(directory, fileName + "_" + suffix + ext);
        }

        return fullPath;
    }
}