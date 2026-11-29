using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal abstract class LocalToolCallWithDataChanges<T, R> : LocalToolCall<T, R>, ILocalToolCallRequiringExistingIds, ILocalToolCallRequiringDataChanges
    {
        public HashSet<Guid> RequiredIds { get; set; } = [];
        public Dictionary<Guid, BaseDataItem> ExistingItems { get; private set; }
        private DataChanges _dataChanges;
        private Stack<Guid> _newGuids;
        public abstract int NewIdsNeeded { get; }

        public LocalToolCallWithDataChanges(LocalTool tool, string callId, IDictionary<string, object> args) : base(tool, callId, args) { }

        public void SetExistingItems(Dictionary<Guid, BaseDataItem> existingItems)
        {
            ExistingItems = existingItems;
        }

        public void SetDataChanges(DataChanges changes, Stack<Guid> newGuids)
        {
            _dataChanges = changes;
            _newGuids = newGuids;
        }

        protected void RequireExistingId(Guid id)
        {
            RequiredIds.Add(id);
        }

        public override async Task<object> ExecuteAsync()
        {
            if (ExistingItems == null)
            {
                throw new InvalidOperationException("Power Planner app error: SetExistingItems wasn't called. This is a bug with the tool itself, not a bug from the caller.");
            }
            if (_dataChanges == null || _newGuids == null)
            {
                throw new InvalidOperationException("Power Planner app error: SetDataChanges wasn't called. This is a bug with the tool itself, not a bug from the caller.");
            }

            foreach (var id in RequiredIds)
            {
                if (!ExistingItems.ContainsKey(id))
                {
                    return "Error: ID " + id + " was not found.";
                }
            }

            if (_newGuids.Count < NewIdsNeeded)
            {
                throw new InvalidOperationException("Power Planner app error: Not enough new IDs were produced. This is a bug with the tool itself, not a caller bug. Consider using fewer and more simple tool calls, but if the error persists, it's simply a bug in the tool.");
            }

            return await base.ExecuteAsync();
        }

        public override async Task<R> ExecuteAsync(T args)
        {
            var result = await AddChangesAsync(args, _dataChanges, ExistingItems, _newGuids);
            return result;
        }

        protected abstract Task<R> AddChangesAsync(T args, DataChanges changes, Dictionary<Guid, BaseDataItem> existingItems, Stack<Guid> newGuids);
    }

    internal interface ILocalToolCallRequiringDataChanges
    {
        void SetDataChanges(DataChanges dataChanges, Stack<Guid> newGuids);
        /// <summary>
        /// Gets the number of new IDs required.
        /// </summary>
        int NewIdsNeeded { get; }
    }

    internal interface ILocalToolCallRequiringExistingIds
    {
        HashSet<Guid> RequiredIds { get; }
        void SetExistingItems(Dictionary<Guid, BaseDataItem> existingItems);
    }
}
