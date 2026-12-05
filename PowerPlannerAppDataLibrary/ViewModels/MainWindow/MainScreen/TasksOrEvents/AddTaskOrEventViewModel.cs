using BareMvvm.Core.ViewModels;
using StorageEverywhere;
using PowerPlannerAppDataLibrary.App;
using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.Extensions;
using PowerPlannerAppDataLibrary.ViewItems;
using PowerPlannerAppDataLibrary.ViewItems.BaseViewItems;
using PowerPlannerAppDataLibrary.ViewModels.Controls;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.ImageAttachments;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ToolsPortable;
using Vx.Views;
using System.Drawing;
using Vx;
using PowerPlannerAppDataLibrary.Helpers;
using PowerPlannerAppDataLibrary.Views;
using PowerPlannerAppDataLibrary.Components.ImageAttachments;
using BareMvvm.Core;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.TasksOrEvents
{
    public partial class AddTaskOrEventViewModel : PopupComponentViewModel
    {
        public IList<ViewItemClass> Classes { get; private set; }

        public enum OperationState { Adding, Editing }

        public OperationState State { get; private set; }

        protected override bool InitialAllowLightDismissValue => false;

        protected override View Render()
        {
            List<View> views = new List<View>()
            {
                new TextBox(Name)
                {
                    Header = R.S("EditTaskOrEventPage_TextBoxName.Header"),
                    AutoFocus = State == OperationState.Adding,
                    OnSubmit = Save
                }
            };

            views.AddRange(ControlGroup(

                    IsDatePickerVisible ? new DatePicker
                    {
                        Header = R.S("EditTaskOrEventPage_DatePickerDate.Header"),
                        Value = VxValue.Create<DateTime?>(Date, v => Date = v.GetValueOrDefault(Date))
                    } : null,

                    IsClassPickerVisible ? new ComboBox
                    {
                        Header = R.S("EditTaskOrEventPage_ComboBoxClasses.Header"),
                        Items = Classes,
                        SelectedItem = VxValue.Create<object>(Class, v => Class = v as ViewItemClass),
                        ItemTemplate = c => new LinearLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Children =
                            {
                                new Border
                                {
                                    Width = 16,
                                    Height = 16,
                                    CornerRadius = 8,
                                    BackgroundColor = (c as ViewItemClass).Color.ToColor(),
                                    BorderColor = Theme.Current.ForegroundColor,
                                    BorderThickness = new Thickness(1),
                                    VerticalAlignment = VerticalAlignment.Center
                                },

                                new TextBlock
                                {
                                    Text = (c as ViewItemClass).Name,
                                    WrapText = false,
                                    Margin = new Thickness(10, 0, 0, 0),
                                    VerticalAlignment = VerticalAlignment.Center
                                }
                            }
                        }
                    } : null

                ));

            views.AddRange(ControlGroup(

                    IsWeightCategoryPickerVisible ? new ComboBox
                    {
                        Header = R.S("EditTaskOrEventPage_ComboBoxWeightCategory.Header"),
                        Items = WeightCategories,
                        SelectedItem = VxValue.Create<object>(SelectedWeightCategory, v => SelectedWeightCategory = v as ViewItemWeightCategory)
                    } : null,

                    new ComboBox
                    {
                        Header = R.S("String_Time"),
                        Items = TimeOptions,
                        SelectedItem = VxValue.Create<object>(SelectedTimeOption, v => SelectedTimeOption = v as string)
                    }

                ));

            if (IsStartTimePickerVisible)
            {
                views.AddRange(ControlGroup(new TimePicker
                {
                    Header = GetStartTimeText(),
                    Margin = new Thickness(0, 18, 0, 0),
                    Value = VxValue.Create(StartTime, v => StartTime = v)
                }, IsEndTimePickerVisible ? new EndTimePicker
                {
                    Header = R.S("String_EndTime"),
                    Margin = new Thickness(0, 12, 0, 0),
                    Value = VxValue.Create(EndTime, v => EndTime = v),
                    StartTime = StartTime
                } : null));
            }

            if (IsInDifferentTimeZone)
            {
                views.Add(new TextBlock
                {
                    Text = R.S("DifferentTimeZoneWarning.Text"),
                    FontSize = Theme.Current.CaptionFontSize,
                    TextColor = Color.Red,
                    Margin = new Thickness(0, 6, 0, 6)
                });
            }

            views.Add(new MultilineTextBox
            {
                Header = R.S("EditTaskOrEventPage_TextBoxDetails.Header"),
                Height = 180, // For now we're just going to leave height as fixed height, haven't implemented dynamic height in iOS
                Text = VxValue.Create(Details, v => Details = v),
                Margin = new Thickness(0, 18, 0, 0)
            });

            if (_checklist.Value.Length == 0)
            {
                views.Add(new TextButton
                {
                    Text = R.S("String_AddChecklist"),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 6, 0, 0),
                    Click = () =>
                    {
                        _checklistItemToFocus = new ViewItemChecklistItem();
                        _checklist.Value = new ViewItemChecklistItem[]
                        {
                            _checklistItemToFocus
                        };
                    }
                });
            }

            if (_checklist.Value.Length > 0)
            {
                for (int i = 0; i < _checklist.Value.Length; i++)
                {
                    var item = _checklist.Value[i];
                    views.Add(new LinearLayout
                    {
                        // Unique ID so that adding new will auto-focus the new text box
                        Id = "ChecklistItem" + item.GetHashCode(),
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, i == 0 ? 12 : 2, 0, 0),
                        Children =
                        {
                            new CheckBox
                            {
                                IsChecked = VxValue.Create(item.IsComplete, v => { item.IsComplete = v; MarkDirty(); })
                            },

                            new TextBox
                            {
                                PlaceholderText = "Item " + (i + 1),
                                AutoFocus = _checklistItemToFocus == item,
                                Text = VxValue.Create(item.Name, v => { item.Name = v; MarkDirty(); }),
                                OnSubmit = () =>
                                {
                                    int index = _checklist.Value.IndexOf(item);
                                    var newItem = new ViewItemChecklistItem();
                                    _checklistItemToFocus = newItem;
                                    _checklist.Value = _checklist.Value.Take(index + 1)
                                        .Append(newItem)
                                        .Concat(_checklist.Value.Skip(index + 1))
                                        .ToArray();
                                }
                            }.LinearLayoutWeight(1),

                            new TransparentContentButton
                            {
                                AltText = PowerPlannerResources.GetMenuItemDelete(),
                                Content = new FontIcon
                                {
                                    Glyph = MaterialDesign.MaterialDesignIcons.Close,
                                    FontSize = 20,
                                    Color = System.Drawing.Color.Red,
                                    Margin = new Thickness(6)
                                },
                                Click = () => { _checklist.Value = _checklist.Value.Except(new[] { item }).ToArray(); }
                            }
                        }
                    });
                }

                views.Add(new TextButton
                {
                    Text = R.S("String_AddChecklistItem"),
                    Margin = new Thickness(0, 6, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Click = () =>
                    {
                        _checklistItemToFocus = new ViewItemChecklistItem();
                        _checklist.Value = _checklist.Value.Append(_checklistItemToFocus).ToArray();
                    }
                });
            }

            if (IsRepeatsVisible)
            {
                views.Add(new CheckBox
                {
                    Text = R.S("RepeatingEntry_CheckBoxRepeats.Content"),
                    Margin = new Thickness(0, 18, 0, 0),
                    IsChecked = VxValue.Create(Repeats, v => Repeats = v)
                });

                if (Repeats)
                {
                    views.Add(new Border
                    {
                        BackgroundColor = Theme.Current.PopupPageBackgroundAltColor,
                        Padding = new Thickness(12),
                        Margin = new Thickness(0, 18, 0, 0),
                        Content = new LinearLayout
                        {
                            Children =
                            {
                                ShowRepeatingPremiumTrial ? new TextBlock
                                {
                                    Text = R.S("RepeatingEntry_TextBlockTryForFree.Text"),
                                    TextColor = Color.Red,
                                    FontWeight = FontWeights.Bold,
                                    Margin = new Thickness(0, 0, 0, 18)
                                } : null,

                                ShowRepeatingMustUpgradeToPremium ? new TextBlock
                                {
                                    Text = R.S("RepeatingEntry_TextBlockMustUpgrade.Text"),
                                    TextColor = Color.Red,
                                    FontWeight = FontWeights.Bold
                                } : null,

                                ShowRepeatingMustUpgradeToPremium ? new AccentButton
                                {
                                    Text = R.S("Settings_UpgradeToPremium_ButtonUpgrade.Content"),
                                    Click = UpgradeToPremiumForRepeating,
                                    Margin = new Thickness(0, 18, 0, 0)
                                } : null,

                                new RecurrenceControlComponent
                                {
                                    ViewModel = RecurrenceControlViewModel
                                },

                                new TextBlock
                                {
                                    Text = R.S("RepeatingEntry_TextBlockNoteCannotBulkEdit.Text"),
                                    TextColor = Theme.Current.SubtleForegroundColor,
                                    FontSize = Theme.Current.CaptionFontSize,
                                    Margin = new Thickness(0, 18, 0, 0)
                                }
                            }
                        }
                    });
                }
            }

            views.Add(new ComboBox
            {
                Header = R.S("Priority_Header"),
                Items = _priorities,
                SelectedItem = VxValue.Create<object>(_priority.Value, v => _priority.Value = v as ViewPriority),
                Margin = new Thickness(0, 18, 0, 0)
            });

            views.Add(new TextBlock
            {
                Text = R.S("String_ImageAttachments"),
                WrapText = false,
                Margin = new Thickness(0, 18, 0, 0)
            });

            views.Add(new EditImagesComponent
            {
                ImageAttachments = ImageAttachments,
                RequestAddImage = () => _ = AddNewImageAttachmentAsync(),
                Margin = new Thickness(0, 6, 0, 0),
                Opacity = IsAddingNewImages ? 0.5f : 1
            });

            return RenderGenericPopupContent(views.ToArray());
        }

        private partial class RecurrenceControlComponent : VxComponent
        {
            public RecurrenceControlViewModel ViewModel { get; set; }

            protected override void RegisterPropertySubscriptions()
            {
                base.RegisterPropertySubscriptions();
                Subscribe(ViewModel);
            }

            protected override View Render()
            {
                LinearLayout dayCheckBoxes = null;

                if (ViewModel.AreDayCheckBoxesVisible)
                {
                    dayCheckBoxes = new LinearLayout
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 12, 0, 0)
                    };

                    var leftSide = new LinearLayout
                    {
                        Margin = new Thickness(0, 0, 6, 0)
                    };

                    foreach (var left in ViewModel.DayCheckBoxesLeftSide)
                    {
                        leftSide.Children.Add(new CheckBox
                        {
                            Text = left.DisplayName,
                            IsChecked = VxValue.Create(left.IsChecked, v =>
                            {
                                left.IsChecked = v;
                                MarkDirty();
                            })
                        });
                    }

                    dayCheckBoxes.Children.Add(leftSide.LinearLayoutWeight(1));

                    var rightSide = new LinearLayout
                    {
                        Margin = new Thickness(6, 0, 0, 0),
                        AllowOverflowAndClip = true, // On iOS, helps ensure it gets displayed at the top
                    };

                    foreach (var right in ViewModel.DayCheckBoxesRightSide)
                    {
                        rightSide.Children.Add(new CheckBox
                        {
                            Text = right.DisplayName,
                            IsChecked = VxValue.Create(right.IsChecked, v =>
                            {
                                right.IsChecked = v;
                                MarkDirty();
                            })
                        });
                    }

                    dayCheckBoxes.Children.Add(rightSide.LinearLayoutWeight(1));
                }

                return new LinearLayout
                {
                    Children =
                    {
                        new LinearLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Children =
                            {
                                new TextBlock
                                {
                                    Text = R.S("RepeatingEntry_TextBlockRepeatEvery.Text"),
                                    VerticalAlignment = VerticalAlignment.Center,
                                    WrapText = false
                                },

                                new NumberTextBox
                                {
                                    Number = VxValue.Create<double?>(ViewModel.RepeatIntervalAsNumber, v => ViewModel.RepeatIntervalAsNumber = v != null ? (uint)v : 0),
                                    Margin = new Thickness(6, 0, 6, 0)
                                },

                                new ComboBox
                                {
                                    Items = ViewModel.RepeatOptionsAsStrings,
                                    SelectedItem = VxValue.Create<object>(ViewModel.SelectedRepeatOptionAsString, v => ViewModel.SelectedRepeatOptionAsString = v as string)
                                }
                            }
                        },

                        ViewModel.AreDayCheckBoxesVisible ? new TextBlock
                        {
                            Text = R.S("RepeatingEntry_TextBlockRepeatOn.Text"),
                            Margin = new Thickness(0, 18, 0, 0)
                        } : null,

                        dayCheckBoxes,

                        new TextBlock
                        {
                            Text = R.S("RepeatingEntry_TextBlockEnds.Text"),
                            Margin = new Thickness(0, 18, 0, 0)
                        },

                        new LinearLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Margin = new Thickness(0, 6, 0, 0),
                            Children =
                            {
                                new CheckBox
                                {
                                    Text = R.S("RepeatingEntry_RadioButtonEndsOn.Content"),
                                    IsChecked = VxValue.Create(ViewModel.IsEndDateChecked, v =>
                                    {
                                        ViewModel.IsEndDateChecked = v;
                                    }),
                                    VerticalAlignment = VerticalAlignment.Center
                                },

                                new DatePicker
                                {
                                    IsEnabled = ViewModel.IsEndDateChecked,
                                    Value = VxValue.Create<DateTime?>(ViewModel.EndDate, v => ViewModel.EndDate = v.GetValueOrDefault(ViewModel.EndDate)),
                                    Margin = new Thickness(12, 0, 0, 0)
                                }
                            }
                        },

                        new LinearLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Margin = new Thickness(0, 12, 0, 0),
                            Children =
                            {
                                new CheckBox
                                {
                                    Text = R.S("RepeatingEntry_RadioButtonEndsAfter.Content"),
                                    IsChecked = VxValue.Create(ViewModel.IsEndOccurrencesChecked, v =>
                                    {
                                        ViewModel.IsEndOccurrencesChecked = v;
                                    }),
                                    VerticalAlignment = VerticalAlignment.Center
                                },

                                new NumberTextBox
                                {
                                    IsEnabled = ViewModel.IsEndOccurrencesChecked,
                                    Number = VxValue.Create<double?>(ViewModel.EndOccurencesAsNumber, v => ViewModel.EndOccurencesAsNumber = v != null ? (uint)v : 0),
                                    Margin = new Thickness(12, 0, 0, 0)
                                },

                                new TextBlock
                                {
                                    Text = R.S("RepeatingEntry_TextBlockOccurrences.Text"),
                                    VerticalAlignment = VerticalAlignment.Center,
                                    Margin = new Thickness(6, 0, 0, 0),
                                    WrapText = false
                                }
                            }
                        }
                    }
                };
            }
        }

        private IEnumerable<View> ControlGroup(View control1, View control2)
        {
            if (control1 != null && control2 != null)
            {
                control1.Margin = new Thickness(0, 0, 9, 0);
                control2.Margin = new Thickness(9, 0, 0, 0);

                yield return new LinearLayout
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 18, 0, 0),
                    Children =
                    {
                        control1.LinearLayoutWeight(1),
                        control2.LinearLayoutWeight(1)
                    }
                };
            }

            else
            {
                if (control1 != null)
                {
                    control1.Margin = new Thickness(0, 18, 0, 0);
                    yield return control1;
                }
                else if (control2 != null)
                {
                    control2.Margin = new Thickness(0, 18, 0, 0);
                    yield return control2;
                }
            }
        }

        private string GetStartTimeText()
        {
            switch (Type)
            {
                case PowerPlannerAppDataLibrary.ViewItems.TaskOrEventType.Event:
                    return R.S("String_StartTime");

                default:
                    return R.S("String_DueTime");
            }
        }

        private TaskOrEventType _type;
        public TaskOrEventType Type
        {
            get { return _type; }
            private set
            {
                if (value == TaskOrEventType.Task)
                {
                    TimeOption_BeforeClass = R.S("TimeOption_BeforeClass");
                    TimeOption_StartOfClass = R.S("TimeOption_StartOfClass");
                    TimeOption_DuringClass = R.S("TimeOption_DuringClass");
                    TimeOption_EndOfClass = R.S("TimeOption_EndOfClass");
                    TimeOption_AllDay = R.S("TimeOption_EndOfDay");
                    TimeOption_Custom = R.S("TimeOption_CustomDueTime");
                }
                else
                {
                    TimeOption_DuringClass = R.S("TimeOption_DuringClass");
                    TimeOption_AllDay = R.S("TimeOption_AllDay");
                    TimeOption_Custom = R.S("TimeOption_CustomTime");
                }

                _type = value;
            }
        }

        public override string GetPageName()
        {
            if (State == OperationState.Adding)
            {
                if (Type == TaskOrEventType.Task)
                {
                    return "AddTaskView";
                }
                else
                {
                    return "AddEventView";
                }
            }
            else
            {
                if (Type == TaskOrEventType.Task)
                {
                    return "EditTaskView";
                }
                else
                {
                    return "EditEventView";
                }
            }
        }

        public string TimeOption_AllDay;
        public string TimeOption_BeforeClass;
        public string TimeOption_StartOfClass;
        public string TimeOption_EndOfClass;
        public string TimeOption_DuringClass;
        public string TimeOption_Custom;

        public class AddParameter
        {
            public ViewItemSemester Semester { get; set; }

            public TaskOrEventType Type { get; set; }

            public DateTime? DueDate { get; set; }

            public IList<ViewItemClass> Classes { get; set; }

            /// <summary>
            /// Can be null
            /// </summary>
            public ViewItemClass SelectedClass { get; set; }

            public bool HideClassPicker { get; set; }

            public bool HideDatePicker { get; set; }
        }

        public class EditParameter
        {
            public ViewItemTaskOrEvent Item { get; set; }
        }
        
        public class CloneParameter
        {
            public IList<ViewItemClass> Classes { get; set; }
            public ViewItemTaskOrEvent Item { get; set; }
        }

        public AccountDataItem Account { get; private set; }

        public AddParameter AddParams { get; private set; }
        public EditParameter EditParams { get; private set; }
        public CloneParameter CloneParams { get; private set; }

        public bool IsInDifferentTimeZone { get; private set; }

        private AddTaskOrEventViewModel(BaseViewModel parent, string title) : base(parent)
        {
            base.Title = title;
            
            base.PrimaryCommand = PopupCommand.Save(Save);
            UseCancelForBack();
        }

        public static AddTaskOrEventViewModel CreateForAdd(BaseViewModel parent, AddParameter addParams)
        {
            AccountDataItem account = parent.FindAncestor<MainWindowViewModel>()?.CurrentAccount;
            if (account == null)
            {
                throw new NullReferenceException("CurrentAccount was null");
            }

            bool intelligentlyPickDate = true;
            DateTime now = DateTime.Now;

            IList<ViewItemClass> classes = GetClassesWithNoClassClass(addParams.Semester, addParams.Classes);

            ViewItemClass c = addParams.SelectedClass;
            if (c == null)
            {
                if (addParams.Type == TaskOrEventType.Task || addParams.Type == TaskOrEventType.Event)
                {
                    var prevClassIdentifier = NavigationManager.GetPreviousAddItemClass();
                    if (prevClassIdentifier != null)
                    {
                        // Remember user's selection
                        c = classes.FirstOrDefault(i => i.Identifier == prevClassIdentifier);
                    }

                    if (c == null)
                    {
                        // If date is specified
                        if (addParams.DueDate != null)
                        {
                            // If today
                            if (addParams.DueDate.Value.Date == now.Date)
                            {
                                // Pick currently going on class
                                c = PowerPlannerApp.GetClosestClassBasedOnSchedule(now, account, addParams.Classes);
                            }

                            // If there wasn't a class going on (or wasn't today), pick first class on that day
                            if (c == null)
                            {
                                c = PowerPlannerApp.GetFirstClassOnDay(addParams.DueDate.Value, account, addParams.Classes);
                            }
                        }

                        // Otherwise
                        else
                        {
                            // Intelligently pick based on schedule
                            c = PowerPlannerApp.GetClosestClassBasedOnSchedule(now, account, addParams.Classes);
                        }
                    }

                    if (c == null)
                    {
                        // If there wasn't a class and we're just doing the dummy pick first,
                        // don't intelligently pick class date
                        intelligentlyPickDate = false;
                        c = classes.First();
                    }
                }
                else
                {
                    // Tasks don't have classes
                    intelligentlyPickDate = false;
                }
            }

            DateTime date;
            if (addParams.DueDate != null)
            {
                date = addParams.DueDate.Value;
            }
            else
            {
                var prevDate = NavigationManager.GetPreviousAddItemDate();
                if (prevDate != null)
                {
                    date = prevDate.Value;
                }
                else
                {
                    DateTime? nextClassDate = null;

                    if (intelligentlyPickDate)
                    {
                        nextClassDate = PowerPlannerApp.GetNextClassDate(account, c);
                    }

                    if (nextClassDate != null)
                    {
                        date = nextClassDate.Value;
                    }
                    else
                    {
                        date = DateTime.Today;
                    }
                }
            }

            string title = R.S(addParams.Type == TaskOrEventType.Task ? "String_AddTask" : "String_AddEvent");

            return new AddTaskOrEventViewModel(parent, title)
            {
                Account = account,
                State = OperationState.Adding,
                AddParams = addParams,
                Classes = classes,
                Name = GenerateNameField(""),
                Date = date.Date,
                Type = addParams.Type,
                IsClassPickerVisible = !addParams.HideClassPicker,
                IsWeightCategoryPickerVisible = true,
                ImageAttachments = new ObservableCollection<BaseEditingImageAttachmentViewModel>(),
                IsInDifferentTimeZone = parent.FindAncestorOrSelf<MainScreenViewModel>().CurrentAccount.IsInDifferentTimeZone,
                Class = c // Assign class last, since it also assigns weight categories, and updates time options from remembered times
            };
        }

        public static AddTaskOrEventViewModel CreateForClone(BaseViewModel parent, CloneParameter cloneParams)
        {
            var account = parent.FindAncestor<MainWindowViewModel>()?.CurrentAccount;
            if (account == null)
            {
                throw new NullReferenceException("CurrentAccount was null");
            }
            ViewItemClass c = cloneParams.Item.Class;
            TaskOrEventType type = cloneParams.Item.Type;

            if (c == null)
            {
                throw new NullReferenceException("Class of the item was null. Item id " + cloneParams.Item.Identifier);
            }

            if (c.Semester == null)
            {
                throw new NullReferenceException("Semester of the class was null. Item id " + cloneParams.Item.Identifier);
            }

            if (c.Semester.Classes == null)
            {
                throw new NullReferenceException("Classes of the semester was null. Item id " + cloneParams.Item.Identifier);
            }

            string title = R.S(type == TaskOrEventType.Task ? "String_AddTask" : "String_AddEvent");

            var model = new AddTaskOrEventViewModel(parent, title)
            {
                Account = account,
                State = OperationState.Adding,
                CloneParams = cloneParams,
                Name = GenerateNameField(cloneParams.Item.Name),
                Classes = GetClassesWithNoClassClass(c.Semester, c.Semester.Classes),
                Date = cloneParams.Item.DateInSchoolTime.Date,
                Details = cloneParams.Item.Details,
                Type = type,
                ImageNames = cloneParams.Item.ImageNames.ToArray(),
                IsInDifferentTimeZone = parent.FindAncestorOrSelf<MainScreenViewModel>().CurrentAccount.IsInDifferentTimeZone,
                SelectedWeightCategory = cloneParams.Item.WeightCategory,
                Class = c, // Assign class last, since it also assigns weight categories
                _checklist = new VxState<ViewItemChecklistItem[]>(cloneParams.Item.Checklist.Select(i => i.Clone()).ToArray()),
                _priority = new VxState<ViewPriority>(cloneParams.Item.Priority)
            };

            // Assign existing image attachments
            model.ImageAttachments = new ObservableCollection<BaseEditingImageAttachmentViewModel>(cloneParams.Item.ImageNames.Select(i => new EditingExistingImageAttachmentViewModel(model, i, img => model.RemoveImageAttachment(img))));

            switch (cloneParams.Item.GetActualTimeOption())
            {
                case DataItemMegaItem.TimeOptions.AllDay:
                    model.SelectedTimeOption = model.TimeOption_AllDay;
                    break;

                case DataItemMegaItem.TimeOptions.BeforeClass:
                    model.SelectedTimeOption = model.TimeOption_BeforeClass;
                    break;

                case DataItemMegaItem.TimeOptions.Custom:
                    model.SetCustomTimesSafely(cloneParams.Item);
                    model.SelectedTimeOption = model.TimeOption_Custom;
                    break;

                case DataItemMegaItem.TimeOptions.DuringClass:
                    model.SelectedTimeOption = model.TimeOption_DuringClass;
                    break;

                case DataItemMegaItem.TimeOptions.EndOfClass:
                    model.SelectedTimeOption = model.TimeOption_EndOfClass;
                    break;

                case DataItemMegaItem.TimeOptions.StartOfClass:
                    model.SelectedTimeOption = model.TimeOption_StartOfClass;
                    break;
            }

            // We don't want to consider setting the initial time option as the user configuring the time option
            model._userChangedSelectedTimeOption = false;

            return model;
        }

        private static IList<ViewItemClass> GetClassesWithNoClassClass(ViewItemSemester semester, IList<ViewItemClass> normalClasses)
        {
            if (semester == null)
            {
                throw new ArgumentNullException(nameof(semester));
            }

            if (normalClasses == null)
            {
                throw new ArgumentNullException(nameof(normalClasses));
            }

            List<ViewItemClass> classes = new List<ViewItemClass>(normalClasses);
            classes.Add(semester.NoClassClass);
            return classes;
        }

        public static AddTaskOrEventViewModel CreateForEdit(BaseViewModel parent, EditParameter editParams)
        {
            var account = parent.FindAncestor<MainWindowViewModel>()?.CurrentAccount;
            if (account == null)
            {
                throw new NullReferenceException("CurrentAccount was null");
            }
            ViewItemClass c = editParams.Item.Class;
            TaskOrEventType type = editParams.Item.Type;

            if (c == null)
            {
                throw new NullReferenceException("Class of the item was null. Item id " + editParams.Item.Identifier);
            }

            if (c.Semester == null)
            {
                throw new NullReferenceException("Semester of the class was null. Item id " + editParams.Item.Identifier);
            }

            if (c.Semester.Classes == null)
            {
                throw new NullReferenceException("Classes of the semester was null. Item id " + editParams.Item.Identifier);
            }

            string title = R.S(type == TaskOrEventType.Task ? "String_EditTask" : "String_EditEvent");

            var model = new AddTaskOrEventViewModel(parent, title)
            {
                Account = account,
                State = OperationState.Editing,
                EditParams = editParams,
                Name = GenerateNameField(editParams.Item.Name),
                Classes = GetClassesWithNoClassClass(c.Semester, c.Semester.Classes),
                Date = editParams.Item.DateInSchoolTime.Date,
                Details = editParams.Item.Details,
                Type = type,
                ImageNames = editParams.Item.ImageNames.ToArray(),
                IsInDifferentTimeZone = parent.FindAncestorOrSelf<MainScreenViewModel>().CurrentAccount.IsInDifferentTimeZone,
                Class = c, // Assign class last, since it also assigns weight categories
                _checklist = new VxState<ViewItemChecklistItem[]>(editParams.Item.Checklist.Select(i => i.Clone()).ToArray()),
                _priority = new VxState<ViewPriority>(editParams.Item.Priority)
            };

            // Assign existing image attachments
            model.ImageAttachments = new ObservableCollection<BaseEditingImageAttachmentViewModel>(editParams.Item.ImageNames.Select(i => new EditingExistingImageAttachmentViewModel(model, i, img => model.RemoveImageAttachment(img))));

            switch (editParams.Item.GetActualTimeOption())
            {
                case DataItemMegaItem.TimeOptions.AllDay:
                    model.SelectedTimeOption = model.TimeOption_AllDay;
                    break;

                case DataItemMegaItem.TimeOptions.BeforeClass:
                    model.SelectedTimeOption = model.TimeOption_BeforeClass;
                    break;

                case DataItemMegaItem.TimeOptions.Custom:
                    model.SetCustomTimesSafely(editParams.Item);
                    model.SelectedTimeOption = model.TimeOption_Custom;
                    break;

                case DataItemMegaItem.TimeOptions.DuringClass:
                    model.SelectedTimeOption = model.TimeOption_DuringClass;
                    break;

                case DataItemMegaItem.TimeOptions.EndOfClass:
                    model.SelectedTimeOption = model.TimeOption_EndOfClass;
                    break;

                case DataItemMegaItem.TimeOptions.StartOfClass:
                    model.SelectedTimeOption = model.TimeOption_StartOfClass;
                    break;
            }

            // We don't want to consider setting the initial time option as the user configuring the time option
            model._userChangedSelectedTimeOption = false;

            return model;
        }

        private ViewItemWeightCategory[] GetWeightCategories(ViewItemClass c)
        {
            return GetWeightCategories(c, this);
        }

        public static ViewItemWeightCategory[] GetWeightCategories(ViewItemClass c, BaseViewModel viewModel)
        {
            if (c.WeightCategories == null)
            {
                string pageCrumbsInfo = "";
                try
                {
                    var topParent = viewModel.GetRootParent();
                    pageCrumbsInfo = string.Join(",", topParent.GetDescendants());
                }
                catch { }

                throw new NullReferenceException("ViewItemClass.WeightCategories was null. ClassId: " + c.Identifier + ". PageCrumbs: " + pageCrumbsInfo);
            }

            List<ViewItemWeightCategory> answer = new List<ViewItemWeightCategory>(c.WeightCategories.Count + 2);

            answer.Add(ViewItemWeightCategory.UNASSIGNED);

            answer.AddRange(c.WeightCategories);

            answer.Add(ViewItemWeightCategory.EXCLUDED);

            return answer.ToArray();
        }

        public TextField Name { get; private set; }

        protected override void RegisterPropertySubscriptions()
        {
            base.RegisterPropertySubscriptions();
            Subscribe(Name);
        }

        private static TextField GenerateNameField(string initialText)
        {
            return new TextField(initialText, required: true, ignoreOuterSpaces: true, showCheckmark: false);
        }

        private DateTime _date = DateTime.Today;
        public DateTime Date
        {
            get { return _date; }
            set { SetProperty(ref _date, value, nameof(Date)); UpdateTimeOptions(); }
        }

        private ViewItemClass _class;

        public ViewItemClass Class
        {
            get { return _class; }
            set
            {
                if (value == _class)
                {
                    return;
                }

                SetProperty(ref _class, value, nameof(Class));
                UpdateWeightCategories();

                IsWeightCategoryPickerVisible = !_class.IsNoClassClass;

                _programmaticallyChangingTimeOptions = true;
                UpdateTimeOptions();

                // If we're adding, not editing
                if (AddParams != null)
                {
                    // And if the user hasn't changed the time options themselves
                    if (!_userChangedTimeOptions)
                    {
                        // Auto-adjust the time options based on last time options used for that class
                        if (Type == TaskOrEventType.Task)
                        {
                            if (value.DataItem.LastTaskDueTime != null)
                            {
                                StartTime = value.DataItem.LastTaskDueTime.Value;
                            }

                            if (value.DataItem.LastTaskTimeOption != null && TimeOptions.Contains(value.DataItem.LastTaskTimeOption))
                            {
                                SelectedTimeOption = value.DataItem.LastTaskTimeOption;
                            }
                        }
                        else
                        {
                            if (value.DataItem.LastEventStartTime != null)
                            {
                                StartTime = value.DataItem.LastEventStartTime.Value;
                            }

                            if (value.DataItem.LastEventDuration != null)
                            {
                                EndTime = StartTime + value.DataItem.LastEventDuration.Value;
                            }

                            if (value.DataItem.LastEventTimeOption != null && TimeOptions.Contains(value.DataItem.LastEventTimeOption))
                            {
                                SelectedTimeOption = value.DataItem.LastEventTimeOption;
                            }
                        }
                    }
                }
                _programmaticallyChangingTimeOptions = false;
            }
        }

        private string _details = "";

        public string Details
        {
            get { return _details; }
            set { SetProperty(ref _details, value, nameof(Details)); }
        }

        private VxState<ViewItemChecklistItem[]> _checklist = new VxState<ViewItemChecklistItem[]>(new ViewItemChecklistItem[0]);
        private ViewItemChecklistItem _checklistItemToFocus = null;

        private VxState<ViewPriority> _priority = new VxState<ViewPriority>(ViewPriority.Normal);
        private static List<ViewPriority> _priorities =
        [
            ViewPriority.High,
            ViewPriority.Normal,
            ViewPriority.Low
        ];

        private ViewItemWeightCategory[] _weightCategories;
        public ViewItemWeightCategory[] WeightCategories
        {
            get { return _weightCategories; }
            set { SetProperty(ref _weightCategories, value, nameof(WeightCategories)); }
        }

        private ViewItemWeightCategory _selectedWeightCategory;
        public ViewItemWeightCategory SelectedWeightCategory
        {
            get { return _selectedWeightCategory; }
            set { SetProperty(ref _selectedWeightCategory, value, nameof(SelectedWeightCategory)); }
        }

        public string[] TimeOptions { get; private set; } = new string[0];

        private bool _userChangedSelectedTimeOption;
        private string _selectedTimeOption;
        public string SelectedTimeOption
        {
            get { return _selectedTimeOption; }
            set
            {
                if (!_programmaticallyChangingTimeOptions)
                {
                    _userChangedSelectedTimeOption = true;
                }

                if (!TimeOptions.Contains(value))
                {
                    // If value not found, don't change current value (but raise property changed so listener changes back)
                    OnPropertyChanged(nameof(SelectedTimeOption));
                    return;
                }

                if (_selectedTimeOption != value)
                {
                    if (_selectedTimeOption != null)
                    {
                        _userChangedSelectedTimeOption = true;
                    }

                    SetProperty(ref _selectedTimeOption, value, nameof(SelectedTimeOption), nameof(IsStartTimePickerVisible), nameof(IsEndTimePickerVisible));
                }
            }
        }

        public string[] ImageNames { get; set; }

        private List<EditingExistingImageAttachmentViewModel> _removedImageAttachments = new List<EditingExistingImageAttachmentViewModel>();
        public ObservableCollection<BaseEditingImageAttachmentViewModel> ImageAttachments { get; private set; }

        private bool _isAddingNewImages;
        public bool IsAddingNewImages
        {
            get => _isAddingNewImages;
            set => SetProperty(ref _isAddingNewImages, value, nameof(IsAddingNewImages));
        }

        public async Task AddNewImageAttachmentAsync()
        {
            if (IsAddingNewImages)
            {
                return;
            }

            try
            {
                if (!(await PowerPlannerApp.Current.IsFullVersionAsync()) && ImageAttachments.Count >= 1)
                {
                    PowerPlannerApp.Current.PromptPurchase("The free version only lets you attach one photo per item. Would you like to upgrade to premium and attach unlimited photos per item?");
                    return;
                }

                if (ImagePickerExtension.Current == null)
                {
                    throw new PlatformNotSupportedException("ImagePickerExtension wasn't implemented");
                }

                IsAddingNewImages = true;

                IFile[] files = await ImagePickerExtension.Current.PickImagesAsync();
                foreach (var file in files)
                {
                    ImageAttachments.Add(new EditingNewImageAttachmentViewModel(this, file, img => RemoveImageAttachment(img)));
                }

                IsAddingNewImages = false;
            }
            catch (Exception ex)
            {
                IsAddingNewImages = false;
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void RemoveImageAttachment(BaseEditingImageAttachmentViewModel imageAttachment)
        {
            ImageAttachments.Remove(imageAttachment);
            if (imageAttachment is EditingExistingImageAttachmentViewModel existing)
            {
                _removedImageAttachments.Add(existing);
            }
        }

        public bool IsClassPickerVisible { get; private set; } = true;

        public bool IsDatePickerVisible => true;

        public bool IsStartTimePickerVisible => SelectedTimeOption == TimeOption_Custom;

        public bool IsEndTimePickerVisible => IsStartTimePickerVisible && Type != TaskOrEventType.Task;


        private bool _isWeightCategoryPickerVisible = true;
        public bool IsWeightCategoryPickerVisible
        {
            get { return _isWeightCategoryPickerVisible; }
            private set { SetProperty(ref _isWeightCategoryPickerVisible, value, nameof(IsWeightCategoryPickerVisible)); }
        }

        private bool _userChangedTimeOptions;
        private bool _programmaticallyChangingTimeOptions;

        private TimeSpan _startTime = TimeSpan.FromHours(9);
        public TimeSpan StartTime
        {
            get { return _startTime; }
            set
            {
                if (!_programmaticallyChangingTimeOptions)
                    _userChangedTimeOptions = true;

                // If this was an exam, then it has an end time, so, in that case, automatically adjust the end time, maintaining the task as the same size it was before.
                var diff = EndTime - StartTime;
                SetProperty(ref _startTime, value, nameof(StartTime));

                if (Type == TaskOrEventType.Event)
                {
                    var desiredEndTime = StartTime + diff;
                    if (desiredEndTime.TotalHours >= 24)
                        desiredEndTime = new TimeSpan(23, 59, 0);

                    _endTime = desiredEndTime;
                    OnPropertyChanged(nameof(EndTime));
                }
            }
        }

        private void SetCustomTimesSafely(ViewItemTaskOrEvent item)
        {
            var start = new TimeSpan(item.DateInSchoolTime.Hour, item.DateInSchoolTime.Minute, 0);
            var end = new TimeSpan(item.EndTimeInSchoolTime.Hour, item.EndTimeInSchoolTime.Minute, 0);

            // Handle bad data
            if (end <= start)
            {
                end = start + TimeSpan.FromHours(1);
                if (end.TotalHours >= 24)
                {
                    end = new TimeSpan(23, 59, 0);
                    if (start >= end)
                    {
                        start = new TimeSpan(23, 0, 0);
                    }
                }
            }

            _startTime = start;
            _endTime = end;
        }

        private TimeSpan _endTime = new TimeSpan(9, 50, 0);
        public TimeSpan EndTime
        {
            get { return _endTime; }
            set
            {
                if (!_programmaticallyChangingTimeOptions)
                    _userChangedSelectedTimeOption = true;

                // If the EndTime is less than the StartTime, then push the StartTime back by the difference between the two.
                // So, if the EndTime is 10:30 and the StartTime is 10:40, the StartTime will become 10:20.
                var diff = StartTime - EndTime;
                SetProperty(ref _endTime, value, nameof(EndTime));

                if (EndTime < StartTime)
                {
                    _startTime = EndTime + diff;
                    if (_startTime.TotalHours < 0 || _startTime.TotalHours >= 24)
                        _startTime = TimeSpan.FromHours(0);
                    OnPropertyChanged(nameof(StartTime));
                }
            }
        }

        /// <summary>
        /// This is only true when adding
        /// </summary>
        public bool IsRepeatsVisible => State == OperationState.Adding;

        private bool _repeats;
        public bool Repeats
        {
            get { return _repeats; }
            set
            {
                if (RecurrenceControlViewModel == null)
                {

                    RecurrenceControlViewModel = new RecurrenceControlViewModel()
                    {
                        // Default to repeat interval of once weekly, since probably most popular
                        RepeatIntervalAsString = "1",
                        SelectedRepeatOption = RecurrenceControlViewModel.RepeatOptions.Weekly,

                        // Should end 6 months from now
                        EndDate = Date.Date.AddMonths(6),

                        // Occurrences is probably more popular, so use that
                        SelectedEndOption = RecurrenceControlViewModel.EndOptions.Occurrences,

                        // We'll default to 5 occurrences
                        EndOccurrencesAsString = "5"
                    };

                    // We'll make sure this day of week is selected
                    RecurrenceControlViewModel.DayCheckBoxes.First(i => i.DayOfWeek == Date.DayOfWeek).IsChecked = true;

                    var dontWait = UpdateRepeatsPremiumStatusAsync();
                }

                SetProperty(ref _repeats, value, nameof(Repeats));
            }
        }

        private async Task UpdateRepeatsPremiumStatusAsync()
        {
            try
            {
                // If premium
                if (await PowerPlannerApp.Current.IsFullVersionAsync())
                {
                    IsRepeatingEntryEnabled = true;
                    ShowRepeatingPremiumTrial = false;
                    ShowRepeatingMustUpgradeToPremium = false;
                }

                // Otherwise we let them try it once
                else if (!Account.HasAddedRepeating)
                {
                    IsRepeatingEntryEnabled = true;
                    ShowRepeatingPremiumTrial = true;
                    ShowRepeatingMustUpgradeToPremium = false;
                }

                // Otherwise it's disabled and must upgrade
                else
                {
                    IsRepeatingEntryEnabled = false;
                    ShowRepeatingPremiumTrial = false;
                    ShowRepeatingMustUpgradeToPremium = true;
                }
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        private bool _showRepeatingPremiumTrial;
        public bool ShowRepeatingPremiumTrial
        {
            get { return _showRepeatingPremiumTrial; }
            private set { SetProperty(ref _showRepeatingPremiumTrial, value, nameof(ShowRepeatingPremiumTrial)); }
        }

        private bool _showRepeatingMustUpgradeToPremium;
        public bool ShowRepeatingMustUpgradeToPremium
        {
            get { return _showRepeatingMustUpgradeToPremium; }
            private set { SetProperty(ref _showRepeatingMustUpgradeToPremium, value, nameof(ShowRepeatingMustUpgradeToPremium)); }
        }

        private bool _isRepeatingEntryEnabled;
        public bool IsRepeatingEntryEnabled
        {
            get { return _isRepeatingEntryEnabled; }
            private set { SetProperty(ref _isRepeatingEntryEnabled, value, nameof(IsRepeatingEntryEnabled)); }
        }

        public RecurrenceControlViewModel RecurrenceControlViewModel { get; private set; }

        public void UpgradeToPremiumForRepeating()
        {
            TelemetryExtension.Current?.TrackEvent("Action_UpgradeToPremiumForRepeating");

            PowerPlannerApp.Current.PromptPurchase(null);
        }

        public override async void OnViewFocused()
        {
            base.OnViewFocused();

            // Update premium status on repeat control if they ended up buying
            if (ShowRepeatingMustUpgradeToPremium)
            {
                await UpdateRepeatsPremiumStatusAsync();

                if (!ShowRepeatingMustUpgradeToPremium)
                {
                    // They upgraded!
                    TelemetryExtension.Current?.TrackEvent("Action_UpgradedToPremiumForRepeating");
                }
            }
        }

        private void UpdateTimeOptions()
        {
            if (Class == null)
            {
                return;
            }

            if (Class.IsNoClassClass || !PowerPlannerApp.DoesClassOccurOnDate(Account, Date, Class))
            {
                MakeTimeOptionsLike(new string[]
                {
                    TimeOption_AllDay,
                    TimeOption_Custom
                });
            }
            else
            {
                switch (Type)
                {
                    case TaskOrEventType.Task:
                        MakeTimeOptionsLike(new string[]
                        {
                            TimeOption_BeforeClass,
                            TimeOption_StartOfClass,
                            TimeOption_DuringClass,
                            TimeOption_EndOfClass,
                            TimeOption_AllDay,
                            TimeOption_Custom
                        });
                        break;

                    case TaskOrEventType.Event:
                        MakeTimeOptionsLike(new string[]
                        {
                            TimeOption_AllDay,
                            TimeOption_DuringClass,
                            TimeOption_Custom
                        });
                        break;
                }
            }

            if (!TimeOptions.Contains(SelectedTimeOption))
            {
                if (Type == TaskOrEventType.Event && TimeOptions.Length == 3)
                {
                    SelectedTimeOption = TimeOptions[1];
                }
                else
                {
                    SelectedTimeOption = TimeOptions.First();
                }

                _userChangedSelectedTimeOption = false;
            }
            else
            {
                OnPropertyChanged(nameof(SelectedTimeOption));
            }
        }

        private void MakeTimeOptionsLike(string[] newOptions)
        {
            if (TimeOptions.SequenceEqual(newOptions))
            {
                return;
            }

            TimeOptions = newOptions;
            OnPropertyChanged(nameof(TimeOptions));
        }

        private void UpdateWeightCategories()
        {
            if (Class == null || Class.IsNoClassClass)
            {
                return;
            }

            WeightCategories = GetWeightCategories(Class);

            if (SelectedWeightCategory == null || !WeightCategories.Contains(SelectedWeightCategory))
            {
                ViewItemWeightCategory selectedWeightCategory = null;
                if (EditParams != null)
                {
                    selectedWeightCategory = WeightCategories.FirstOrDefault(i => i.Identifier == EditParams.Item.WeightCategoryIdentifier);
                }
                else
                {
                    selectedWeightCategory = WeightCategories.FirstOrDefault(i => i.Identifier == NavigationManager.SelectedWeightCategoryIdentifier);
                }

                if (selectedWeightCategory == null)
                {
                    SelectedWeightCategory = ViewItemWeightCategory.UNASSIGNED;
                }
                else
                {
                    SelectedWeightCategory = selectedWeightCategory;
                }
            }
        }

        public async void Save()
        {
            try
            {
                string name = Name.Text.Trim();
                if (!ValidateAllInputs(new[] { Name }))
                {
                    return;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    await new PortableMessageDialog(PowerPlannerResources.GetStringNoNameMessageBody(), PowerPlannerResources.GetStringNoNameMessageHeader()).ShowAsync();
                    return;
                }

                if (Class == null)
                {
                    await new PortableMessageDialog(PowerPlannerResources.GetStringNoClassMessageBody(), PowerPlannerResources.GetStringNoClassMessageHeader()).ShowAsync();
                    return;
                }

                if (IsEndTimePickerVisible && EndTime <= StartTime)
                {
                    new PortableMessageDialog(R.S("EditingClassScheduleItemView_LowEndTime.Content"), R.S("EditingClassScheduleItemView_InvalidEndTime.Title")).Show();
                    return;
                }

                List<DataItemMegaItem> bulkEntry = null;

                if (Repeats && IsRepeatingEntryEnabled)
                {
                    if (RecurrenceControlViewModel.ShowErrorIfInvalid())
                    {
                        return;
                    }

                    if (RecurrenceControlViewModel.EndDate.Date <= Date.Date)
                    {
                        TelemetryExtension.Current?.TrackEvent("UserError_InvalidRecurrence", new Dictionary<string, string>()
                        {
                            { "Error", "EndDateNotGreaterThanStart" },
                            { "UserData", "Start: " + Date.ToString("d") + " End: " + RecurrenceControlViewModel.EndDate.ToString("d") }
                        });

                        await new PortableMessageDialog("Your end date must be greater than the date that this series starts on.", "Repeating occurrence invalid").ShowAsync();
                        return;
                    }

                    bulkEntry = new List<DataItemMegaItem>();

                    foreach (var currDate in RecurrenceControlViewModel.GetEnumerableDates(Date.Date))
                    {
                        if (bulkEntry.Count >= 50)
                        {
                            TelemetryExtension.Current?.TrackEvent("UserError_TooManyOccurrences", new Dictionary<string, string>()
                            {
                                { "Error", "EndDateTooFarOut" },
                                { "UserData",  $"Date: {Date.ToString("d")} {RecurrenceControlViewModel}" }
                            });

                            await new PortableMessageDialog("The repeating end date you selected is too far into the future such that greater than 50 occurrences would be created. Please select a closer end date.", "Repeating occurrence invalid").ShowAsync();
                            return;
                        }

                        bulkEntry.Add(CreateDataItem(currDate, Guid.Empty)); // Temporarily set to empty, then we'll intiialize them
                    }

                    // Initialze the unique identifiers
                    var newGuids = await PowerPlannerApp.Current.NewGuidsForCurrentAccountAsync(bulkEntry.Count);
                    for (int i = 0; i < bulkEntry.Count; i++)
                    {
                        bulkEntry[i].Identifier = newGuids[i];
                    }
                }

                DataChanges changes = new DataChanges();

                // If we're adding
                if (AddParams != null)
                {
                    try
                    {
                        if (Class.IsNoClassClass)
                        {
                            // Save into a single shared storage object (the semester overrides the data item and facilitates storing these properly)
                            PopulateClassSavedInfo(Class.DataItem);
                        }
                        else
                        {
                            // Save into the class itself
                            changes.Add(CreateClassSavedInfoDataItem());

                            // And ignore updating calendar integration on that class edit, since it doesn't affect calendar integration
                            changes.IgnoreEditedClassIdentifierFromCalendarIntegration(Class.Identifier);
                        }
                    }
                    catch (Exception ex)
                    {
                        TelemetryExtension.Current?.TrackException(ex);
                    }
                }

                DataItemMegaItem dataItem;
                if (bulkEntry != null && bulkEntry.Count > 0)
                {
                    dataItem = bulkEntry[0];

                    foreach (var item in bulkEntry)
                    {
                        changes.Add(item);
                    }
                }

                // Otherwise not repeating, create item as normal
                else
                {
                    Guid identifier = AddParams != null || CloneParams != null ? await PowerPlannerApp.Current.NewGuidForCurrentAccountAsync() : EditParams.Item.Identifier;
                    dataItem = CreateDataItem(Date.Date, identifier);
                    changes.Add(dataItem);
                }

                TryStartDataOperationAndThenNavigate(async delegate
                {
                    string[] updatedImageNames = await SaveImageAttachmentsAsync();
                    if (updatedImageNames != null)
                    {
                        if (bulkEntry != null && bulkEntry.Count > 0)
                        {
                            foreach (var e in bulkEntry)
                            {
                                e.ImageNames = updatedImageNames;
                            }
                        }
                        else
                        {
                            dataItem.ImageNames = updatedImageNames;
                        }
                    }

                    await PowerPlannerApp.Current.SaveChanges(changes);

                    // Non-critical code
                    try
                    {
                        // Perfect time to ask for permission to send notifications
                        RemindersExtension.Current?.RequestReminderPermission();

                        NavigationManager.SetPreviousAddItemClass(dataItem.UpperIdentifier);

                        if (!Class.IsNoClassClass)
                        {
                            NavigationManager.SelectedWeightCategoryIdentifier = dataItem.WeightCategoryIdentifier;
                        }

                        NavigationManager.SetPreviousAddItemDate(Date.Date);

                        if (_checklist.Value != null && _checklist.Value.Length > 0)
                        {
                            TelemetryExtension.Current?.TrackEvent("SavedChecklist");
                        }

                        if (SelectedTimeOption == TimeOption_AllDay)
                        {
                            TrackTimeOption("AllDay");
                        }
                        else if (SelectedTimeOption == TimeOption_BeforeClass)
                        {
                            TrackTimeOption("BeforeClass");
                        }
                        else if (SelectedTimeOption == TimeOption_Custom)
                        {
                            TrackTimeOption("Custom");
                        }
                        else if (SelectedTimeOption == TimeOption_DuringClass)
                        {
                            TrackTimeOption("DuringClass");
                        }
                        else if (SelectedTimeOption == TimeOption_EndOfClass)
                        {
                            TrackTimeOption("EndOfClass");
                        }
                        else if (SelectedTimeOption == TimeOption_StartOfClass)
                        {
                            TrackTimeOption("StartOfClass");
                        }

                        if (_userChangedSelectedTimeOption)
                        {
                            TelemetryExtension.Current?.TrackEvent("Action_CustomizedTimeOption");
                        }

                        TrackPriority(_priority.Value);

                        if (bulkEntry != null && RecurrenceControlViewModel != null)
                        {
                            if (!Account.HasAddedRepeating)
                            {
                                Account.HasAddedRepeating = true;
                                await AccountsManager.Save(Account);
                            }

                            TelemetryExtension.Current?.TrackEvent("Action_RecurringBulkEntry", new Dictionary<string, string>()
                            {
                                { "RepeatInterval", RecurrenceControlViewModel.GetRepeatIntervalAsNumber().ToString() },
                                { "RepeatType", RecurrenceControlViewModel.SelectedRepeatOption.ToString() },
                                { "EndType", RecurrenceControlViewModel.SelectedEndOption.ToString() },
                                { "Occurrences", bulkEntry.Count.ToString() }
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        // Non-critical exception
                        TelemetryExtension.Current?.TrackException(ex);
                    }
                }, delegate
                {
                    this.RemoveViewModel();
                });
            }

            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        private async Task<string[]> SaveImageAttachmentsAsync()
        {
            var newImages = ImageAttachments.OfType<EditingNewImageAttachmentViewModel>().ToArray();
            if (_removedImageAttachments.Count > 0 || newImages.Length > 0)
            {
                var currAccount = Account;

                if (currAccount == null)
                    throw new NullReferenceException("Account was null");

                IFolder imagesFolderPortable = await FileHelper.GetOrCreateImagesFolder(currAccount.LocalAccountId);

                List<string> finalImageNames = ImageAttachments.Select(i => i.ImageAttachment.ImageName).ToList();

                // Delete images
                foreach (var removedImage in _removedImageAttachments)
                {
                    try
                    {
                        var file = await imagesFolderPortable.GetFileAsync(removedImage.ImageAttachment.ImageName);
                        await file.DeleteAsync();
                    }

                    catch (Exception ex)
                    {
                        TelemetryExtension.Current?.TrackException(ex);
                    }
                }

                // Add new images
                foreach (var newImage in newImages)
                {
                    try
                    {
                        await newImage.TempFile.MoveAsync(Path.Combine(imagesFolderPortable.Path, newImage.TempFile.Name), NameCollisionOption.ReplaceExisting);
                        if (newImage.TempFile is Helpers.TempFile tempFile)
                        {
                            tempFile.DetachTempDisposer();
                        }
                    }

                    catch (Exception ex)
                    {
                        TelemetryExtension.Current?.TrackException(ex);

                        try
                        {
                            finalImageNames.Remove(newImage.ImageAttachment.ImageName);
                        }
                        catch { }
                    }
                }

                // If there were new images, add them to the needing upload list
                var newImageNames = newImages.Select(i => i.ImageAttachment.ImageName).Intersect(finalImageNames).ToArray();
                if (newImageNames.Any())
                {
                    var dataStore = await AccountDataStore.Get(currAccount.LocalAccountId);
                    await dataStore.AddImagesToUploadAsync(newImageNames);
                }

                return finalImageNames.ToArray();
            }
            else
            {
                return null;
            }
        }

        private DataItemClass CreateClassSavedInfoDataItem()
        {
            DataItemClass dataItem = new DataItemClass()
            {
                Identifier = Class.Identifier
            };

            PopulateClassSavedInfo(dataItem);

            return dataItem;
        }

        private void PopulateClassSavedInfo(DataItemClass dataItem)
        {
            switch (Type)
            {
                case TaskOrEventType.Task:
                    dataItem.LastTaskTimeOption = SelectedTimeOption;
                    dataItem.LastTaskDueTime = StartTime;
                    break;

                case TaskOrEventType.Event:
                    dataItem.LastEventTimeOption = SelectedTimeOption;
                    dataItem.LastEventStartTime = StartTime;
                    dataItem.LastEventDuration = EndTime - StartTime;
                    break;

                default:
                    throw new NotImplementedException("Unknown item type");
            }
        }

        private DataItemMegaItem CreateDataItem(DateTime date, Guid identifier)
        {
            DataItemMegaItem dataItem = new DataItemMegaItem();

            switch (Type)
            {
                case TaskOrEventType.Event:
                    if (Class.IsNoClassClass)
                    {
                        dataItem.MegaItemType = PowerPlannerSending.MegaItemType.Event;
                    }
                    else
                    {
                        dataItem.MegaItemType = PowerPlannerSending.MegaItemType.Exam;
                    }
                    break;

                case TaskOrEventType.Task:
                    if (Class.IsNoClassClass)
                    {
                        dataItem.MegaItemType = PowerPlannerSending.MegaItemType.Task;
                    }
                    else
                    {
                        dataItem.MegaItemType = PowerPlannerSending.MegaItemType.Homework;
                    }
                    break;

                default:
                    throw new NotImplementedException("Unknown type");
            }

            dataItem.Identifier = identifier;
            dataItem.Name = Name.Text.Trim();

            dataItem.Details = ViewItemChecklistItem.ProduceDetailsWithChecklist(Details.Trim(), _checklist, _priority.Value.Value);

            dataItem.UpperIdentifier = Class.Identifier;
            if (Class.IsNoClassClass)
            {
                dataItem.WeightCategoryIdentifier = Guid.Empty;
            }
            else
            {
                dataItem.WeightCategoryIdentifier = SelectedWeightCategory.Identifier;
            }

            // 00 seconds represents default
            // - Task: Start of class
            // - Event
            //   - If no end time: During class
            //   - Otherwise
            //     - If end time is 23:59:59: All day
            //     - Else: Custom time

            // 01 seconds represents
            // - Task: Before class

            // 02 seconds represents
            // - Task: During class (currently not supported, might add in future)

            // 03 seconds represents
            // - Task: End of class

            // 04 seconds represents
            // - Task: Custom time

            // 23:59:59 represents
            // - Task: End of day

            switch (Type)
            {
                case TaskOrEventType.Task:
                    DataItemMegaItem.TimeOptions taskTimeOption;

                    if (SelectedTimeOption == TimeOption_BeforeClass)
                    {
                        taskTimeOption = DataItemMegaItem.TimeOptions.BeforeClass;
                    }
                    else if (SelectedTimeOption == TimeOption_DuringClass)
                    {
                        taskTimeOption = DataItemMegaItem.TimeOptions.DuringClass;
                    }
                    else if (SelectedTimeOption == TimeOption_EndOfClass)
                    {
                        taskTimeOption = DataItemMegaItem.TimeOptions.EndOfClass;
                    }
                    else if (SelectedTimeOption == TimeOption_Custom)
                    {
                        taskTimeOption = DataItemMegaItem.TimeOptions.Custom;
                    }
                    else if (SelectedTimeOption == TimeOption_AllDay)
                    {
                        taskTimeOption = DataItemMegaItem.TimeOptions.AllDay;
                    }
                    else /* Start of class */
                    {
                        taskTimeOption = DataItemMegaItem.TimeOptions.StartOfClass;
                    }
                    dataItem.Date = DataItemMegaItem.ToDbDateTimeForTask(DateOnly.FromDateTime(date), taskTimeOption, TimeOnly.FromTimeSpan(StartTime));
                    break;

                case TaskOrEventType.Event:
                    DataItemMegaItem.TimeOptions eventTimeOption;

                    if (SelectedTimeOption == TimeOption_Custom)
                    {
                        eventTimeOption = DataItemMegaItem.TimeOptions.Custom;
                    }
                    else if (SelectedTimeOption == TimeOption_AllDay)
                    {
                        eventTimeOption = DataItemMegaItem.TimeOptions.AllDay;
                    }
                    else /* during class */
                    {
                        eventTimeOption = DataItemMegaItem.TimeOptions.DuringClass;
                    }

                    DataItemMegaItem.ToDbDateTimeForEvent(DateOnly.FromDateTime(date), eventTimeOption, TimeOnly.FromTimeSpan(StartTime), TimeOnly.FromTimeSpan(EndTime), out DateTime dbDate, out DateTime dbEndTime);
                    dataItem.Date = dbDate;
                    dataItem.EndTime = dbEndTime;
                    break;
            }

            dataItem.ImageNames = ImageNames;

            return dataItem;
        }

        private void TrackTimeOption(string name)
        {
            string itemType;
            if (Type == TaskOrEventType.Task)
            {
                itemType = "Task";
            }
            else
            {
                itemType = "Event";
            }

            TelemetryExtension.Current.TrackMetric("TimeOption", 1, "ItemType", itemType, "TimeOption", name);
        }

        private void TrackPriority(ViewPriority priority)
        {
            if (priority != ViewPriority.Normal)
            {
                TelemetryExtension.Current.TrackMetric("PriorityOption", 1, "Priority", priority.Value.ToString());
            }
        }
    }
}
