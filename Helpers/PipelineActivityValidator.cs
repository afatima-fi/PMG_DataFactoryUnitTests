
using System.Text.Json;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    /// <summary>
    /// Provides validation methods for Azure Data Factory pipeline activities.
    /// </summary>
    public static class PipelineActivityValidator
    {
        /// <summary>
        /// Gets the set of supported activity types.
        /// </summary>
        public static HashSet<string> GetSupportedActivityTypes() => new()
        {
            "Copy", "SqlServerStoredProcedure", "Script", "Lookup", 
            "ExecuteDataFlow", "SetVariable", "ForEach", "IfCondition",
            "Wait", "WebActivity", "ExecutePipeline"
        };

        /// <summary>
        /// Validates that an activity has required properties (name and type).
        /// </summary>
        public static void ValidateActivityRequiredProperties(JsonElement activity, int activityCount)
        {
            if (!activity.TryGetProperty("name", out var name))
            {
                throw new AssertFailedException($"Activity #{activityCount} must have a name");
            }

            if (!activity.TryGetProperty("type", out var type))
            {
                throw new AssertFailedException($"Activity #{activityCount} must have a type");
            }

            var activityName = name.GetString();
            var activityType = type.GetString();

            if (string.IsNullOrWhiteSpace(activityName))
            {
                throw new AssertFailedException($"Activity #{activityCount} name cannot be empty");
            }

            if (string.IsNullOrWhiteSpace(activityType))
            {
                throw new AssertFailedException($"Activity #{activityCount} type cannot be empty");
            }
        }

        /// <summary>
        /// Validates and counts activity types, ensuring all are supported.
        /// </summary>
        public static Dictionary<string, int> ValidateAndCountActivityTypes(
            JsonElement activities, 
            HashSet<string> supportedTypes)
        {
            var activityTypes = new Dictionary<string, int>();
            
            foreach (var activity in activities.EnumerateArray())
            {
                var activityType = activity.GetProperty("type").GetString()!;
                
                if (!supportedTypes.Contains(activityType))
                {
                    throw new AssertFailedException($"Unsupported activity type: {activityType}");
                }
                
                if (!activityTypes.ContainsKey(activityType))
                {
                    activityTypes[activityType] = 0;
                }
                activityTypes[activityType]++;
            }

            return activityTypes;
        }

        /// <summary>
        /// Validates Copy activities have required source and sink properties.
        /// </summary>
        public static int ValidateCopyActivities(JsonElement activities)
        {
            int copyActivityCount = 0;
            
            foreach (var activity in activities.EnumerateArray())
            {
                var activityType = activity.GetProperty("type").GetString();
                
                if (activityType == "Copy")
                {
                    copyActivityCount++;
                    var activityName = activity.GetProperty("name").GetString();
                    
                    if (!activity.TryGetProperty("typeProperties", out var typeProperties))
                    {
                        throw new AssertFailedException($"Copy activity '{activityName}' must have typeProperties");
                    }

                    ValidateCopyActivitySourceAndSink(activityName!, typeProperties);

                    if (!activity.TryGetProperty("inputs", out _))
                    {
                        throw new AssertFailedException($"Copy activity '{activityName}' must have inputs");
                    }

                    if (!activity.TryGetProperty("outputs", out _))
                    {
                        throw new AssertFailedException($"Copy activity '{activityName}' must have outputs");
                    }
                }
            }

            return copyActivityCount;
        }

        /// <summary>
        /// Validates that a Copy activity has valid source and sink configurations.
        /// </summary>
        public static void ValidateCopyActivitySourceAndSink(string activityName, JsonElement typeProperties)
        {
            if (!typeProperties.TryGetProperty("source", out var source))
            {
                throw new AssertFailedException($"Copy activity '{activityName}' must have source");
            }

            if (!source.TryGetProperty("type", out _))
            {
                throw new AssertFailedException($"Copy activity '{activityName}' source must have a type");
            }

            if (!typeProperties.TryGetProperty("sink", out var sink))
            {
                throw new AssertFailedException($"Copy activity '{activityName}' must have sink");
            }

            if (!sink.TryGetProperty("type", out _))
            {
                throw new AssertFailedException($"Copy activity '{activityName}' sink must have a type");
            }
        }

        /// <summary>
        /// Validates Stored Procedure activities have procedure names.
        /// </summary>
        public static int ValidateStoredProcedureActivities(JsonElement activities)
        {
            int spActivityCount = 0;
            
            foreach (var activity in activities.EnumerateArray())
            {
                var activityType = activity.GetProperty("type").GetString();
                
                if (activityType == "SqlServerStoredProcedure")
                {
                    spActivityCount++;
                    var activityName = activity.GetProperty("name").GetString();
                    
                    if (!activity.TryGetProperty("typeProperties", out var typeProperties))
                    {
                        throw new AssertFailedException($"SP activity '{activityName}' must have typeProperties");
                    }

                    if (!typeProperties.TryGetProperty("storedProcedureName", out var spName))
                    {
                        throw new AssertFailedException($"SP activity '{activityName}' must have storedProcedureName");
                    }

                    var procedureName = spName.GetString();
                    if (string.IsNullOrWhiteSpace(procedureName))
                    {
                        throw new AssertFailedException($"SP activity '{activityName}' procedure name should not be empty");
                    }
                }
            }

            return spActivityCount;
        }

        /// <summary>
        /// Validates a Stored Procedure activity configuration.
        /// </summary>
        public static void ValidateStoredProcedureActivity(JsonElement typeProperties)
        {
            if (!typeProperties.TryGetProperty("storedProcedureName", out _))
            {
                throw new AssertFailedException("Stored procedure activity must have storedProcedureName");
            }
        }

        /// <summary>
        /// Validates a Script activity configuration.
        /// </summary>
        public static void ValidateScriptActivity(JsonElement typeProperties)
        {
            if (!typeProperties.TryGetProperty("scripts", out _))
            {
                throw new AssertFailedException("Script activity must have scripts property");
            }
        }

        /// <summary>
        /// Validates a Copy activity configuration.
        /// </summary>
        public static void ValidateCopyActivity(JsonElement typeProperties)
        {
            if (!typeProperties.TryGetProperty("source", out _))
            {
                throw new AssertFailedException("Copy activity must have source");
            }

            if (!typeProperties.TryGetProperty("sink", out _))
            {
                throw new AssertFailedException("Copy activity must have sink");
            }
        }

        /// <summary>
        /// Validates a Lookup activity configuration.
        /// </summary>
        public static void ValidateLookupActivity(JsonElement typeProperties)
        {
            if (!typeProperties.TryGetProperty("source", out _))
            {
                throw new AssertFailedException("Lookup activity must have source");
            }
        }
    }
}