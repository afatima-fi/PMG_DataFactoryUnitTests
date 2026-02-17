using System.Text.Json;

namespace UnitTestsUsingAZDFTestFrameWrk.CodeCoverage
{
    public class CodeCoverageConfiguration
    {
        public bool EnableCoverage { get; set; } = true;
        public string OutputDirectory { get; set; } = "CodeCoverageReports";
        public List<string> PipelinesToAnalyze { get; set; } = new();
        public List<string> ActivitiesToTrack { get; set; } = new();
        public CoverageThresholds Thresholds { get; set; } = new();
    }

    public class CoverageThresholds
    {
        public double MinimumActivityCoverage { get; set; } = 80.0;
        public double MinimumBranchCoverage { get; set; } = 70.0;
        public double MinimumParameterCoverage { get; set; } = 90.0;
    }
}