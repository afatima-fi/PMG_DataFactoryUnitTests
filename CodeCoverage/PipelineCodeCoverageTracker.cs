using System.Text.Json;
using System.Text.Json.Serialization;

namespace UnitTestsUsingAZDFTestFrameWrk.CodeCoverage
{
    public class PipelineCodeCoverageTracker
    {
        private readonly Dictionary<string, PipelineCoverageData> _pipelineCoverage = new();
        private readonly string _outputDirectory;

        public PipelineCodeCoverageTracker(string outputDirectory = "CodeCoverageReports")
        {
            _outputDirectory = outputDirectory;
            Directory.CreateDirectory(_outputDirectory);
        }

        public void TrackPipelineExecution(string pipelineName)
        {
            if (!_pipelineCoverage.ContainsKey(pipelineName))
            {
                _pipelineCoverage[pipelineName] = new PipelineCoverageData
                {
                    PipelineName = pipelineName,
                    ExecutionCount = 0
                };
            }

            _pipelineCoverage[pipelineName].ExecutionCount++;
            _pipelineCoverage[pipelineName].LastExecuted = DateTime.UtcNow;
        }

        public void TrackActivityExecution(string pipelineName, string activityName, string activityType)
        {
            if (!_pipelineCoverage.ContainsKey(pipelineName))
            {
                TrackPipelineExecution(pipelineName);
            }

            var pipeline = _pipelineCoverage[pipelineName];
            
            if (!pipeline.ActivityCoverage.ContainsKey(activityName))
            {
                pipeline.ActivityCoverage[activityName] = new ActivityCoverageData
                {
                    ActivityName = activityName,
                    ActivityType = activityType
                };
            }

            pipeline.ActivityCoverage[activityName].ExecutionCount++;
            pipeline.ActivityCoverage[activityName].LastExecuted = DateTime.UtcNow;
        }

        public void TrackBranch(string pipelineName, string activityName, string branchName, bool executed)
        {
            if (!_pipelineCoverage.ContainsKey(pipelineName))
            {
                TrackPipelineExecution(pipelineName);
            }

            var pipeline = _pipelineCoverage[pipelineName];
            
            if (!pipeline.ActivityCoverage.ContainsKey(activityName))
            {
                pipeline.ActivityCoverage[activityName] = new ActivityCoverageData
                {
                    ActivityName = activityName
                };
            }

            var activity = pipeline.ActivityCoverage[activityName];
            
            if (!activity.BranchCoverage.ContainsKey(branchName))
            {
                activity.BranchCoverage[branchName] = new BranchCoverageData
                {
                    BranchName = branchName
                };
            }

            if (executed)
            {
                activity.BranchCoverage[branchName].ExecutionCount++;
            }
            else
            {
                activity.BranchCoverage[branchName].NotExecutedCount++;
            }
        }

        public void TrackParameterUsage(string pipelineName, string parameterName, object? value)
        {
            if (!_pipelineCoverage.ContainsKey(pipelineName))
            {
                TrackPipelineExecution(pipelineName);
            }

            var pipeline = _pipelineCoverage[pipelineName];
            
            if (!pipeline.ParameterCoverage.ContainsKey(parameterName))
            {
                pipeline.ParameterCoverage[parameterName] = new ParameterCoverageData
                {
                    ParameterName = parameterName
                };
            }

            pipeline.ParameterCoverage[parameterName].UsageCount++;
            
            if (value != null && !pipeline.ParameterCoverage[parameterName].ValuesUsed.Contains(value.ToString()!))
            {
                pipeline.ParameterCoverage[parameterName].ValuesUsed.Add(value.ToString()!);
            }
        }

