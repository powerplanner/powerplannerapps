using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatViewModelState;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    public class NavigateToPageToolParameters
    {
        [JsonPropertyName("page")]
        [Description("The page to show.")]
        public required ChatPageType Page { get; set; }
    }

    internal class NavigateToPageTool : LocalTool<NavigateToPageToolParameters>
    {
        public override string Name => "show_page";
        public override string Description => "Shows the specified page in the app.";
        private MainScreenViewModel _mainScreenViewModel;

        public NavigateToPageTool(MainScreenViewModel mainScreenViewModel)
        {
            _mainScreenViewModel = mainScreenViewModel;
            DisplayName = "Navigate to page";
        }

        public override Task InvokeAsync(NavigateToPageToolParameters parameters)
        {
            switch (parameters.Page)
            {
                case ChatPageType.Agenda:
                    _mainScreenViewModel.SelectedItem = NavigationManager.MainMenuSelections.Agenda;
                    break;
                case ChatPageType.Calendar:
                    _mainScreenViewModel.SelectedItem = NavigationManager.MainMenuSelections.Calendar;
                    break;
                case ChatPageType.Classes:
                    _mainScreenViewModel.SelectedItem = NavigationManager.MainMenuSelections.Classes;
                    break;
                case ChatPageType.Schedule:
                    _mainScreenViewModel.SelectedItem = NavigationManager.MainMenuSelections.Schedule;
                    break;
                case ChatPageType.Settings:
                    _mainScreenViewModel.SelectedItem = NavigationManager.MainMenuSelections.Settings;
                    break;
                case ChatPageType.Years:
                    _mainScreenViewModel.OpenOrShowYears();
                    break;
                default:
                    throw new NotImplementedException($"The page type {parameters.Page} is not implemented.");
            }

            return Task.FromResult(true);
        }
    }
}
