using System;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    internal static class PipelineLocator
    {
        internal static string LocatePipeline(string pipelineName)
        {
            const string folderName = "\\pipeline";
            const string dataflowFolder = "\\dataflow";

            // First, check in the current directory and its parents
            var currentDirectory = new DirectoryInfo(AppContext.BaseDirectory);
            
             string[] AppParts = currentDirectory.FullName.Split(new[] { "\\PMG_ADF-TestProjects" }, 2, StringSplitOptions.None); ;

                    string part1 = (AppParts.Length > 1) ? AppParts[0] : string.Empty;
                    var potentialPath = Path.Join(part1, folderName, pipelineName);

            // var potentialPath = Path.Combine(currentDirectory.FullName, folderName, pipelineName);
            if (File.Exists(potentialPath))
            {
                return potentialPath;
            }
            else
                return Path.Join(part1, dataflowFolder, pipelineName);


            throw new FileNotFoundException($"Pipeline file '{pipelineName}' not found in '{folderName}' directory.");
        }
        
    }
}