        public CoverageReport GenerateReport()
        {
            var report = new CoverageReport
            {
                GeneratedAt = DateTime.UtcNow,
                TotalPipelines = _pipelineCoverage.Count
            };

            foreach (var (pipelineName, coverage) in _pipelineCoverage)
            {
                var pipelineReport = new PipelineCoverageReport
                {
                    PipelineName = pipelineName,
                    ExecutionCount = coverage.ExecutionCount,
                    TotalActivities = coverage.ActivityCoverage.Count,
                    ActivitiesCovered = coverage.ActivityCoverage.Count(a => a.Value.ExecutionCount > 0),
                    TotalBranches = coverage.ActivityCoverage.Sum(a => a.Value.BranchCoverage.Count),
                    BranchesCovered = coverage.ActivityCoverage.Sum(a =>
                        a.Value.BranchCoverage.Count(b => b.Value.ExecutionCount > 0)),
                    TotalParameters = coverage.ParameterCoverage.Count,
                    ParametersUsed = coverage.ParameterCoverage.Count(p => p.Value.UsageCount > 0)
                };

                pipelineReport.ActivityCoveragePercentage =
                    pipelineReport.TotalActivities > 0
                        ? (pipelineReport.ActivitiesCovered * 100.0 / pipelineReport.TotalActivities)
                        : 100.0;

                pipelineReport.BranchCoveragePercentage =
                    pipelineReport.TotalBranches > 0
                        ? (pipelineReport.BranchesCovered * 100.0 / pipelineReport.TotalBranches)
                        : 100.0;

                pipelineReport.ParameterCoveragePercentage =
                    pipelineReport.TotalParameters > 0
                        ? (pipelineReport.ParametersUsed * 100.0 / pipelineReport.TotalParameters)
                        : 100.0;

                report.PipelineReports.Add(pipelineReport);
            }

            // Calculate overall metrics
            if (report.PipelineReports.Count > 0)
            { 
            report.OverallActivityCoverage =
                report.PipelineReports.Average(p => p.ActivityCoveragePercentage);
            report.OverallBranchCoverage =
                report.PipelineReports.Average(p => p.BranchCoveragePercentage);
            report.OverallParameterCoverage =
                report.PipelineReports.Average(p => p.ParameterCoveragePercentage);
        }

            return report;
        }

        public void SaveReport(string fileName = "coverage-report.json")
        {
            var report = GenerateReport();
            var filePath = Path.Combine(_outputDirectory, fileName);
            
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            var json = JsonSerializer.Serialize(report, options);
            File.WriteAllText(filePath, json);
        }

        public void SaveHtmlReport(string fileName = "coverage-report.html")
        {
            var report = GenerateReport();
            var filePath = Path.Combine(_outputDirectory, fileName);
            
            var html = GenerateHtmlReport(report);
            File.WriteAllText(filePath, html);
        }

