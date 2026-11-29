using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.ViewItems;
using PowerPlannerAppDataLibrary.ViewItems.BaseViewItems;
using PowerPlannerAppDataLibrary.ViewItemsGroups;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal class DeleteGradeTool : DeleteItemTool
    {
        public override LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments)
        {
            return new DeleteGradeToolCall(this, callId, arguments);
        }

        private class DeleteGradeToolCall : DeleteItemToolCall
        {
            public DeleteGradeToolCall(DeleteGradeTool tool, string callId, IDictionary<string, object> args) : base(tool, callId, args) { }

            protected override async Task<DeleteItemToolResponse> AddChangesAsync(DeleteItemToolParams args, DataChanges changes, Dictionary<Guid, BaseDataItem> existingItems, Stack<Guid> newGuids)
            {
                // Existing is guaranteed to be initialized
                var existing = existingItems[args.Id];

                // If it's a grade
                if (existing is DataItemGrade)
                {
                    // We delete like normal
                    changes.DeleteItem(args.Id);
                }

                // If it's a task/event
                else
                {
                    // We don't delete, we just update the weight category identifier
                    changes.Add(new DataItemMegaItem
                    {
                        Identifier = args.Id,
                        WeightCategoryIdentifier = PowerPlannerSending.BaseHomeworkExam.WEIGHT_CATEGORY_EXCLUDED
                    }, onlyEdit: true);
                }

                return new DeleteItemToolResponse { Success = true };
            }
        }
    }
}
