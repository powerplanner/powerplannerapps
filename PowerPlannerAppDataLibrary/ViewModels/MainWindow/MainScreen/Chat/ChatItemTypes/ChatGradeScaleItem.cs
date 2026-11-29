using PowerPlannerSending;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatItemTypes
{
    internal class ChatGradeScaleItem
    {
        [Description("The start grade (inclusive). Typical range is 0 - 100. For example, this could be 90 for a 4.0 GPA scale item.")]
        public double StartGrade { get; set; }

        [Description("The GPA value for this grade scale item. For example, this could be 4.0 if the StartGrade is 90.")]
        public double Gpa { get; set; }

        public ChatGradeScaleItem(GradeScale gradeScale)
        {
            StartGrade = gradeScale.StartGrade;
            Gpa = gradeScale.GPA;
        }
    }
}
