using Microsoft.Azure.Management.DataFactory.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    /// <summary>
    /// Helper class for testing Azure Data Factory Data Flows using the official Microsoft framework.
    /// Provides methods to load, validate, and analyze data flow configurations using official ADF models.
    /// </summary>
    public static class DataFlowTestHelper
    {
        /// <summary>
        /// Loads a data flow from a JSON file using the official ADF model.
        /// </summary>
        public static DataFlowResource LoadDataFlowFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Data flow file not found: {filePath}");
            }

            var json = File.ReadAllText(filePath);
            var jsonObject = JObject.Parse(json);

            // Create DataFlowResource
            var dataFlowResource = new DataFlowResource();
           
            
            // Load the properties using LoadMappingDataFlow which properly handles the structure
            var mappingDataFlow = LoadMappingDataFlow(filePath);
            dataFlowResource.Properties = mappingDataFlow;

            return dataFlowResource;
        }

        /// <summary>
        /// Loads a data flow and returns it as a MappingDataFlow for detailed testing.
        /// </summary>
        public static MappingDataFlow LoadMappingDataFlow(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Data flow file not found: {filePath}");
            }

            try
            {
                var json = File.ReadAllText(filePath);
                var jsonObject = JObject.Parse(json);

                var propertiesToken = jsonObject["properties"];
                if (propertiesToken == null)
                {
                    throw new InvalidOperationException("Data flow has no properties");
                }

                var typeProperty = propertiesToken["type"]?.Value<string>();
                if (typeProperty != "MappingDataFlow")
                {
                    throw new InvalidOperationException(
                        $"Data flow is not a MappingDataFlow. Actual type: {typeProperty}");
                }

                // Get typeProperties which contains the actual data flow definition
                var typePropertiesToken = propertiesToken["typeProperties"];
                if (typePropertiesToken == null)
                {
                    throw new InvalidOperationException("Data flow has no typeProperties");
                }

                // Create safe serializer settings
                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                    MaxDepth = 64
                };

                var serializer = JsonSerializer.Create(settings);

                // Create MappingDataFlow and populate properties
                var mappingDataFlow = new MappingDataFlow
                {
                    Description = propertiesToken["description"]?.Value<string>()
                };

                // Deserialize annotations
                var annotationsToken = propertiesToken["annotations"];
                if (annotationsToken != null && annotationsToken.Type == JTokenType.Array)
                {
                    mappingDataFlow.Annotations = annotationsToken.ToObject<List<object>>(serializer);
                }

                // Deserialize folder
                var folderToken = propertiesToken["folder"];
                if (folderToken != null)
                {
                    mappingDataFlow.Folder = new DataFlowFolder
                    {
                        Name = folderToken["name"]?.Value<string>()
                    };
                }

                // Deserialize sources from typeProperties
                var sourcesToken = typePropertiesToken["sources"];
                if (sourcesToken != null && sourcesToken.Type == JTokenType.Array)
                {
                    var sources = new List<DataFlowSource>();
                    foreach (var sourceToken in sourcesToken)
                    {
                        var source = DeserializeDataFlowSource(sourceToken, serializer);
                        if (source != null)
                        {
                            sources.Add(source);
                        }
                    }
                    mappingDataFlow.Sources = sources;
                }

                // Deserialize sinks from typeProperties
                var sinksToken = typePropertiesToken["sinks"];
                if (sinksToken != null && sinksToken.Type == JTokenType.Array)
                {
                    var sinks = new List<DataFlowSink>();
                    foreach (var sinkToken in sinksToken)
                    {
                        var sink = DeserializeDataFlowSink(sinkToken, serializer);
                        if (sink != null)
                        {
                            sinks.Add(sink);
                        }
                    }
                    mappingDataFlow.Sinks = sinks;
                }

                // Deserialize transformations from typeProperties
                var transformationsToken = typePropertiesToken["transformations"];
                if (transformationsToken != null && transformationsToken.Type == JTokenType.Array)
                {
                    var transformations = new List<Transformation>();
                    foreach (var transformToken in transformationsToken)
                    {
                        var transform = DeserializeTransformation(transformToken, serializer);
                        if (transform != null)
                        {
                            transformations.Add(transform);
                        }
                    }
                    mappingDataFlow.Transformations = transformations;
                }

                // Get script and script lines
                var scriptToken = typePropertiesToken["script"];
                var scriptLinesToken = typePropertiesToken["scriptLines"];

                // First, try to get scriptLines (more commonly populated in ADF)
                if (scriptLinesToken != null && scriptLinesToken.Type == JTokenType.Array)
                {
                    mappingDataFlow.ScriptLines = scriptLinesToken.ToObject<List<string>>(serializer);

                    // Build the complete script from lines
                    if (mappingDataFlow.ScriptLines != null && mappingDataFlow.ScriptLines.Count > 0)
                    {
                        mappingDataFlow.Script = string.Join(Environment.NewLine, mappingDataFlow.ScriptLines);
                    }
                }

                // If script property exists and we don't have a script yet, use it
                if (scriptToken != null && string.IsNullOrWhiteSpace(mappingDataFlow.Script))
                {
                    var scriptValue = scriptToken.Value<string>();
                    if (!string.IsNullOrWhiteSpace(scriptValue))
                    {
                        mappingDataFlow.Script = scriptValue;
                    }
                }

                return mappingDataFlow;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to load MappingDataFlow from {filePath}: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Deserializes a DataFlowSource from JSON token.
        /// </summary>
        private static DataFlowSource? DeserializeDataFlowSource(JToken sourceToken, JsonSerializer serializer)
        {
            try
            {
                var source = new DataFlowSource
                {
                    Name = sourceToken["name"]?.Value<string>(),
                    Description = sourceToken["description"]?.Value<string>()
                };

                // Deserialize dataset reference
                var datasetToken = sourceToken["dataset"];
                if (datasetToken != null)
                {
                    source.Dataset = new DatasetReference
                    {
                        ReferenceName = datasetToken["referenceName"]?.Value<string>()
                        
                    };
                }

                // Deserialize schema linked service
                var schemaLinkedServiceToken = sourceToken["schemaLinkedService"];
                if (schemaLinkedServiceToken != null)
                {
                    source.SchemaLinkedService = new LinkedServiceReference
                    {
                        ReferenceName = schemaLinkedServiceToken["referenceName"]?.Value<string>()
                        
                    };
                }

                // Deserialize flowlet
                var flowletToken = sourceToken["flowlet"];
                if (flowletToken != null)
                {
                    source.Flowlet = new DataFlowReference
                    {
                        ReferenceName = flowletToken["referenceName"]?.Value<string>(),                       
                        DatasetParameters = flowletToken["datasetParameters"]?.ToObject<object>(serializer)
                    };
                }

                return source;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not deserialize source: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Deserializes a DataFlowSink from JSON token.
        /// </summary>
        private static DataFlowSink? DeserializeDataFlowSink(JToken sinkToken, JsonSerializer serializer)
        {
            try
            {
                var sink = new DataFlowSink
                {
                    Name = sinkToken["name"]?.Value<string>(),
                    Description = sinkToken["description"]?.Value<string>()
                };

                // Deserialize dataset reference
                var datasetToken = sinkToken["dataset"];
                if (datasetToken != null)
                {
                    sink.Dataset = new DatasetReference
                    {
                        ReferenceName = datasetToken["referenceName"]?.Value<string>()
                    };
                }

                // Deserialize schema linked service
                var schemaLinkedServiceToken = sinkToken["schemaLinkedService"];
                if (schemaLinkedServiceToken != null)
                {
                    sink.SchemaLinkedService = new LinkedServiceReference
                    {
                        ReferenceName = schemaLinkedServiceToken["referenceName"]?.Value<string>()
                    };
                }

                // Deserialize flowlet
                var flowletToken = sinkToken["flowlet"];
                if (flowletToken != null)
                {
                    sink.Flowlet = new DataFlowReference
                    {
                        ReferenceName = flowletToken["referenceName"]?.Value<string>(),
                        DatasetParameters = flowletToken["datasetParameters"]?.ToObject<object>(serializer)
                    };
                }

                // Deserialize rejected data linked service
                var rejectedDataLinkedServiceToken = sinkToken["rejectedDataLinkedService"];
                if (rejectedDataLinkedServiceToken != null)
                {
                    sink.RejectedDataLinkedService = new LinkedServiceReference
                    {
                        ReferenceName = rejectedDataLinkedServiceToken["referenceName"]?.Value<string>()
                    };
                }

                return sink;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not deserialize sink: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Deserializes a Transformation from JSON token.
        /// </summary>
        private static Transformation? DeserializeTransformation(JToken transformToken, JsonSerializer serializer)
        {
            try
            {
                var transformation = new Transformation
                {
                    Name = transformToken["name"]?.Value<string>(),
                    Description = transformToken["description"]?.Value<string>()
                };

                // Deserialize dataset
                var datasetToken = transformToken["dataset"];
                if (datasetToken != null)
                {
                    transformation.Dataset = new DatasetReference
                    {
                        ReferenceName = datasetToken["referenceName"]?.Value<string>()
                    };
                }

                // Deserialize linked service
                var linkedServiceToken = transformToken["linkedService"];
                if (linkedServiceToken != null)
                {
                    transformation.LinkedService = new LinkedServiceReference
                    {
                        ReferenceName = linkedServiceToken["referenceName"]?.Value<string>()
                    };
                }

                // Deserialize flowlet
                var flowletToken = transformToken["flowlet"];
                if (flowletToken != null)
                {
                    transformation.Flowlet = new DataFlowReference
                    {
                        ReferenceName = flowletToken["referenceName"]?.Value<string>(),
                        DatasetParameters = flowletToken["datasetParameters"]?.ToObject<object>(serializer)
                    };
                }

                return transformation;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not deserialize transformation: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Validates the basic structure and required properties of a data flow.
        /// </summary>
        public static DataFlowValidationResult ValidateDataFlowStructure(DataFlowResource dataFlow)
        {
            var result = new DataFlowValidationResult { IsValid = true };

            // Validate name
            if (string.IsNullOrWhiteSpace(dataFlow.Name))
            {
                result.IsValid = false;
                result.Errors.Add("Data flow must have a name");
            }

            // Validate properties
            if (dataFlow.Properties == null)
            {
                result.IsValid = false;
                result.Errors.Add("Data flow must have properties");
                return result;
            }

            // Type-specific validation
            if (dataFlow.Properties is MappingDataFlow mappingDataFlow)
            {
                ValidateMappingDataFlow(mappingDataFlow, result);
            }
            else if (dataFlow.Properties is Flowlet flowlet)
            {
                ValidateFlowlet(flowlet, result);
            }
            else
            {
                result.Warnings.Add($"Unexpected data flow type: {dataFlow.Properties.GetType().Name}");
            }

            return result;
        }

        /// <summary>
        /// Validates a MappingDataFlow configuration.
        /// </summary>
        private static void ValidateMappingDataFlow(MappingDataFlow dataFlow, DataFlowValidationResult result)
        {
            // Validate sources
            if (dataFlow.Sources == null || dataFlow.Sources.Count == 0)
            {
                result.Warnings.Add("Data flow has no sources defined");
            }
            else
            {
                result.SourceCount = dataFlow.Sources.Count;
                foreach (var source in dataFlow.Sources)
                {
                    if (string.IsNullOrWhiteSpace(source.Name))
                    {
                        result.Errors.Add("Source must have a name");
                        result.IsValid = false;
                    }
                }
            }

            // Validate sinks
            if (dataFlow.Sinks == null || dataFlow.Sinks.Count == 0)
            {
                result.Warnings.Add("Data flow has no sinks defined");
            }
            else
            {
                result.SinkCount = dataFlow.Sinks.Count;
                foreach (var sink in dataFlow.Sinks)
                {
                    if (string.IsNullOrWhiteSpace(sink.Name))
                    {
                        result.Errors.Add("Sink must have a name");
                        result.IsValid = false;
                    }
                }
            }

            // Validate transformations
            if (dataFlow.Transformations != null)
            {
                result.TransformationCount = dataFlow.Transformations.Count;
                ValidateTransformations(dataFlow.Transformations, result);
            }

            // Validate script
            if (string.IsNullOrWhiteSpace(dataFlow.Script))
            {
                result.Warnings.Add("Data flow has no script defined");
            }
            else
            {
                result.ScriptLength = dataFlow.Script.Length;
            }
        }

        /// <summary>
        /// Validates a Flowlet configuration.
        /// </summary>
        private static void ValidateFlowlet(Flowlet flowlet, DataFlowValidationResult result)
        {
            if (flowlet.Sources == null || flowlet.Sources.Count == 0)
            {
                result.Warnings.Add("Flowlet has no sources");
            }

            if (flowlet.Transformations != null)
            {
                result.TransformationCount = flowlet.Transformations.Count;
            }
        }

        /// <summary>
        /// Validates individual transformations.
        /// </summary>
        private static void ValidateTransformations(IList<Transformation> transformations, DataFlowValidationResult result)
        {
            foreach (var transformation in transformations)
            {
                if (string.IsNullOrWhiteSpace(transformation.Name))
                {
                    result.Errors.Add("Transformation must have a name");
                    result.IsValid = false;
                }

                // Track transformation types
                if (!result.TransformationTypes.ContainsKey(transformation.GetType().Name))
                {
                    result.TransformationTypes[transformation.GetType().Name] = 0;
                }
                result.TransformationTypes[transformation.GetType().Name]++;
            }
        }

        /// <summary>
        /// Extracts all source names from a data flow.
        /// </summary>
        public static List<string> GetSourceNames(MappingDataFlow dataFlow)
        {
            return dataFlow.Sources?
                .Where(s => !string.IsNullOrWhiteSpace(s.Name))
                .Select(s => s.Name)
                .ToList() ?? new List<string>();
        }

        /// <summary>
        /// Extracts all sink names from a data flow.
        /// </summary>
        public static List<string> GetSinkNames(MappingDataFlow dataFlow)
        {
            return dataFlow.Sinks?
                .Where(s => !string.IsNullOrWhiteSpace(s.Name))
                .Select(s => s.Name)
                .ToList() ?? new List<string>();
        }

        /// <summary>
        /// Extracts all transformation names from a data flow.
        /// </summary>
        public static List<string> GetTransformationNames(MappingDataFlow dataFlow)
        {
            return dataFlow.Transformations?
                .Where(t => !string.IsNullOrWhiteSpace(t.Name))
                .Select(t => t.Name)
                .ToList() ?? new List<string>();
        }

        /// <summary>
        /// Finds a specific transformation by name.
        /// </summary>
        public static Transformation? FindTransformation(MappingDataFlow dataFlow, string transformationName)
        {
            return dataFlow.Transformations?.FirstOrDefault(t =>
                string.Equals(t.Name, transformationName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Analyzes the data flow script for specific patterns.
        /// </summary>
        public static DataFlowScriptAnalysis AnalyzeScript(MappingDataFlow dataFlow)
        {
            var analysis = new DataFlowScriptAnalysis();

            if (string.IsNullOrWhiteSpace(dataFlow.Script))
            {
                return analysis;
            }

            analysis.ScriptLength = dataFlow.Script.Length;
            analysis.ScriptLineCount = dataFlow.ScriptLines?.Count ?? 0;

            var script = dataFlow.Script.ToLower();
            analysis.ContainsFilter = script.Contains("filter(");
            analysis.ContainsDerivedColumn = script.Contains("derive(");
            analysis.ContainsAggregate = script.Contains("aggregate(");
            analysis.ContainsJoin = script.Contains("join(");
            analysis.ContainsLookup = script.Contains("lookup(");
            analysis.ContainsSelect = script.Contains("select(");
            analysis.ContainsSort = script.Contains("sort(");
            analysis.ContainsUnion = script.Contains("union(");

            return analysis;
        }

        /// <summary>
        /// Validates dataset references in sources and sinks.
        /// </summary>
        public static List<string> ValidateDatasetReferences(MappingDataFlow dataFlow)
        {
            var errors = new List<string>();

            // Check sources
            if (dataFlow.Sources != null)
            {
                foreach (var source in dataFlow.Sources)
                {
                    if (source.Dataset == null)
                    {
                        errors.Add($"Source '{source.Name}' has no dataset reference");
                    }
                    else if (string.IsNullOrWhiteSpace(source.Dataset.ReferenceName))
                    {
                        errors.Add($"Source '{source.Name}' has invalid dataset reference");
                    }
                }
            }

            // Check sinks
            if (dataFlow.Sinks != null)
            {
                foreach (var sink in dataFlow.Sinks)
                {
                    if (sink.Dataset == null)
                    {
                        errors.Add($"Sink '{sink.Name}' has no dataset reference");
                    }
                    else if (string.IsNullOrWhiteSpace(sink.Dataset.ReferenceName))
                    {
                        errors.Add($"Sink '{sink.Name}' has invalid dataset reference");
                    }
                }
            }

            return errors;
        }
    }

    /// <summary>
    /// Result of data flow validation.
    /// </summary>
    public class DataFlowValidationResult
    {
        public bool IsValid { get; set; }
        public int SourceCount { get; set; }
        public int SinkCount { get; set; }
        public int TransformationCount { get; set; }
        public int ScriptLength { get; set; }
        public Dictionary<string, int> TransformationTypes { get; set; } = new();
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    /// <summary>
    /// Analysis result of data flow script.
    /// </summary>
    public class DataFlowScriptAnalysis
    {
        public int ScriptLength { get; set; }
        public int ScriptLineCount { get; set; }
        public bool ContainsFilter { get; set; }
        public bool ContainsDerivedColumn { get; set; }
        public bool ContainsAggregate { get; set; }
        public bool ContainsJoin { get; set; }
        public bool ContainsLookup { get; set; }
        public bool ContainsSelect { get; set; }
        public bool ContainsSort { get; set; }
        public bool ContainsUnion { get; set; }
    }
}