        private string GenerateHtmlReport(CoverageReport report)
        {
            var sb = new System.Text.StringBuilder();
            
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html>");
            sb.AppendLine("<head>");
            sb.AppendLine("    <title>Data Factory Code Coverage Report</title>");
            sb.AppendLine("    <style>");
            sb.AppendLine("        body { font-family: Arial, sans-serif; margin: 20px; }");
            sb.AppendLine("        h1 { color: #0078d4; }");
            sb.AppendLine("        .summary { background-color: #f0f0f0; padding: 15px; margin: 20px 0; }");
            sb.AppendLine("        .coverage-high { color: green; font-weight: bold; }");
            sb.AppendLine("        .coverage-medium { color: orange; font-weight: bold; }");
            sb.AppendLine("        .coverage-low { color: red; font-weight: bold; }");
            sb.AppendLine("        table { border-collapse: collapse; width: 100%; margin: 20px 0; }");
            sb.AppendLine("        th, td { border: 1px solid #ddd; padding: 8px; text-align: left; }");
            sb.AppendLine("        th { background-color: #0078d4; color: white; }");
            sb.AppendLine("        .progress-bar { width: 100%; background-color: #f0f0f0; }");
            sb.AppendLine("        .progress { height: 20px; }");
            sb.AppendLine("        .progress-high { background-color: #4caf50; }");
            sb.AppendLine("        .progress-medium { background-color: #ff9800; }");
            sb.AppendLine("        .progress-low { background-color: #f44336; }");
            sb.AppendLine("    </style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            
            sb.AppendLine("    <h1>Azure Data Factory Code Coverage Report</h1>");
            sb.AppendLine($"    <p>Generated: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} UTC</p>");
            
            sb.AppendLine("    <div class='summary'>");
            sb.AppendLine($"        <h2>Overall Summary</h2>");
            sb.AppendLine($"        <p>Total Pipelines: {report.TotalPipelines}</p>");
            sb.AppendLine($"        <p>Activity Coverage: {GetCoverageClass(report.OverallActivityCoverage, report.OverallActivityCoverage)}</p>");
            sb.AppendLine($"        <p>Branch Coverage: {GetCoverageClass(report.OverallBranchCoverage, report.OverallBranchCoverage)}</p>");
            sb.AppendLine($"        <p>Parameter Coverage: {GetCoverageClass(report.OverallParameterCoverage, report.OverallParameterCoverage)}</p>");
            sb.AppendLine("    </div>");
            
            sb.AppendLine("    <h2>Pipeline Details</h2>");
            sb.AppendLine("    <table>");
            sb.AppendLine("        <tr>");
            sb.AppendLine("            <th>Pipeline Name</th>");
            sb.AppendLine("            <th>Executions</th>");
            sb.AppendLine("            <th>Activity Coverage</th>");
            sb.AppendLine("            <th>Branch Coverage</th>");
            sb.AppendLine("            <th>Parameter Coverage</th>");
            sb.AppendLine("        </tr>");
            
            foreach (var pipeline in report.PipelineReports)
            {
                sb.AppendLine("        <tr>");
                sb.AppendLine($"            <td>{pipeline.PipelineName}</td>");
                sb.AppendLine($"            <td>{pipeline.ExecutionCount}</td>");
                sb.AppendLine($"            <td>{GetProgressBar(pipeline.ActivityCoveragePercentage)}</td>");
                sb.AppendLine($"            <td>{GetProgressBar(pipeline.BranchCoveragePercentage)}</td>");
                sb.AppendLine($"            <td>{GetProgressBar(pipeline.ParameterCoveragePercentage)}</td>");
                sb.AppendLine("        </tr>");
            }
            
            sb.AppendLine("    </table>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");
            
            return sb.ToString();
        }

        private string GetCoverageClass(double coverage, double value)
        {
            var className = coverage >= 80 ? "coverage-high" : coverage >= 60 ? "coverage-medium" : "coverage-low";
            return $"<span class='{className}'>{value:F2}%</span>";
        }

        private string GetProgressBar(double percentage)
        {
            var progressClass = percentage >= 80 ? "progress-high" : percentage >= 60 ? "progress-medium" : "progress-low";
            return $"<div class='progress-bar'><div class='progress {progressClass}' style='width: {percentage}%'></div></div> {percentage:F2}%";
        }
    }

    #region Data Classes

    public class PipelineCoverageData
    {
        public string PipelineName { get; set; } = string.Empty;
        public int ExecutionCount { get; set; }
        public DateTime? LastExecuted { get; set; }
        public Dictionary<string, ActivityCoverageData> ActivityCoverage { get; set; } = new();
        public Dictionary<string, ParameterCoverageData> ParameterCoverage { get; set; } = new();
    }

    public class ActivityCoverageData
    {
        public string ActivityName { get; set; } = string.Empty;
        public string ActivityType { get; set; } = string.Empty;
        public int ExecutionCount { get; set; }
        public DateTime? LastExecuted { get; set; }
        public Dictionary<string, BranchCoverageData> BranchCoverage { get; set; } = new();
    }

    public class BranchCoverageData
    {
        public string BranchName { get; set; } = string.Empty;
        public int ExecutionCount { get; set; }
        public int NotExecutedCount { get; set; }
    }

    public class ParameterCoverageData
    {
        public string ParameterName { get; set; } = string.Empty;
        public int UsageCount { get; set; }
        public List<string> ValuesUsed { get; set; } = new();
    }

    public class CoverageReport
    {
        public DateTime GeneratedAt { get; set; }
        public int TotalPipelines { get; set; }
        public double OverallActivityCoverage { get; set; }
        public double OverallBranchCoverage { get; set; }
        public double OverallParameterCoverage { get; set; }
        public List<PipelineCoverageReport> PipelineReports { get; set; } = new();
    }

    public class PipelineCoverageReport
    {
        public string PipelineName { get; set; } = string.Empty;
        public int ExecutionCount { get; set; }
        public int TotalActivities { get; set; }
        public int ActivitiesCovered { get; set; }
        public double ActivityCoveragePercentage { get; set; }
        public int TotalBranches { get; set; }
        public int BranchesCovered { get; set; }
        public double BranchCoveragePercentage { get; set; }
        public int TotalParameters { get; set; }
        public int ParametersUsed { get; set; }
        public double ParameterCoveragePercentage { get; set; }
    }

    #endregion
}