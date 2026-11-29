using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using static PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatViewModelState;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal abstract class LocalTool<T, R> : LocalStatefulTool<T, R>
    {
        public abstract Task<R> InvokeWithResultAsync(T args);

        public virtual string ValidateArguments(T args)
        {
            return null;
        }

        private class StatelessLocalToolCall : LocalToolCall<T, R>
        {
            private Func<T, Task<R>> _execute;
            private Func<T, string> _validate;
            public StatelessLocalToolCall(LocalTool tool, string callId, IDictionary<string, object> args, Func<T, string> validate, Func<T, Task<R>> execute) : base(tool, callId, args)
            {
                _validate = validate;
                _execute = execute;
            }

            public override string Preprocess(T args)
            {
                return _validate.Invoke(args);
            }

            public override Task<R> ExecuteAsync(T args)
            {
                return _execute.Invoke(args);
            }
        }

        public override LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments)
        {
            return new StatelessLocalToolCall(this, callId, arguments, ValidateArguments, InvokeWithResultAsync);
        }
    }

    /// <summary>
    /// Remember to register the tool's parameter type in <see cref="LocalToolJsonContext"/>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    internal abstract class LocalTool<T> : LocalTool<T, object>
    {
        public override JsonElement? ReturnSchema => null;
        public abstract Task InvokeAsync(T parameters);

        public override async Task<object> InvokeWithResultAsync(T parameters)
        {
            await InvokeAsync(parameters);
            return null;
        }
    }

    internal abstract class LocalTool
    {
        public abstract string Name { get; }
        public string DisplayName { get; set; }
        public bool RequiresApproval { get; set; } = false;
        public bool IsDeleteItems { get; set; } = false;
        public abstract string Description { get; }
        public abstract JsonElement ParametersSchema { get; }
        public abstract JsonElement? ReturnSchema { get; }
        public abstract LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments);

        public override string ToString()
        {
            return Name;
        }

        public ChatTurnTool ToChatTurnTool()
        {
            return new ChatTurnTool
            {
                Name = Name,
                Description = Description,
                ParametersSchema = ParametersSchema,
                ReturnSchema = ReturnSchema
            };
        }

        public static JsonElement ConvertToolCallArgumentsToJsonElement(IDictionary<string, object> arguments)
        {
            var jsonElements = new Dictionary<string, JsonElement>(StringComparer.Ordinal);

            foreach (var arg in arguments)
            {
                if (arg.Value is JsonElement jsonElement)
                {
                    jsonElements[arg.Key] = jsonElement;
                }
                else
                {
                    throw new InvalidOperationException("Unknown argument type");
                }
            }

            var dictTypeInfo = LocalToolJsonContext.Default.DictionaryStringJsonElement;
            JsonElement argsElement = JsonSerializer.SerializeToElement(jsonElements, dictTypeInfo);
            return argsElement;
        }
    }
}
