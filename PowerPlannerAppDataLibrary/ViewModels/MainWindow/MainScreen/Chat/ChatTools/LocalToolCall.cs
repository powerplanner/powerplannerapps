using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal abstract class LocalToolCall
    {
        public LocalTool ToolDefinition { get; init; }
        public string CallId { get; init; }
        // Validate is called first to validate input params and fail early. Return null if valid.
        public abstract string ValidateArguments();
        public abstract Task<object> ExecuteAsync();
        private IDictionary<string, object> _arguments;

        /// <summary>
        /// Gets a display name for the tool call, ideally includes a bit of metadata like the name of the item being deleted.
        /// </summary>
        /// <returns></returns>
        public virtual string GetDisplayName()
        {
            return ToolDefinition.DisplayName;
        }

        public virtual string GetDisplayDetails()
        {
            try
            {
                return PrettifyArguments(LocalTool.ConvertToolCallArgumentsToJsonElement(_arguments));
            }
            catch
            {
                return "Failed to display arguments";
            }
        }

        public LocalToolCall(LocalTool tool, string callId, IDictionary<string, object> arguments)
        {
            if (tool == null)
            {
                throw new ArgumentNullException(nameof(tool));
            }

            if (callId == null)
            {
                throw new ArgumentNullException(nameof(callId));
            }

            ToolDefinition = tool;
            CallId = callId;
            _arguments = arguments;
        }

        public override string ToString()
        {
            return ToolDefinition.Name + " " + CallId;
        }

        private string PrettifyArguments(JsonElement arguments)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    TypeInfoResolver = JsonArgumentsContext.Default
                };
                string formattedJson = JsonSerializer.Serialize(arguments, jsonTypeInfo: JsonArgumentsContext.Default.JsonElement);
                return formattedJson;
            }
            catch
            {
                return arguments.ToString();
            }
        }
    }

    [JsonSourceGenerationOptions(
        WriteIndented = true)]
    [JsonSerializable(typeof(JsonElement))]
    internal partial class JsonArgumentsContext : JsonSerializerContext
    {
    }

    internal abstract class LocalToolCall<T, R> : LocalToolCall
    {
        private T _args;
        private string _parseError;

        public LocalToolCall(LocalTool tool, string callId, IDictionary<string, object> args) : base(tool, callId, args)
        {
            try
            {
                JsonElement argsElement = LocalTool.ConvertToolCallArgumentsToJsonElement(args);

                var typeInfo = (JsonTypeInfo<T>)LocalToolJsonContext.Default.GetTypeInfo(typeof(T));
                var parsedParams = JsonSerializer.Deserialize(argsElement, typeInfo);
                _args = parsedParams;
            }
            catch (Exception ex)
            {
                _parseError = $"Error parsing input parameters: {ex.Message}";
            }
        }

        public override string ValidateArguments()
        {
            if (_parseError != null)
            {
                return _parseError;
            }
            else if (_args == null)
            {
                return "Error: Input parameters were null.";
            }
            else
            {
                return Preprocess(_args);
            }
        }

        public override async Task<object> ExecuteAsync()
        {
            var returnValue = await ExecuteAsync(_args);
            if (returnValue != null)
            {
                var returnTypeInfo = (JsonTypeInfo<R>)LocalToolJsonContext.Default.GetTypeInfo(typeof(R));
                return JsonSerializer.SerializeToElement(returnValue, returnTypeInfo);
            }
            else
            {
                return default;
            }
        }

        public abstract string Preprocess(T args);
        public abstract Task<R> ExecuteAsync(T args);
    }
}
