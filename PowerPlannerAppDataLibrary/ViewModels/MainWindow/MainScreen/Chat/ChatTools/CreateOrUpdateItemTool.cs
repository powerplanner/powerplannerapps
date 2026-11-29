using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatDataTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    public enum AddOrEditMode
    {
        Add,
        Edit
    }

    internal class CreateOrUpdateItemTool<TChatDataItem> : LocalTool where TChatDataItem : BaseAddOrEditItem, new()
    {
        public AddOrEditMode Mode { get; set; }
        private TChatDataItem _dataTypeInstance = new();
        public string DataTypeName => _dataTypeInstance.DataTypeName;
        public override string Name => Mode == AddOrEditMode.Add ? $"create_{DataTypeName}" : $"update_{DataTypeName}";
        public override string Description => Mode == AddOrEditMode.Add ? $"Creates a {DataTypeName}." : $"Updates an existing {DataTypeName}. Provide the ID of the {DataTypeName} you want to update, and set the properties you want to update. Unset properties will retain their current value.";

        public CreateOrUpdateItemTool()
        {
            RequiresApproval = true;
        }

        private JsonElement? _parametersSchema;
        public override JsonElement ParametersSchema
        {
            get
            {
                if (_parametersSchema == null)
                {
                    JsonObject schema = _dataTypeInstance.GenerateObjectSchema(Mode);

                    _parametersSchema = JsonDocument.Parse(schema.ToJsonString()).RootElement;
                }

                return _parametersSchema.Value;
            }
        }

        private static JsonElement? _addReturnSchema;
        public override JsonElement? ReturnSchema
        {
            get
            {
                if (Mode == AddOrEditMode.Edit)
                {
                    return null;
                }

                if (_addReturnSchema == null)
                {
                    JsonObject schema = new()
                    {
                        ["type"] = "string",
                        ["format"] = "uuid",
                        ["description"] = "The ID of the newly added item."
                    };

                    _addReturnSchema = JsonDocument.Parse(schema.ToJsonString()).RootElement;
                }

                return _addReturnSchema;
            }
        }

        public override LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments)
        {
            return new CreateOrUpdateItemToolCall<TChatDataItem>(this, callId, arguments, Mode);
        }
    }

    internal class CreateOrUpdateItemToolCall<TChatDataItem> : LocalToolCall, ILocalToolCallRequiringExistingIds, ILocalToolCallRequiringDataChanges
        where TChatDataItem : BaseAddOrEditItem, new()
    {
        public AddOrEditMode Mode { get; init; }
        public virtual int NewIdsNeeded => Mode == AddOrEditMode.Add ? 1 : 0;

        public HashSet<Guid> RequiredIds { get; } = [];

        private TChatDataItem _chatDataItem;
        private IDictionary<string, object> _args;
        public Dictionary<Guid, BaseDataItem> ExistingItems { get; private set; }

        public CreateOrUpdateItemToolCall(CreateOrUpdateItemTool<TChatDataItem> tool, string callId, IDictionary<string, object> args, AddOrEditMode mode) : base(tool, callId, args)
        {
            Mode = mode;
            _chatDataItem = new();
            _args = args;
        }

        public override string ValidateArguments()
        {
            try
            {
                // Parse and validate the item
                _chatDataItem.SetPropertiesAndValidateHasRequiredProperties(_args, Mode);

                // Add required existing IDs
                foreach (var (id, expectedTypes) in GetRequiredExistingIdTypes())
                {
                    RequireExistingId(id);
                }

                return null;
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        public void SetExistingItems(Dictionary<Guid, BaseDataItem> existingItems)
        {
            ExistingItems = existingItems;
        }

        protected void RequireExistingId(Guid id)
        {
            RequiredIds.Add(id);
        }

        private DataChanges _dataChanges;
        private Stack<Guid> _newIds;
        public void SetDataChanges(DataChanges dataChanges, Stack<Guid> newGuids)
        {
            _dataChanges = dataChanges;
            _newIds = newGuids;
        }

        public override async Task<object> ExecuteAsync()
        {
            if (ExistingItems == null)
            {
                return "Power Planner app error: SetExistingItems wasn't called. This is a bug with the tool itself, not a bug from the caller.";
            }
            if (_dataChanges == null || _newIds == null)
            {
                return "Power Planner app error: SetDataChanges wasn't called. This is a bug with the tool itself, not a bug from the caller.";
            }

            foreach (var id in RequiredIds)
            {
                if (!ExistingItems.ContainsKey(id))
                {
                    return "Error: ID " + id + " must first exist in the app.";
                }
            }

            if (_newIds.Count < NewIdsNeeded)
            {
                return "Power Planner app error: Not enough new IDs were produced. This is a bug with the tool itself, not a caller bug. Consider using fewer and more simple tool calls, but if the error persists, it's simply a bug in the tool.";
            }

            // Ensure the required existing item types are correct types
            foreach (var (id, expectedTypes) in GetRequiredExistingIdTypes())
            {
                if (ExistingItems.TryGetValue(id, out BaseDataItem existingItem))
                {
                    if (!expectedTypes.Contains(existingItem.ItemType))
                    {
                        return "Error: ID " + id + " existed, but was the incorrect type. Make sure you're specifying the correct IDs.";
                    }
                }
                else
                {
                    return "Error: ID " + id + " must first exist in the app.";
                }
            }

            // Give the existing items to the add/edit data item so it can be used while creating the data item changes
            _chatDataItem.ExistingItems = ExistingItems;

            try
            {
                Guid newIdIfCreating = await AddChangesAsync(_chatDataItem, _dataChanges, ExistingItems, _newIds);
                return newIdIfCreating;
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        private IEnumerable<Tuple<Guid, PowerPlannerSending.ItemType[]>> GetRequiredExistingIdTypes()
        {
            foreach (var p in _chatDataItem.Properties)
            {
                var presence = Mode == AddOrEditMode.Add ? p.WhenAdding : p.WhenEditing;

                if (presence != PropertyPresence.NotPresent && p.RequireExistingIdTypeIfSet != null && p.HasSetValue)
                {
                    var val = p.GetValue();
                    if (val is Guid id)
                    {
                        yield return new(id, p.RequireExistingIdTypeIfSet);
                    }
                }
            }
        }

        protected virtual Task<Guid> AddChangesAsync(TChatDataItem chatDataItem, DataChanges changes, Dictionary<Guid, BaseDataItem> existingItems, Stack<Guid> newGuids)
        {
            Guid createdId = Guid.Empty;
            var dataItem = chatDataItem.CreateDataItem(Mode);

            if (Mode == AddOrEditMode.Add)
            {
                createdId = newGuids.Pop();
                dataItem.Identifier = createdId;
            }

            changes.Add(dataItem, onlyEdit: Mode == AddOrEditMode.Edit);
            return Task.FromResult(createdId);
        }
    }
}
