using PowerPlannerAppDataLibrary.App;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.ViewItems;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatItemTypes;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools;
using PowerPlannerSending;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatDataTypes
{
    internal class AddOrEditTaskDataItem : AddOrEditTaskOrEventDataItem
    {
        public override TaskOrEventType Type => TaskOrEventType.Task;
    }

    internal class AddOrEditEventDataItem : AddOrEditTaskOrEventDataItem
    {
        public override TaskOrEventType Type => TaskOrEventType.Event;
    }

    internal abstract class AddOrEditTaskOrEventDataItem : BaseAddOrEditDataItem<DataItemMegaItem>
    {
        public abstract TaskOrEventType Type { get; }
        public override string DataTypeName => Type == TaskOrEventType.Event ? "event" : "task";

        private BaseAddOrEditItemProperty _dateProperty;
        private BaseAddOrEditItemProperty _taskDueTimeOptionProperty;
        private BaseAddOrEditItemProperty _eventTimeOptionProperty;
        private BaseAddOrEditItemProperty _timeProperty;
        private BaseAddOrEditItemProperty _endTimeProperty;

        protected override BaseAddOrEditItemProperty[] GetProperties()
        {
            _dateProperty = new Property<DateOnly>
            {
                Name = Type == TaskOrEventType.Event ? "date" : "dueDate",
                Description = Type == TaskOrEventType.Task ? "The due date of the task" : "The date of the event",
                WhenAdding = PropertyPresence.Required,
                WhenEditing = PropertyPresence.Optional,
                Apply = null // We'll set this later in CreateDataItem
            };

            if (Type == TaskOrEventType.Task)
            {
                _taskDueTimeOptionProperty = new Property<TaskDueTimeOption>
                {
                    Name = "dueTimeOption",
                    Description = "The due time option for the task. \"StartOfClass\" is the default option that should be used unless otherwise specified or already set.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = null // We'll set this later in CreateDataItem
                };

                _timeProperty = new Property<TimeOnly>
                {
                    Name = "customDueTime",
                    Description = "If the dueTimeOption is set to CustomTime, this specifies the custom due time in HH:MM format.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = null // We'll set this later in CreateDataItem
                };
            }
            else
            {
                _eventTimeOptionProperty = new Property<EventTimeOption>
                {
                    Name = "timeOption",
                    Description = "The time option for the event. \"DuringClass\" is the default option that should be used unless otherwise specified or already set.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = null // We'll set this later in CreateDataItem
                };

                _timeProperty = new Property<TimeOnly>
                {
                    Name = "customStartTime",
                    Description = "If the timeOption is set to CustomTime, this specifies the custom start time in HH:MM format.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = null // We'll set this later in CreateDataItem
                };

                _endTimeProperty = new Property<TimeOnly>
                {
                    Name = "customEndTime",
                    Description = "If the timeOption is set to CustomTime, this specifies the custom end time in HH:MM format.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = null // Irrelevant for nested properties
                };
            }

            BaseAddOrEditItemProperty[] props =
            [
                new Property<Guid>
                {
                    Name = "id",
                    Description = $"The ID of the {DataTypeName}.",
                    WhenAdding = PropertyPresence.NotPresent,
                    WhenEditing = PropertyPresence.Required,
                    RequireNonDefaultValueIfSet = true,
                    RequireExistingIdTypeIfSet = [PowerPlannerSending.ItemType.MegaItem],
                    Apply = (dataItem, value) =>
                    {
                        dataItem.Identifier = value;
                    }
                },

                new Property<Guid>
                {
                    Name = "classOrSemesterId",
                    Description = $"The ID of the parent the {DataTypeName} belongs to. Typically this is a class ID, but it can be a semester ID for \"no class\" {DataTypeName}s.",
                    WhenAdding = PropertyPresence.Required,
                    WhenEditing = PropertyPresence.Optional,
                    RequireNonDefaultValueIfSet = true,
                    RequireExistingIdTypeIfSet = [PowerPlannerSending.ItemType.Class, PowerPlannerSending.ItemType.Semester],
                    Apply = (dataItem, value) =>
                    {
                        if (ExistingItems.TryGetValue(value, out BaseDataItem upperItem))
                        {
                            dataItem.UpperIdentifier = value;

                            if (upperItem.ItemType == PowerPlannerSending.ItemType.Semester)
                            {
                                dataItem.MegaItemType = Type == TaskOrEventType.Task ? PowerPlannerSending.MegaItemType.Task : PowerPlannerSending.MegaItemType.Event;
                            }
                            else
                            {
                                dataItem.MegaItemType = Type == TaskOrEventType.Task ? PowerPlannerSending.MegaItemType.Homework : PowerPlannerSending.MegaItemType.Exam;
                            }
                        }
                        else
                        {
                            // This shouldn't ever hit, we should validate earlier, but just theoretically.
                            throw new InvalidOperationException("Couldn't find parent");
                        }
                    }
                },

                new Property<string>
                {
                    Name = "name",
                    Description = $"The name of the {DataTypeName}.",
                    WhenAdding = PropertyPresence.Required,
                    WhenEditing = PropertyPresence.Optional,
                    MaxLength = 200,
                    RequireNonEmptyStringIfSet = true,
                    RequireSingleLineIfSet = true,
                    Apply = (dataItem, value) =>
                    {
                        dataItem.Name = value;
                    }
                },

                _dateProperty,

                Type == TaskOrEventType.Task ? new Property<double>
                {
                    Name = "percentComplete",
                    Description = "The percent complete of the task, from 0 to 100. For example, 75 means 75% complete.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = (dataItem, value) =>
                    {
                        if (value < 0 || value > 100)
                        {
                            throw new ArgumentException("Percent complete must be between 0 and 100.");
                        }

                        dataItem.PercentComplete = value / 100;
                    }
                } : null,

                Type == TaskOrEventType.Task ? _taskDueTimeOptionProperty : _eventTimeOptionProperty,

                _timeProperty,
                
                _endTimeProperty,

                new Property<string>
                {
                    Name = "details", // Don't change the name of this, PopulateDetails depends on it
                    Description = $"Additional details about the {DataTypeName}.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    MaxLength = 4000,
                    Apply = null // We'll assign details/priority/checklist together at the end
                },
                new Property<PowerPlannerSending.Priority>
                {
                    Name = "priority", // Don't change the name of this, PopulateDetails depends on it
                    Description = $"The priority of the {DataTypeName}.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = null // We'll assign details/priority/checklist together at the end
                },
                new ObjectArrayProperty
                {
                    Name = "checklist", // Don't change the name of this, PopulateDetails depends on it
                    Description = $"The checklist for the {DataTypeName}.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    ItemProperties = new NestedObject
                    {
                        NestedProperties =
                        [
                            new Property<string>
                            {
                                Name = "text", // Don't change the name of this, PopulateDetails depends on it
                                Description = "The text of the checklist item.",
                                WhenAdding = PropertyPresence.Required,
                                WhenEditing = PropertyPresence.Required,
                                Apply = null // Irrelevant for nested properties
                            },
                            new Property<bool>
                            {
                                Name = "isComplete", // Don't change the name of this, PopulateDetails depends on it
                                Description = "Whether the checklist item is complete.",
                                WhenAdding = PropertyPresence.Required,
                                WhenEditing = PropertyPresence.Required,
                                Apply = null // Irrelevant for nested properties
                            }
                        ]
                    }
                },

                new Property<Guid>
                {
                    Name = "gradeWeightCategoryId",
                    Description = $"If set to a valid weight category from the {DataTypeName}'s class, this means the {DataTypeName} is a graded item and is part of that weight. Alternatively, this can be an \"Unassigned\" grade by specifying \"{PowerPlannerSending.BaseHomeworkExam.WEIGHT_CATEGORY_UNASSIGNED}\". Unassigned grades show up in a separate list on the class grades page. Or, this can be \"Excluded from grades\", by specifying \"{PowerPlannerSending.BaseHomeworkExam.WEIGHT_CATEGORY_EXCLUDED}\", which will prevent the item from showing up in the grades page completely. Default is \"{PowerPlannerSending.BaseHomeworkExam.WEIGHT_CATEGORY_UNASSIGNED}\".",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = (dataItem, value) =>
                    {
                        dataItem.WeightCategoryIdentifier = value;
                    }
                },

                new Property<double>
                {
                    Name = "gradeReceived",
                    Description = "The number of points received for the grade. To clear the grade received and make this a not-yet-graded item, set this to -50.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = (dataItem, value) =>
                    {
                        dataItem.GradeReceived = value;
                    }
                },

                new Property<double>
                {
                    Name = "gradeTotal",
                    Description = "The total number of points possible for the grade.",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = (dataItem, value) =>
                    {
                        dataItem.GradeTotal = value;
                    }
                },

                new Property<bool>
                {
                    Name = "gradeIsDropped",
                    Description = "Whether the grade is dropped (ignored from the overall grade calculation).",
                    WhenAdding = PropertyPresence.Optional,
                    WhenEditing = PropertyPresence.Optional,
                    Apply = (dataItem, value) =>
                    {
                        dataItem.IsDropped = value;
                    }
                }
            ];

            return props.Where(i => i != null).ToArray();
        }

        public override DataItemMegaItem CreateDataItem(AddOrEditMode mode)
        {
            var dataItem = base.CreateDataItem(mode);

            DataItemMegaItem existing = null;
            if (mode == AddOrEditMode.Edit)
            {
                existing = (DataItemMegaItem)ExistingItems[dataItem.Identifier];
            }

            PopulateDates(dataItem, mode, existing);
            PopulateDetails(dataItem, mode, existing);

            return dataItem;
        }

        private static DataItemMegaItem.TimeOptions ToDbTimeOption(TaskDueTimeOption taskTimeOption)
        {
            switch (taskTimeOption)
            {
                case TaskDueTimeOption.EndOfDay:
                    return DataItemMegaItem.TimeOptions.AllDay;
                case TaskDueTimeOption.BeforeClass:
                    return DataItemMegaItem.TimeOptions.BeforeClass;
                case TaskDueTimeOption.CustomTime:
                    return DataItemMegaItem.TimeOptions.Custom;
                case TaskDueTimeOption.DuringClass:
                    return DataItemMegaItem.TimeOptions.DuringClass;
                case TaskDueTimeOption.EndOfClass:
                    return DataItemMegaItem.TimeOptions.EndOfClass;
                default:
                    return DataItemMegaItem.TimeOptions.StartOfClass;
            }
        }

        private static DataItemMegaItem.TimeOptions ToDbTimeOption(EventTimeOption eventTimeOption)
        {
            switch (eventTimeOption)
            {
                case EventTimeOption.CustomTime:
                    return DataItemMegaItem.TimeOptions.Custom;
                case EventTimeOption.AllDay:
                    return DataItemMegaItem.TimeOptions.AllDay;
                default:
                    return DataItemMegaItem.TimeOptions.DuringClass;
            }
        }

        private void PopulateDates(DataItemMegaItem dataItem, AddOrEditMode mode, DataItemMegaItem existing)
        {
            // If we haven't set any of them, we don't need to do anything
            if (Type == TaskOrEventType.Task)
            {
                if (!_dateProperty.HasSetValue && !_taskDueTimeOptionProperty.HasSetValue && !_timeProperty.HasSetValue)
                {
                    return;
                }
            }
            else
            {
                if (!_dateProperty.HasSetValue && !_eventTimeOptionProperty.HasSetValue && !_timeProperty.HasSetValue && !_endTimeProperty.HasSetValue)
                {
                    return;
                }
            }

            if (Type == TaskOrEventType.Task)
            {
                DateOnly date = DateOnly.FromDateTime(DateTime.Today);
                TaskDueTimeOption dueTimeOption = TaskDueTimeOption.StartOfClass;
                TimeOnly? time = null;

                if (mode == AddOrEditMode.Edit)
                {
                    date = DateOnly.FromDateTime(existing.Date);
                    dueTimeOption = TaskDueDateAndTime.FromDbTimeOption(existing.TimeOption);
                    if (dueTimeOption == TaskDueTimeOption.CustomTime)
                    {
                        time = new TimeOnly(existing.Date.Hour, existing.Date.Minute);
                    }
                }

                if (_dateProperty.HasSetValue)
                {
                    date = (DateOnly)_dateProperty.GetValue();
                }

                if (_taskDueTimeOptionProperty.HasSetValue)
                {
                    dueTimeOption = (TaskDueTimeOption)_taskDueTimeOptionProperty.GetValue();
                }

                if (_timeProperty.HasSetValue)
                {
                    time = (TimeOnly)_timeProperty.GetValue();
                }

                dataItem.Date = DataItemMegaItem.ToDbDateTimeForTask(date, ToDbTimeOption(dueTimeOption), time);
            }

            else
            {
                DateOnly date = DateOnly.FromDateTime(DateTime.Today);
                EventTimeOption timeOption = EventTimeOption.DuringClass;
                TimeOnly? time = null;
                TimeOnly? endTime = null;

                if (mode == AddOrEditMode.Edit)
                {
                    date = DateOnly.FromDateTime(existing.Date);
                    timeOption = EventDateAndTime.FromDbTimeOption(existing.TimeOption);
                    if (timeOption == EventTimeOption.CustomTime)
                    {
                        time = new TimeOnly(existing.Date.Hour, existing.Date.Minute);
                        endTime = new TimeOnly(existing.EndTime.Hour, existing.EndTime.Minute);
                    }
                }

                if (_dateProperty.HasSetValue)
                {
                    date = (DateOnly)_dateProperty.GetValue();
                }

                if (_eventTimeOptionProperty.HasSetValue)
                {
                    timeOption = (EventTimeOption)_eventTimeOptionProperty.GetValue();
                }

                if (_timeProperty.HasSetValue)
                {
                    time = (TimeOnly)_timeProperty.GetValue();
                }

                if (_endTimeProperty.HasSetValue)
                {
                    endTime = (TimeOnly)_endTimeProperty.GetValue();
                }

                DataItemMegaItem.ToDbDateTimeForEvent(date, ToDbTimeOption(timeOption), time, endTime, out DateTime dbDate, out DateTime dbEndTime);
                dataItem.Date = dbDate;
                dataItem.EndTime = dbEndTime;
            }
        }

        private void PopulateDetails(DataItemMegaItem dataItem, AddOrEditMode mode, DataItemMegaItem existing)
        {
            var incomingDetailsProp = Properties.First(i => i.Name == "details");
            var incomingPriorityProp = Properties.First(i => i.Name == "priority");
            var incomingChecklistProp = Properties.First(i => i.Name == "checklist");

            // If we haven't set any of them, we don't need to do anything
            if (!incomingDetailsProp.HasSetValue && !incomingPriorityProp.HasSetValue && !incomingChecklistProp.HasSetValue)
            {
                return;
            }

            string details = "";
            PowerPlannerSending.Priority priority = PowerPlannerSending.Priority.Normal;
            ViewItemChecklistItem[] checklist = null;

            if (mode == AddOrEditMode.Edit)
            {
                ViewItemChecklistItem.ExtractChecklistFromDetails(existing.Details, out details, out checklist, out priority);
            }

            if (incomingDetailsProp.HasSetValue)
            {
                details = incomingDetailsProp.GetValue() as string;
            }
            if (incomingPriorityProp.HasSetValue)
            {
                priority = (PowerPlannerSending.Priority)incomingPriorityProp.GetValue();
            }
            if (incomingChecklistProp.HasSetValue)
            {
                NestedObject[] incoming = incomingChecklistProp.GetValue() as NestedObject[];
                if (incoming != null)
                {
                    List<ViewItemChecklistItem> populated = new List<ViewItemChecklistItem>();
                    foreach (var item in incoming)
                    {
                        populated.Add(new ViewItemChecklistItem
                        {
                            Name = item.GetValue("text") as string,
                            IsComplete = (bool)item.GetValue("isComplete")
                        });
                    }
                    checklist = populated.ToArray();
                }
            }

            dataItem.Details = ViewItemChecklistItem.ProduceDetailsWithChecklist(details, checklist, priority);
        }
    }
}
