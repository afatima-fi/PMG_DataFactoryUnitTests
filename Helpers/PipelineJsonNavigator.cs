using System.Text.Json;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    /// <summary>
    /// Provides navigation methods for Azure Data Factory pipeline JSON documents.
    /// </summary>
    public static class PipelineJsonNavigator
    {
        /// <summary>
        /// Finds an activity by name in the activities array.
        /// </summary>
        public static JsonElement? FindActivityByName(JsonElement activities, string activityName)
        {
            foreach (var activity in activities.EnumerateArray())
            {
                var name = activity.GetProperty("name").GetString();
                if (name?.Equals(activityName, StringComparison.OrdinalIgnoreCase) == true)
                {
                    return activity;
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the pipeline root element from a JsonDocument.
        /// </summary>
        public static JsonElement GetPipelineRoot(JsonDocument pipelineDocument)
        {
            return pipelineDocument.RootElement;
        }

        /// <summary>
        /// Gets the properties element from a pipeline root.
        /// </summary>
        public static JsonElement GetPipelineProperties(JsonElement pipelineRoot)
        {
            return pipelineRoot.GetProperty("properties");
        }

        /// <summary>
        /// Gets the activities array from pipeline properties.
        /// </summary>
        public static JsonElement GetPipelineActivities(JsonElement pipelineProperties)
        {
            return pipelineProperties.GetProperty("activities");
        }

        /// <summary>
        /// Gets activities directly from a JsonDocument.
        /// </summary>
        public static JsonElement GetActivitiesFromDocument(JsonDocument pipelineDocument)
        {
            var root = GetPipelineRoot(pipelineDocument);
            var properties = GetPipelineProperties(root);
            return GetPipelineActivities(properties);
        }
    }
}