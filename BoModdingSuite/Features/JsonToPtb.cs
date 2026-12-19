using System.CommandLine;
using System.Diagnostics;
using BoModdingSuite.Model.Ptb;
using Newtonsoft.Json;

namespace BoModdingSuite.Features;

public static class JsonToPtb
{
    public static Argument<FileInfo> InputArg { get; set; } = new ("inputJsonPath")
        { Description = "Location of the JSON file to convert to PTB." };
    public static Argument<string?> OutputArg { get; set; } = new ("outputPath")
        { Description = "Where to place the converted result. Finds vacant name in the same folder as input, if not provided.", Arity = ArgumentArity.ZeroOrOne};
    public static Option<bool> OverwriteOpt { get; set; } = new ("--overwrite", "-o") {Description = "Provide this argument to allow the output file to be overwritten (first valid automatic file name will be overwritten)."};
    
    public static Command Construct()
    {
        //this is my first time using this library. Hopefully it doesn't end up enshittifying my app
        
        
        var result = new Command("jsontoptb",
            "Converts JSON to Phobic Tree Binary. Output PTB is version 2. Input JSON must not have any Array values.")
        {
            InputArg,
            OutputArg,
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
            var targetFile = parseResult.GetValue(InputArg);
            if(targetFile == null)
                throw new ArgumentNullException(InputArg.Name, "Input JSON argument not provided.");
            if(!targetFile.Exists)
                throw new InvalidOperationException($"Input JSON file ({targetFile.FullName}) doesn't exist. Check your spelling.");
            string? outputPath = parseResult.GetValue(OutputArg);
            bool overwrite = parseResult.GetValue(OverwriteOpt);
            if (outputPath == null)
            {
                outputPath = Path.Join(targetFile.DirectoryName,
                    Path.GetFileNameWithoutExtension(targetFile.Name) + ".ptb");
                //I want to minimize accidental file overwrites. So let's try an alternate filename.
                outputPath = PtbToJson.TryFindVacantNameFor(outputPath, overwrite);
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
            

            ConvertJsonToPtb(targetFile.FullName, outputPath, stopwatch);
            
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
    
    public static void ConvertJsonToPtb(string jsonInputPath, string outputPath, Stopwatch? stopwatch = null)
    {
        PtbNode result;
        try
        {
            var mustNotBeNull = JsonConvert.DeserializeObject<PtbNode>(File.ReadAllText(jsonInputPath));
            result = mustNotBeNull ?? throw new InvalidOperationException("JSON PTB Deserialize: Deserialization result is null");
        }
        catch (Exception e)
        {
            throw new InvalidOperationException("JSON PTB Deserialize: " + e.Message);
        }
        if(stopwatch != null)
            Program.LogLineTimed(stopwatch, $"Finished reading JSON file, deserialized to PTB Node. Root node has {result.Length} children. Total amount of nodes: {result.GetTotalNodeCount()}");

        PtbNode.WritePtb(stopwatch, result, outputPath);
    }
}