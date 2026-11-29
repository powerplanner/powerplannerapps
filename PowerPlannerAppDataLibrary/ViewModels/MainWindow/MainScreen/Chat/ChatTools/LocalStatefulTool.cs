using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal abstract class LocalStatefulTool<T, R> : LocalTool
    {
        public override JsonElement ParametersSchema
        {
            get
            {
                var context = new LocalToolJsonContext(new JsonSerializerOptions()
                {
                    RespectNullableAnnotations = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                var options = context.Options;

                return AIJsonUtilities.CreateJsonSchema(typeof(T), serializerOptions: options);
            }
        }

        public override JsonElement? ReturnSchema
        {
            get
            {
                var context = new LocalToolJsonContext(new JsonSerializerOptions()
                {
                    RespectNullableAnnotations = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                var options = context.Options;

                return AIJsonUtilities.CreateJsonSchema(typeof(R), serializerOptions: options);
            }
        }
    }
}
