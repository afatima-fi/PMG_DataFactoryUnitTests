using System.Text.Json;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    /// <summary>
    /// Simulates Azure Data Factory pipeline activity execution for testing.
    /// </summary>
    public static class PipelineActivitySimulator
    {
        /// <summary>
        /// Simulates execution of an update cash activity.
        /// </summary>
        public static ActivityExecutionResult SimulateUpdateCashActivity(
            JsonElement activity,
            List<Dictionary<string, object>> data)
        {
            var result = new ActivityExecutionResult
            {
                Success = true,
                StartTime = DateTime.UtcNow
            };

            try
            {
                var activityType = activity.GetProperty("type").GetString();
                var accountsToUpdate = TestData.MockCashAccountDataProvider.FilterCashAccountsWithoutModel(data);

                result.RowsProcessed = accountsToUpdate.Count;

                result.Output = activityType switch
                {
                    "SqlServerStoredProcedure" => new Dictionary<string, object>
                    {
                        { "ReturnValue", 0 },
                        { "RowsAffected", accountsToUpdate.Count },
                        { "UpdatedAccounts", string.Join(", ", accountsToUpdate.Select(a => a["AccountId"])) }
                    },
                    "Script" => new Dictionary<string, object>
                    {
                        { "UpdatedRows", accountsToUpdate.Count },
                        { "Message", $"Successfully updated {accountsToUpdate.Count} Cash accounts" }
                    },
                    _ => result.Output
                };

                Thread.Sleep(50); // Simulate processing time

                result.EndTime = DateTime.UtcNow;
                result.Duration = result.EndTime - result.StartTime;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.EndTime = DateTime.UtcNow;
                result.Duration = result.EndTime - result.StartTime;
            }

            return result;
        }

        /// <summary>
        /// Simulates execution of a single activity.
        /// </summary>
        public static ActivityExecutionResult SimulateActivityExecution(
            JsonElement activity,
            List<Dictionary<string, object>> data)
        {
            return new ActivityExecutionResult
            {
                Success = true,
                RowsProcessed = data.Count,
                StartTime = DateTime.UtcNow,
                EndTime = DateTime.UtcNow.AddMilliseconds(100),
                Duration = TimeSpan.FromMilliseconds(100)
            };
        }

        /// <summary>
        /// Simulates execution of an entire pipeline.
        /// </summary>
        public static PipelineExecutionResult SimulatePipelineExecution(
            JsonElement activities,
            List<Dictionary<string, object>> data)
        {
            var result = new PipelineExecutionResult
            {
                Success = true,
                StartTime = DateTime.UtcNow
            };

            try
            {
                foreach (var activity in activities.EnumerateArray())
                {
                    result.ActivitiesExecuted++;
                    var activityResult = SimulateActivityExecution(activity, data);
                    
                    if (!activityResult.Success)
                    {
                        result.Success = false;
                        result.ErrorMessage = activityResult.ErrorMessage;
                        break;
                    }
                    
                    result.TotalRecordsProcessed += activityResult.RowsProcessed;
                }

                result.EndTime = DateTime.UtcNow;
                result.TotalDuration = result.EndTime - result.StartTime;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.EndTime = DateTime.UtcNow;
                result.TotalDuration = result.EndTime - result.StartTime;
            }

            return result;
        }
    }

    /// <summary>
    /// Represents the result of an activity execution.
    /// </summary>
    public class ActivityExecutionResult
    {
        public bool Success { get; set; }
        public int RowsProcessed { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration { get; set; }
        public string? ErrorMessage { get; set; }
        public Dictionary<string, object>? Output { get; set; }
    }

    /// <summary>
    /// Represents the result of a pipeline execution.
    /// </summary>
    public class PipelineExecutionResult
    {
        public bool Success { get; set; }
        public int ActivitiesExecuted { get; set; }
        public int TotalRecordsProcessed { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public string? ErrorMessage { get; set; }
    }
}