using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.ViewItems;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using ToolsPortable;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal class ConvertTaskAndEventParams
    {
        [Description("Required: The ID of the task or event to convert.")]
        public required Guid TaskOrEventId { get; set; }
    }

    internal class ConvertTaskAndEventTool : LocalStatefulTool<ConvertTaskAndEventParams, object>
    {
        public override string Name => $"convert_{SourceType.ToString().ToLower()}_{DestinationType.ToString().ToLower()}";

        public override string Description => $"Converts a {SourceType.ToString().ToLower()} to a {DestinationType.ToString().ToLower()}. The converted item will retain all of its existing properties, and will retain its existing ID.";

        public required TaskOrEventType DestinationType { get; set; }
        public TaskOrEventType SourceType => DestinationType == TaskOrEventType.Task ? TaskOrEventType.Event : TaskOrEventType.Task;

        public ConvertTaskAndEventTool()
        {
            RequiresApproval = true;
        }

        public override LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments)
        {
            return new ConvertTaskAndEventToolCall(this, callId, arguments)
            {
                DestinationType = DestinationType
            };
        }

        private class ConvertTaskAndEventToolCall : LocalToolCallWithDataChanges<ConvertTaskAndEventParams, object>
        {
            public override int NewIdsNeeded => 0;
            public required TaskOrEventType DestinationType { get; set; }
            public ConvertTaskAndEventToolCall(ConvertTaskAndEventTool tool, string callId, IDictionary<string, object> arguments) : base(tool, callId, arguments)
            {
            }
            private Guid _id;
            public override string GetDisplayName()
            {
                if (ExistingItems.TryGetValue(_id, out BaseDataItem item) && item is BaseDataItemWithName named && !string.IsNullOrWhiteSpace(named.Name))
                {
                    return ToolDefinition.DisplayName + ": " + StringTools.TrimLengthWithEllipses(named.Name, 20);
                }
                else
                {
                    return ToolDefinition.DisplayName + " (ID: " + _id + ")";
                }
            }

            public override string Preprocess(ConvertTaskAndEventParams args)
            {
                if (args.TaskOrEventId == Guid.Empty)
                {
                    return "Error: The 'taskOrEventId' parameter must be a non-empty UUID.";
                }
                RequireExistingId(args.TaskOrEventId);
                _id = args.TaskOrEventId;
                return null;
            }

            protected override async Task<object> AddChangesAsync(ConvertTaskAndEventParams args, DataChanges changes, Dictionary<Guid, BaseDataItem> existingItems, Stack<Guid> newGuids)
            {
                var existing = existingItems[args.TaskOrEventId] as DataItemMegaItem;
                if (existing == null)
                {
                    return "Error: The specified ID does not correspond to a task or event.";
                }

                var dataItem = new DataItemMegaItem
                {
                    Identifier = args.TaskOrEventId
                };

                switch (existing.MegaItemType)
                {
                    // For when parent is a semester...
                    case PowerPlannerSending.MegaItemType.Task:
                    case PowerPlannerSending.MegaItemType.Event:
                        dataItem.MegaItemType = DestinationType == TaskOrEventType.Task ? PowerPlannerSending.MegaItemType.Task : PowerPlannerSending.MegaItemType.Event;
                        break;

                    // For when parent is a class...
                    case PowerPlannerSending.MegaItemType.Homework:
                    case PowerPlannerSending.MegaItemType.Exam:
                        dataItem.MegaItemType = DestinationType == TaskOrEventType.Task ? PowerPlannerSending.MegaItemType.Homework : PowerPlannerSending.MegaItemType.Exam;
                        break;

                    // If it wasn't a task or event, we can't convert it.
                    default:
                        return "Error: The specified ID does not correspond to a task or event.";
                }

                changes.Add(dataItem, onlyEdit: true);
                return null;
            }
        }
    }
}
