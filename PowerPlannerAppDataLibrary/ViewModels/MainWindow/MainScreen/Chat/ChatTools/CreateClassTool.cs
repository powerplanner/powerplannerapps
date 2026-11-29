using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatDataTypes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal class CreateClassTool : CreateOrUpdateItemTool<AddOrEditClassDataItem>
    {
        public override string Description => "Creates a class, and returns the ID of the created class. Note that this also automatically creates a default \"All grades\" weight category under the class.";
        public MainScreenViewModel MainScreenViewModel { get; init; }

        public CreateClassTool(MainScreenViewModel mainScreenViewModel)
        {
            MainScreenViewModel = mainScreenViewModel;
        }

        public override LocalToolCall CreateLocalToolCall(string callId, IDictionary<string, object> arguments)
        {
            if (Mode != AddOrEditMode.Add)
            {
                throw new InvalidOperationException();
            }

            return new CreateClassToolCall(this, callId, arguments, AddOrEditMode.Add);
        }

        internal class CreateClassToolCall : CreateOrUpdateItemToolCall<AddOrEditClassDataItem>
        {
            private MainScreenViewModel _mainScreenViewModel;
            public CreateClassToolCall(CreateClassTool tool, string callId, IDictionary<string, object> args, AddOrEditMode mode) : base(tool, callId, args, mode)
            {
                _mainScreenViewModel = tool.MainScreenViewModel;
            }

            public override int NewIdsNeeded => 2; // Classes need both the class ID and the default weight category ID

            protected override async Task<Guid> AddChangesAsync(AddOrEditClassDataItem chatDataItem, DataChanges changes, Dictionary<Guid, BaseDataItem> existingItems, Stack<Guid> newGuids)
            {
                var classChanges = AccountDataStore.GenerateNewDefaultClass(
                    account: _mainScreenViewModel.CurrentAccount,
                    semesterId: Guid.Empty,
                    newClassId: newGuids.Pop(),
                    name: "",
                    rawColor: [0, 0, 0],
                    newWeightId: newGuids.Pop());

                var newClass = classChanges[0] as DataItemClass;

                // Actually populate the class with the properties
                chatDataItem.PopulateDataItem(newClass, Mode);

                foreach (var change in classChanges)
                {
                    changes.Add(change);
                }

                return newClass.Identifier;
            }
        }
    }
}
