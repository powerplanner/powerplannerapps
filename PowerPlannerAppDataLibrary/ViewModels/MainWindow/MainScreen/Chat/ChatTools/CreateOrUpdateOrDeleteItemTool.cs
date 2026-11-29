using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools
{
    internal abstract class CreateOrUpdateOrDeleteItemTool<T, R> : LocalStatefulTool<T, R>
    {
        public CreateOrUpdateOrDeleteItemTool()
        {
            RequiresApproval = true;
        }
    }
}
