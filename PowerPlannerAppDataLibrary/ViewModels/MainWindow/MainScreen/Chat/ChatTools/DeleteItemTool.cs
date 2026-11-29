using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ToolsPortable;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal class DeleteItemToolParams
    {
        [Description("The ID of the item to delete.")]
        public required Guid Id { get; set; }
    }

    internal class DeleteItemToolResponse
    {
        [Description("Whether the deletion was successful.")]
        public bool Success { get; set; }

        [Description("An error message if the deletion was not successful.")]
        public string ErrorMessage { get; set; }
    }

    internal class DeleteItemTool : CreateOrUpdateOrDeleteItemTool<DeleteItemToolParams, DeleteItemToolResponse>
    {
        public override string Name => "delete_" + ItemTypeName;
        public required string ItemTypeName { get; init; }
        public required bool HasChildren { get; init; }
        public override string Description => $"Deletes the specified {ItemTypeName}{(HasChildren ? " and all of its descendants" : "")}.";

        public DeleteItemTool()
        {
            RequiresApproval = true;
            IsDeleteItems = true;
        }

        public override LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments)
        {
            return new DeleteItemToolCall(this, callId, arguments);
        }
    }

    internal class DeleteItemToolCall : LocalToolCallWithDataChanges<DeleteItemToolParams, DeleteItemToolResponse>
    {
        public override int NewIdsNeeded => 0;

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

        public DeleteItemToolCall(DeleteItemTool tool, string callId, IDictionary<string, object> args) : base(tool, callId, args)
        {
        }

        public override string Preprocess(DeleteItemToolParams args)
        {
            if (args.Id == Guid.Empty)
            {
                return "Error: The 'id' parameter must be a non-empty UUID.";
            }
            RequireExistingId(args.Id);
            _id = args.Id;
            return null;
        }

        protected override async Task<DeleteItemToolResponse> AddChangesAsync(DeleteItemToolParams args, DataChanges changes, Dictionary<Guid, BaseDataItem> existingItems, Stack<Guid> newGuids)
        {
            changes.DeleteItem(args.Id);
            return new DeleteItemToolResponse { Success = true };
        }
    }
}
