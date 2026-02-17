using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    /// <summary>
    /// Provides dependency analysis methods for Azure Data Factory pipelines.
    /// </summary>
    public static class PipelineDependencyAnalyzer
    {
        /// <summary>
        /// Collects all activity names from a pipeline.
        /// </summary>
        public static HashSet<string> CollectActivityNames(JsonElement activities)
        {
            var activityNames = new HashSet<string>();

            foreach (var activity in activities.EnumerateArray())
            {
                var name = activity.GetProperty("name").GetString();
                if (name != null)
                {
                    activityNames.Add(name);
                }
            }

            return activityNames;
        }

        /// <summary>
        /// Validates all dependencies reference existing activities and have required properties.
        /// </summary>
        public static int ValidateDependencies(JsonElement activities, HashSet<string> activityNames)
        {
            int dependencyCount = 0;
            
            foreach (var activity in activities.EnumerateArray())
            {
                if (activity.TryGetProperty("dependsOn", out var dependsOn) && 
                    dependsOn.GetArrayLength() > 0)
                {
                    var activityName = activity.GetProperty("name").GetString();
                    dependencyCount += ValidateActivityDependencies(activityName!, dependsOn, activityNames);
                }
            }

            return dependencyCount;
        }

        /// <summary>
        /// Validates dependencies for a single activity.
        /// </summary>
        public static int ValidateActivityDependencies(
            string activityName, 
            JsonElement dependsOn, 
            HashSet<string> activityNames)
        {
            int count = 0;

            foreach (var dependency in dependsOn.EnumerateArray())
            {
                count++;
                
                if (!dependency.TryGetProperty("activity", out var dependencyActivity))
                {
                    throw new AssertFailedException($"Activity '{activityName}' has dependency without activity reference");
                }

                var dependencyName = dependencyActivity.GetString();
                if (!activityNames.Contains(dependencyName!))
                {
                    throw new AssertFailedException($"Activity '{activityName}' depends on non-existent activity '{dependencyName}'");
                }

                if (!dependency.TryGetProperty("dependencyConditions", out var conditions))
                {
                    throw new AssertFailedException($"Dependency in '{activityName}' must have dependencyConditions");
                }

                if (conditions.GetArrayLength() == 0)
                {
                    throw new AssertFailedException($"Dependency in '{activityName}' must have at least one condition");
                }
            }

            return count;
        }

        /// <summary>
        /// Builds a dependency map from activities.
        /// </summary>
        public static Dictionary<string, List<string>> BuildDependencyMap(JsonElement activities)
        {
            var dependencyMap = new Dictionary<string, List<string>>();

            foreach (var activity in activities.EnumerateArray())
            {
                var activityName = activity.GetProperty("name").GetString()!;
                dependencyMap[activityName] = [];

                if (activity.TryGetProperty("dependsOn", out var dependsOn))
                {
                    foreach (var dependency in dependsOn.EnumerateArray())
                    {
                        var dependencyName = dependency.GetProperty("activity").GetString()!;
                        dependencyMap[activityName].Add(dependencyName);
                    }
                }
            }

            return dependencyMap;
        }

        /// <summary>
        /// Builds both dependency map and activity list.
        /// </summary>
        public static (Dictionary<string, List<string>> dependencyMap, List<string> activityList) 
            BuildDependencyMapAndList(JsonElement activities)
        {
            var dependencyMap = new Dictionary<string, List<string>>();
            var activityList = new List<string>();

            foreach (var activity in activities.EnumerateArray())
            {
                var activityName = activity.GetProperty("name").GetString()!;
                activityList.Add(activityName);
                dependencyMap[activityName] = [];

                if (activity.TryGetProperty("dependsOn", out var dependsOn))
                {
                    foreach (var dependency in dependsOn.EnumerateArray())
                    {
                        var dependencyName = dependency.GetProperty("activity").GetString()!;
                        dependencyMap[activityName].Add(dependencyName);
                    }
                }
            }

            return (dependencyMap, activityList);
        }

        /// <summary>
        /// Checks if an activity has circular dependencies.
        /// </summary>
        public static bool HasCircularDependency(
            string activityName,
            Dictionary<string, List<string>> dependencyMap,
            HashSet<string> visited)
        {
            if (visited.Contains(activityName))
                return true;

            visited.Add(activityName);

            foreach (var dependency in dependencyMap[activityName])
            {
                if (HasCircularDependency(dependency, dependencyMap, visited))
                    return true;
            }

            visited.Remove(activityName);
            return false;
        }

        /// <summary>
        /// Determines topological order of activities based on dependencies.
        /// </summary>
        public static List<string> GetTopologicalOrder(
            Dictionary<string, List<string>> dependencyMap,
            List<string> activities)
        {
            var sorted = new List<string>();
            var visited = new HashSet<string>();

            void Visit(string activity)
            {
                if (visited.Contains(activity))
                    return;

                visited.Add(activity);

                if (dependencyMap.ContainsKey(activity))
                {
                    foreach (var dependency in dependencyMap[activity])
                    {
                        Visit(dependency);
                    }
                }

                sorted.Add(activity);
            }

            foreach (var activity in activities)
            {
                Visit(activity);
            }

            sorted.Reverse();
            return sorted;
        }
    }
}