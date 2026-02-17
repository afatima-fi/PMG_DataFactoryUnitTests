using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UnitTestsUsingAZDFTestFrameWrk.CodeCoverage;

namespace UnitTestsUsingAZDFTestFrameWrk.PipelineTests
{
    /// <summary>
    /// Base class for all pipeline unit tests.
    /// Provides common initialization, cleanup, and code coverage tracking functionality.
    /// </summary>
    public abstract class PipelineTestBase
    {
        /// <summary>
        /// Code coverage tracker shared across all pipeline tests in the assembly.
        /// </summary>
        protected static PipelineCodeCoverageTracker? CoverageTracker { get; private set; }

        /// <summary>
        /// Gets or sets the test context which provides information about and functionality for the current test run.
        /// </summary>
        public TestContext TestContext { get; set; } = null!;

        /// <summary>
        /// Initializes resources at the assembly level before any tests run.
        /// Creates and initializes the code coverage tracker for the entire test run.
        /// </summary>
        /// <param name="context">The test context provided by MSTest.</param>
        [AssemblyInitialize]
        public static void AssemblyInitialize(TestContext context)
        {
            // Initialize coverage tracker for the entire test run
            CoverageTracker = new PipelineCodeCoverageTracker();
        }

        /// <summary>
        /// Cleans up resources and generates coverage reports at the assembly level after all tests have run.
        /// Outputs JSON and HTML coverage reports showing activity, branch, and parameter coverage metrics.
        /// </summary>
        [AssemblyCleanup]
        public static void AssemblyCleanup()
        {
            // Generate coverage reports at the end of all tests
            if (CoverageTracker != null)
            {
                Console.WriteLine("\n========================================");
                Console.WriteLine("Generating Code Coverage Reports...");
                Console.WriteLine("========================================\n");

                CoverageTracker.SaveReport("adf-coverage-report.json");
                CoverageTracker.SaveHtmlReport("adf-coverage-report.html");

                var report = CoverageTracker.GenerateReport();
                
                Console.WriteLine($"Total Pipelines Tested: {report.TotalPipelines}");
                Console.WriteLine($"Overall Activity Coverage: {report.OverallActivityCoverage:F2}%");
                Console.WriteLine($"Overall Branch Coverage: {report.OverallBranchCoverage:F2}%");
                Console.WriteLine($"Overall Parameter Coverage: {report.OverallParameterCoverage:F2}%");
                Console.WriteLine();

                foreach (var pipeline in report.PipelineReports)
                {
                    Console.WriteLine($"Pipeline: {pipeline.PipelineName}");
                    Console.WriteLine($"  Executions: {pipeline.ExecutionCount}");
                    Console.WriteLine($"  Activity Coverage: {pipeline.ActivityCoveragePercentage:F2}% ({pipeline.ActivitiesCovered}/{pipeline.TotalActivities})");
                    Console.WriteLine($"  Branch Coverage: {pipeline.BranchCoveragePercentage:F2}% ({pipeline.BranchesCovered}/{pipeline.TotalBranches})");
                    Console.WriteLine($"  Parameter Coverage: {pipeline.ParameterCoveragePercentage:F2}% ({pipeline.ParametersUsed}/{pipeline.TotalParameters})");
                    Console.WriteLine();
                }

                var reportsPath = Path.GetFullPath("CodeCoverageReports");
                Console.WriteLine($"Coverage reports saved to: {reportsPath}");
                Console.WriteLine($"  - JSON Report: {Path.Combine(reportsPath, "adf-coverage-report.json")}");
                Console.WriteLine($"  - HTML Report: {Path.Combine(reportsPath, "adf-coverage-report.html")}");
                Console.WriteLine("\n========================================\n");
            }
        }

        /// <summary>
        /// Disposes of the pipeline JSON document to free resources.
        /// Derived classes should call this method from their ClassCleanup method.
        /// </summary>
        /// <param name="pipelineDocument">The JSON document to dispose.</param>
        protected static void DisposePipelineDocument(JsonDocument? pipelineDocument)
        {
            pipelineDocument?.Dispose();
        }
    }
}