using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.ViewItems;
using PowerPlannerAppDataLibrary.ViewItemsGroups;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Agenda;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Calendar;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Class;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Classes;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Day;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Schedule;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Years;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.Settings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ToolsPortable;
using BareMvvm.Core.ViewModels;
using static PowerPlannerAppDataLibrary.NavigationManager;
using PowerPlannerAppDataLibrary.ViewItems.BaseViewItems;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.TasksOrEvents;
using PowerPlannerAppDataLibrary.App;
using PowerPlannerAppDataLibrary.SyncLayer;
using PowerPlannerAppDataLibrary.Extensions;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Grade;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Holiday;
using PowerPlannerAppDataLibrary.Exceptions;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.DataLayer.DataItems;
using BareMvvm.Core.Snackbar;
using Vx.Views;
using PowerPlannerAppDataLibrary.Helpers;
using PowerPlannerAppDataLibrary.Components;
using System.Drawing;
using Vx;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen
{
    public partial class MainScreenViewModel : PagedViewModelWithPopups
    {
        private ChatViewModelState _chatViewModelState;

        protected override View Render()
        {
            if (Size.Width == 0)
            {
                return null;
            }

            return new FrameLayout
            {
                BackgroundColor = Theme.Current.ChromeColor,
                Children =
                {
                    IsCompactMode ? new FrameLayout() : RenderSidebar(),

                    new PagedViewModelPresenterView
                    {
                        ViewModel = this,
                        Margin = new Thickness(
                            IsCompactMode ? 0 : SidebarWidth,
                            0,
                            0,
                            IsCompactMode ? BottomNavBar.FinalHeight(NookInsets) : 0)
                    }.LinearLayoutWeight(1),

                    IsCompactMode ? new BottomNavBar
                    {
                        SelectedItem = SelectedItem,
                        SetSelectedItem = i =>
                        {
                            if (i == MainMenuSelections.Classes && SelectedItem == MainMenuSelections.Classes && SelectedClass != null)
                            {
                                // Revert back to class picker
                                SelectClassWithinSemester(null);
                            }
                            else
                            {
                                SelectedItem = i;
                            }
                        },
                        HasClasses = AvailableItems.Contains(MainMenuSelections.Calendar),
                        IsOfflineOrHasSyncError = IsOffline || HasSyncErrors,
                        SyncState = SyncState,
                        UploadImageProgress = UploadImageProgress,
                        NookInsets = NookInsets,
                        VerticalAlignment = VerticalAlignment.Bottom
                    } : null
                }
            };
        }

        public override Thickness GetSnackbarInsetsForThisViewModelOnly()
        {
            var contentInsets = Content?.GetSnackbarInsetsForThisViewModelOnly() ?? new Thickness(Theme.Current.PageMargin).Combine(NookInsets);

            if (IsCompactMode)
            {
                return new Thickness(
                    NookInsets.Left + Theme.Current.PageMargin,
                    NookInsets.Top + Theme.Current.PageMargin,
                    NookInsets.Right + Theme.Current.PageMargin,
                    BottomNavBar.FinalHeight(NookInsets) + Theme.Current.PageMargin)
                    .CombineMax(contentInsets);
            }

            return new Thickness(
                SidebarWidth + Theme.Current.PageMargin,
                NookInsets.Top + Theme.Current.PageMargin,
                NookInsets.Right + Theme.Current.PageMargin,
                NookInsets.Bottom + Theme.Current.PageMargin)
                .CombineMax(contentInsets);
        }

        public override Thickness GetSnackbarInsets()
        {
            return GetSnackbarInsetsForThisViewModelOnly();
        }

        protected override void Initialize()
        {
            base.Initialize();

            if (Size.Height > 0)
            {
                OnSizeChanged(Size, new SizeF());
            }
        }

        protected override void OnSizeChanged(SizeF size, SizeF previousSize)
        {
            if (previousSize.Height == 0 && size.Height != 0)
            {
                // Make sure it renders after getting size
                MarkDirty();
            }

            // If portrait ratio, enter compact
            if (size.Height > size.Width * 1.3)
            {
                IsCompactMode = true;
            }
            else
            {
                // Otherwise enter based on width
                IsCompactMode = size.Width < (VxPlatform.Current == Platform.iOS ? 800 : 700);
            }
        }

        private View RenderSyncProgressBar()
        {
            return RenderSyncProgressBar(SyncState, UploadImageProgress, VerticalAlignment.Top, NookInsets);
        }

        public static View RenderSyncProgressBar(SyncStates SyncState, double UploadImageProgress, VerticalAlignment verticalAlignment, Thickness nookInsets = new Thickness())
        {
            return new ProgressBar
            {
                Opacity = SyncState == SyncStates.Done ? 0 : 1,
                Color = Theme.Current.ForegroundColor,
                IsIndeterminate = SyncState == SyncStates.Syncing ? true : false,
                Value = SyncState == SyncStates.UploadingImages ? UploadImageProgress : 0,
                MaxValue = 1,
                VerticalAlignment = verticalAlignment,
                Margin = new Thickness(0, verticalAlignment == VerticalAlignment.Bottom ? 0 : nookInsets.Top, 0, 0)
            };
        }

        private View RenderOfflineOrErrorsView(Thickness margin)
        {
            return new TransparentContentButton
            {
                Margin = margin,
                Content = new LinearLayout
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new FontIcon
                        {
                            Glyph = MaterialDesign.MaterialDesignIcons.Error,
                            FontSize = 12,
                            Color = Theme.Current.SubtleForegroundColor,
                            VerticalAlignment = VerticalAlignment.Center
                        },
                        new TextBlock
                        {
                            Text = HasSyncErrors ? PowerPlannerResources.GetString("String_SyncError") : IsOffline ? PowerPlannerResources.GetString("String_Offline") : "",
                            WrapText = false,
                            TextColor = Theme.Current.SubtleForegroundColor,
                            FontSize = 10,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(6,0,0,0)
                        }.LinearLayoutWeight(1)
                    }
                },
                Click = () =>
                {
                    if (HasSyncErrors)
                    {
                        ViewSyncErrors();
                    }
                    else
                    {
                        this.SyncCurrentAccount();
                    }
                }
            };
        }

        private float SidebarWidth => (IsSidebarExpanded ? 204 : 48) + NookInsets.Left;

        private View RenderSidebar()
        {
            var menuItems = RenderMenuItems();

            var powerPlannerText = new TextBlock
            {
                Text = "Power Planner",
                WrapText = false,
                TextColor = Theme.Current.ForegroundColor,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 2),
                FontWeight = FontWeights.SemiBold
            };

            var expandCollapseButton = new TransparentContentButton
            {
                Content = new FontIcon
                {
                    Glyph = IsSidebarExpanded ? MaterialDesign.MaterialDesignIcons.ChevronLeft : MaterialDesign.MaterialDesignIcons.ChevronRight,
                    Color = Theme.Current.SubtleForegroundColor,
                    FontSize = 16,
                    Margin = new Thickness(Theme.Current.SmallPageMargin, 6, Theme.Current.SmallPageMargin, 6)
                },
                Click = () =>
                {
                    IsSidebarExpanded = !IsSidebarExpanded;
                },
                Margin = IsSidebarExpanded ? new Thickness() : new Thickness(NookInsets.Left + 9, NookInsets.Top + 14, 0, 12)
            };

            return new FrameLayout
            {
                BackgroundColor = Theme.Current.ChromeColor,
                Width = SidebarWidth,
                VerticalAlignment = VerticalAlignment.Stretch,
                HorizontalAlignment = HorizontalAlignment.Left,
                Children =
                {
                    new LinearLayout
                    {
                        Orientation = Orientation.Vertical,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        Children =
                        {
                            IsSidebarExpanded ? new LinearLayout
                            {
                                Orientation = Orientation.Horizontal,
                                Margin = new Thickness(Theme.Current.PageMargin + NookInsets.Left, NookInsets.Top + 14, 0, 12),
                                Children =
                                {
                                    new ImageView
                                    {
                                        Source = new UriImageSource
                                        {
                                            UwpUri = Theme.Current.IsDarkTheme ? "ms-appx:///Assets/Logo.png" : "ms-appx:///Assets/LogoDark.png",
                                            IosBundleName = Theme.Current.IsDarkTheme ? "PowerPlannerIcon" : "PowerPlannerIconDark",
                                            AndroidResourceName = Theme.Current.IsDarkTheme ? "logo" : "logodark"
                                        },
                                        Height = 24,
                                        Width = 18,
                                        Tapped = SyncCurrentAccount
                                    },

                                    IsOffline || HasSyncErrors ? new LinearLayout
                                    {
                                        Children =
                                        {
                                            powerPlannerText,
                                            RenderOfflineOrErrorsView(new Thickness(8, 0, 0, 0))
                                        }
                                    }.LinearLayoutWeight(1) : powerPlannerText.LinearLayoutWeight(1),

                                    expandCollapseButton
                                }
                            } : expandCollapseButton,

                            new ScrollView
                            {
                                Content = menuItems
                            }.LinearLayoutWeight(1),

                            RenderSettingsButton()
                        }
                    },

                    RenderSyncProgressBar()
                }
            };
        }

        private View RenderSettingsButton()
        {
            return new TransparentContentButton
            {
                Content = new Border
                {
                    BackgroundColor = SelectedItem == MainMenuSelections.Settings ? Theme.Current.AccentColor.Opacity(0.2) : System.Drawing.Color.Transparent,
                    Content = IsSidebarExpanded ? new TextBlock
                    {
                        Text = PowerPlannerResources.GetString("MainMenuItem_Settings"),
                        TextColor = SelectedItem == MainMenuSelections.Settings ? Theme.Current.ForegroundColor : Theme.Current.SubtleForegroundColor,
                        FontSize = 14,
                        Margin = new Thickness(Theme.Current.PageMargin + NookInsets.Left, 12, 0, 20 + NookInsets.Bottom),
                        FontWeight = FontWeights.SemiLight,
                        WrapText = false,
                        VerticalAlignment = VerticalAlignment.Center
                    } : new FontIcon
                    {
                        Glyph = MaterialDesign.MaterialDesignIcons.Settings,
                        FontSize = 16,
                        Color = SelectedItem == MainMenuSelections.Settings ? Theme.Current.ForegroundColor : Theme.Current.SubtleForegroundColor,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(9, 12, 0, 20 + NookInsets.Bottom)
                    },
                },
                Click = () =>
                {
                    SelectedItem = MainMenuSelections.Settings;
                }
            };
        }

        public static string MainMenuItemToString(MainMenuSelections value)
        {
            switch (value)
            {
                case MainMenuSelections.Agenda:
                    return PowerPlannerResources.GetString("MainMenuItem_Agenda");

                case MainMenuSelections.Calendar:
                    return PowerPlannerResources.GetString("MainMenuItem_Calendar");

                case MainMenuSelections.Classes:
                    return PowerPlannerResources.GetString("MainMenuItem_Classes");

                case MainMenuSelections.Day:
                    return PowerPlannerResources.GetString("MainMenuItem_Day");

                case MainMenuSelections.Schedule:
                    return PowerPlannerResources.GetString("MainMenuItem_Schedule");

                case MainMenuSelections.Settings:
                    return PowerPlannerResources.GetString("MainMenuItem_Settings");

                case MainMenuSelections.Years:
                    return PowerPlannerResources.GetString("MainMenuItem_Years");

                default:
                    throw new NotImplementedException("Unknown MainMenuSelections enum value");
            }
        }

        private string MainMenuItemToGlyph(MainMenuSelections value)
        {
            switch (value)
            {
                case MainMenuSelections.Agenda:
                    return MaterialDesign.MaterialDesignIcons.Task;

                case MainMenuSelections.Calendar:
                    return MaterialDesign.MaterialDesignIcons.CalendarMonth;

                case MainMenuSelections.Classes:
                    return MaterialDesign.MaterialDesignIcons.LibraryBooks;

                case MainMenuSelections.Day:
                    return MaterialDesign.MaterialDesignIcons.ViewDay;

                case MainMenuSelections.Schedule:
                    return MaterialDesign.MaterialDesignIcons.Schedule;

                case MainMenuSelections.Settings:
                    return MaterialDesign.MaterialDesignIcons.Settings;

                case MainMenuSelections.Years:
                    return MaterialDesign.MaterialDesignIcons.Class;

                default:
                    throw new NotImplementedException("Unknown MainMenuSelections enum value");
            }
        }

        private View RenderMenuItems()
        {
            var menuItems = new LinearLayout
            {
                Orientation = Orientation.Vertical,
                Margin = new Thickness(NookInsets.Left, 0, 0, 0)
            };
            foreach (var i in AvailableItems)
            {
                if (i == MainMenuSelections.Settings)
                {
                    continue;
                }

                bool isSelected = i == SelectedItem;
                if (isSelected && SelectedItem == MainMenuSelections.Classes && SelectedClass != null)
                {
                    isSelected = false;
                }
                Color foregroundColor = isSelected ?
                    Theme.Current.IsDarkTheme ? Theme.Current.AccentColor.Overlay(Theme.Current.ForegroundColor, 0.4) : Theme.Current.AccentColor
                    : Theme.Current.SubtleForegroundColor;

                var linearLayout = new LinearLayout
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new Border
                        {
                            Width = 3,
                            BackgroundColor = isSelected ? Theme.Current.AccentColor : Color.Transparent
                        },

                        new FontIcon
                        {
                            Glyph = MainMenuItemToGlyph(i),
                            FontSize = 18,
                            Color = foregroundColor,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(IsSidebarExpanded ? (Theme.Current.PageMargin - 9) : 0, 8, 0, 8)
                        }.LinearLayoutWeight(IsSidebarExpanded ? 0 : 1),

                        IsSidebarExpanded ? new TextBlock
                        {
                            Text = MainMenuItemToString(i),
                            TextColor = foregroundColor,
                            Margin = new Thickness(8, 8, 0, 9),
                            FontSize = 16,
                            FontWeight = FontWeights.SemiLight,
                            WrapText = false,
                            VerticalAlignment = VerticalAlignment.Center
                        }.LinearLayoutWeight(1) : null,

                        i == MainMenuSelections.Classes && IsSidebarExpanded ? new TransparentContentButton
                        {
                            Content = new FontIcon
                            {
                                Glyph = MaterialDesign.MaterialDesignIcons.Add,
                                FontSize = 16,
                                Color = foregroundColor,
                                Margin = new Thickness(12,0,12,0)
                            },
                            Click = () =>
                            {
                                AddClass(navigateToClassAfterAdd: true);
                            },
                            TooltipText = R.S("SchedulePage_ButtonAddClass.Content")
                        } : null
                    }
                };

                menuItems.Children.Add(new TransparentContentButton
                {
                    Content = linearLayout,
                    Click = () =>
                    {
                        SelectedItem = i;
                    },
                    Margin = new Thickness(6, 0, 0, 0),
                    BackgroundColor = isSelected ? Theme.Current.AccentColor.Opacity(0.2) : Color.Transparent,
                    CornerRadius = 6,
                    TooltipText = IsSidebarExpanded ? null : MainMenuItemToString(i)
                });

                if (i == MainMenuSelections.Classes)
                {
                    foreach (var c in Classes)
                    {
                        bool isClassSelected = SelectedItem == MainMenuSelections.Classes && c == SelectedClass;

                        menuItems.Children.Add(new TransparentContentButton
                        {
                            Margin = new Thickness(IsSidebarExpanded ? 24 : 6, 0, 0, 0),
                            CornerRadius = 6,
                            BackgroundColor = isClassSelected ? Theme.Current.AccentColor.Opacity(0.2) : Color.Transparent,
                            TooltipText = IsSidebarExpanded ? null : c.Name,
                            Content = new LinearLayout
                            {
                                Orientation = Orientation.Horizontal,
                                Children =
                                {
                                    new Border
                                    {
                                        Width = 3,
                                        BackgroundColor = isClassSelected ? ColorBytesHelper.ToColor(c.Color) : Color.Transparent
                                    },
                                    new Border
                                    {
                                        BackgroundColor = ColorBytesHelper.ToColor(c.Color),
                                        Width = 12,
                                        Height = 12,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        HorizontalAlignment = IsSidebarExpanded ? default : HorizontalAlignment.Center,
                                        CornerRadius = 6,
                                        Margin = new Thickness(IsSidebarExpanded ? (Theme.Current.PageMargin - 3 - 12) : 0, 6, 0, 6)
                                    }.LinearLayoutWeight(IsSidebarExpanded ? 0 : 1),
                                    IsSidebarExpanded ? new TextBlock
                                    {
                                        Text = c.Name,
                                        TextColor = isClassSelected ? foregroundColor : Theme.Current.SubtleForegroundColor,
                                        FontSize = 14,
                                        FontWeight = FontWeights.SemiLight,
                                        Margin = new Thickness(9,6,0,6),
                                        WrapText = false,
                                        VerticalAlignment = VerticalAlignment.Center
                                    }.LinearLayoutWeight(1) : null
                                }
                            },
                            Click = () =>
                            {
                                SelectClassWithinSemester(c);
                            }
                        }.AllowDropTaskOrEventOnClass(c));
                    }
                }
            }

            return menuItems;
        }

        private bool _isCompactMode = false;
        public bool IsCompactMode
        {
            get => _isCompactMode;
            set
            {
                if (_isCompactMode != value)
                {
                    SetProperty(ref _isCompactMode, value, nameof(IsCompactMode));
                    RefreshContentNookInsetsAndMargins();
                }
            }
        }

        private bool _isSidebarExpanded = NavigationManager.IsSidebarExpanded;
        public bool IsSidebarExpanded
        {
            get => _isSidebarExpanded;
            set
            {
                if (_isSidebarExpanded != value)
                {
                    NavigationManager.IsSidebarExpanded = value;
                    SetProperty(ref _isSidebarExpanded, value, nameof(IsSidebarExpanded));
                }
            }
        }

        /// <summary>
        /// Insets for the page content. The sidebar absorbs the left/bottom insets in full mode, and the bottom nav bar absorbs the bottom in compact mode.
        /// </summary>
        public Thickness ContentNookInsets => IsCompactMode
            ? new Thickness(NookInsets.Left, NookInsets.Top, NookInsets.Right, 0)
            : new Thickness(0, NookInsets.Top, NookInsets.Right, NookInsets.Bottom);

        public Thickness ContentMargins => IsCompactMode
            ? new Thickness(Theme.Current.SmallPageMargin + NookInsets.Left, Theme.Current.SmallPageMargin + NookInsets.Top, Theme.Current.SmallPageMargin + NookInsets.Right, 0)
            : new Thickness(Theme.Current.SmallPageMargin, Theme.Current.SmallPageMargin + NookInsets.Top, Theme.Current.SmallPageMargin + NookInsets.Right, Theme.Current.SmallPageMargin + NookInsets.Bottom);

        protected override void OnNookInsetsChanged()
        {
            RefreshContentNookInsetsAndMargins();
        }

        private void RefreshContentNookInsetsAndMargins()
        {
            (Content as ComponentViewModel)?.RefreshContentNookInsetsAndMargins();
        }

        public enum SyncStates
        {
            Syncing,
            UploadingImages,
            Done
        }

        private SyncStates _syncState = SyncStates.Done;
        public SyncStates SyncState
        {
            get { return _syncState; }
            set
            {
                if (value == SyncStates.Done && UploadImageProgress < 1 && UploadImageProgress > 0)
                {
                    value = SyncStates.UploadingImages;
                }

                SetProperty(ref _syncState, value, nameof(SyncState));
            }
        }

        public Guid CurrentLocalAccountId
        {
            get
            {
                if (CurrentAccount == null)
                    return Guid.Empty;

                return CurrentAccount.LocalAccountId;
            }
        }


        public AccountDataItem CurrentAccount { get; private set; }

        public Guid CurrentSemesterId { get; private set; }

        public ViewItemSemester CurrentSemester
        {
            get
            {
                if (ScheduleViewItemsGroup == null)
                    return null;

                return ScheduleViewItemsGroup.Semester;
            }
        }

        private MainMenuSelections GetInitialSelectedItem()
        {
            if (Classes != null && Classes.Count > 0)
            {
                return AvailableItems.First();
            }

            if (AvailableItems.Contains(MainMenuSelections.Schedule))
            {
                return MainMenuSelections.Schedule;
            }

            return AvailableItems.First();
        }

        /// <summary>
        /// Required to be a valid semester ID
        /// </summary>
        /// <param name="semesterId"></param>
        /// <returns></returns>
        public async Task SetCurrentSemester(Guid semesterId, bool alwaysNavigate = false, bool closeYearsPopup = true)
        {
            if (CurrentSemesterId == semesterId)
            {
                if (alwaysNavigate)
                {
                    // This is only called in case where we have a semester, so there'll always be available items
                    if (SelectedItem != GetInitialSelectedItem())
                    {
                        SelectedItem = GetInitialSelectedItem();
                    }

                    if (PowerPlannerApp.ShowYearsAsPopups && closeYearsPopup)
                    {
                        // We need to clear the Years page
                        Popups.Clear();
                    }
                }
                return;
            }
            
            await CurrentAccount.SetCurrentSemesterAsync(semesterId);

            CurrentSemesterId = semesterId;
            await OnSemesterChanged(); // Loads the classes
            UpdateAvailableItemsAndTriggerUpdateDisplay();

            if (AvailableItems.Any())
            {
                SelectedItem = GetInitialSelectedItem();
            }
            else
            {
                SelectedItem = null;
            }

            if (PowerPlannerApp.ShowYearsAsPopups && AvailableItems.Any() && closeYearsPopup)
            {
                // We need to clear the Years page
                Popups.Clear();
            }
        }

        private MainScreenViewModel(BaseViewModel parent, AccountDataItem account) : base(parent)
        {
            CurrentAccount = account;

            AccountDataStore.DataChangedEvent += new WeakEventHandler<DataChangedEvent>(AccountDataStore_DataChangedEvent).Handler;
            Sync.SyncQueued += new WeakEventHandler<SyncQueuedEventArgs>(Sync_SyncQueued).Handler;
            Sync.UploadImageProgress += new WeakEventHandler<UploadImageProgressEventArgs>(Sync_UploadImageProgress).Handler;

            base.PropertyChanged += MainScreenViewModel_PropertyChanged;

            // On iOS we need to refresh the widgets on launch
            if (VxPlatform.Current == Platform.iOS && account != null)
            {
                UpdateTileNotifications(account);
            }
        }

        private async void UpdateTileNotifications(AccountDataItem account)
        {
            try {
                var data = await AccountDataStore.Get(account.LocalAccountId);
                TilesExtension.Current?.UpdateTileNotificationsForAccountAsync(account, data);
            }
            catch {}
        }

        private double _uploadImageProgress;
        public double UploadImageProgress
        {
            get { return _uploadImageProgress; }
            set { SetProperty(ref _uploadImageProgress, value, nameof(UploadImageProgress)); }
        }

        private void Sync_UploadImageProgress(object sender, UploadImageProgressEventArgs e)
        {
            if (CurrentAccount == null)
            {
                return;
            }

            if (e.Account.LocalAccountId == CurrentAccount.LocalAccountId)
            {
                if (e.Progress >= 1)
                {
                    if (SyncState != SyncStates.Syncing)
                    {
                        DispatchAndUpdateSyncStateProperties(delegate
                        {
                            UploadImageProgress = 1;
                            SyncState = SyncStates.Done;
                        });
                    }
                    else
                    {
                        // Silently set upload image progress... a new sync operation is currently happening which takes priority
                        _uploadImageProgress = 1;
                    }
                }

                else
                {
                    if (SyncState != SyncStates.Syncing)
                    {
                        DispatchAndUpdateSyncStateProperties(delegate
                        {
                            SyncState = SyncStates.UploadingImages;
                            UploadImageProgress = e.Progress;
                        });
                    }
                    else
                    {
                        // Silently set image progress... a new sync operation is currently happening which takes priority
                        _uploadImageProgress = e.Progress;
                    }
                }
            }
        }

        private int _updateSyncStatesPropertiesOperation = 0;
        private void DispatchAndUpdateSyncStateProperties(Action action)
        {
            try
            {
                _updateSyncStatesPropertiesOperation++;
                int thisOperation = _updateSyncStatesPropertiesOperation;
                PortableDispatcher.GetCurrentDispatcher().Run(delegate
                {
                    try
                    {
                        if (_updateSyncStatesPropertiesOperation != thisOperation)
                        {
                            return;
                        }

                        action();
                    }
                    catch (Exception ex)
                    {
                        TelemetryExtension.Current?.TrackException(ex);
                    }
                });
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        private List<LoggedError> _unreadSyncErrors = new List<LoggedError>();

        private bool _hasSyncErrors;
        public bool HasSyncErrors
        {
            get { return _hasSyncErrors; }
            private set { SetProperty(ref _hasSyncErrors, value, nameof(HasSyncErrors)); }
        }

        private bool _isOffline;
        public bool IsOffline
        {
            get { return _isOffline; }
            private set { SetProperty(ref _isOffline, value, nameof(IsOffline)); }
        }

        private void SetSyncErrors(IEnumerable<LoggedError> errors)
        {
            HasSyncErrors = true;
            _unreadSyncErrors = new List<DataLayer.LoggedError>(errors);
        }

        private void ClearSyncErrors()
        {
            _unreadSyncErrors.Clear();
            HasSyncErrors = false;
        }

        public void ViewSyncErrors()
        {
            if (_unreadSyncErrors.Count == 0)
            {
                return;
            }

            ShowPopup(new SyncErrorsViewModel(this, _unreadSyncErrors.ToArray()));
        }

        public void SyncCurrentAccount()
        {
            if (CurrentAccount != null)
            {
                try
                {
                    var dontWait = PowerPlannerAppDataLibrary.SyncLayer.Sync.SyncAccountAsync(CurrentAccount);
                }

                catch { }
            }
        }

        private Task<SyncResult> _currSyncResultTask;
        private async void Sync_SyncQueued(object sender, SyncQueuedEventArgs e)
        {
            try
            {
                await Dispatcher.RunOrFallbackToCurrentThreadAsync(async delegate
                {
                    try
                    {
                        if (CurrentAccount != null && CurrentAccount.LocalAccountId == e.Account.LocalAccountId)
                        {
                            SyncState = SyncStates.Syncing;

                            _currSyncResultTask = e.ResultTask;

                            SyncResult result;

                            try
                            {
                                result = await e.ResultTask;
                            }

                            catch (OperationCanceledException) { result = null; }

                            // If this is still the task we're considering for intermediate, then we clear intermediate (if another was queued, it wouldn't match task)
                            if (_currSyncResultTask == e.ResultTask)
                            {
                                if (UploadImageProgress > 0 && UploadImageProgress < 1)
                                {
                                    SyncState = SyncStates.UploadingImages;
                                }
                                else
                                {
                                    SyncState = SyncStates.Done;
                                }
                            }
                            else
                                return;

                            // Canceled
                            if (result == null)
                                return;

                            else if (result.Error != null)
                            {
                                if (result.Error.Equals("Offline."))
                                {
                                    IsOffline = true;
                                    ClearSyncErrors();
                                }

                                else if (result.Error.Equals(PowerPlannerSending.SyncResponse.NO_ACCOUNT))
                                {
                                    IsOffline = false;
                                    SetSyncErrors(new LoggedError[] {
                                        new LoggedError("Online account deleted", "Your online account was deleted and no longer exists.")
                                    });
                                }

                                else
                                {
                                    IsOffline = false;
                                    SetSyncErrors(new LoggedError[] {
                                        new LoggedError("Sync Error", result.Error)
                                    });
                                }
                            }

                            else if (result.UpdateErrors != null && result.UpdateErrors.Count > 0)
                            {
                                IsOffline = false;
                                SetSyncErrors(result.UpdateErrors.Select(i => new LoggedError("Sync Item Error", i.Name + ": " + i.Message)));
                            }

                            else
                            {
                                // All good!
                                IsOffline = false;
                                ClearSyncErrors();
                            }
                        }
                    }

                    catch (Exception ex)
                    {
                        TelemetryExtension.Current?.TrackException(ex);
                    }
                });
            }

            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void ShowPopupUpdateCredentials(AccountDataItem account, UpdateCredentialsViewModel.UpdateTypes updateType = UpdateCredentialsViewModel.UpdateTypes.Normal)
        {
            ShowPopup(UpdateCredentialsViewModel.Create(this, account, updateType));
        }

        private void MainScreenViewModel_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(Content):
                    OnContentChanged();
                    break;
            }
        }

        private void OnContentChanged()
        {
            if (Content != null)
            {
                var selection = GetCurrentSelectionBasedOnContent();

                if (Content is ClassViewModel || Content is ClassesViewModel)
                {
                    UpdateSelectedClass();
                }

                if (selection != _selectedItem)
                {
                    _selectedItem = selection;
                    OnPropertyChanged(nameof(SelectedItem));
                }
            }
        }

        private void UpdateSelectedClass()
        {
            if (Content is ClassViewModel)
            {
                ClassViewModel viewModel = Content as ClassViewModel;

                SelectedClass = Classes.FirstOrDefault(i => i.Identifier == viewModel.ClassId);
            }

            else if (Content is ClassesViewModel)
            {
                SelectedClass = null;
            }
        }

        private static Dictionary<Type, MainMenuSelections> ContentTypesToMenuSelections = new Dictionary<Type, MainMenuSelections>()
        {
            { typeof(CalendarViewModel), MainMenuSelections.Calendar },
            { typeof(DayViewModel), MainMenuSelections.Day },
            { typeof(AgendaViewModel), MainMenuSelections.Agenda },
            { typeof(ScheduleViewModel), MainMenuSelections.Schedule },
            { typeof(ClassViewModel), MainMenuSelections.Classes },
            { typeof(ClassesViewModel), MainMenuSelections.Classes },
            { typeof(YearsViewModel), MainMenuSelections.Years },
            { typeof(SettingsViewModel), MainMenuSelections.Settings },
            { typeof(SettingsListViewModel), MainMenuSelections.Settings },
            { typeof(ClassWhatIfViewModel), MainMenuSelections.Classes }
        };

        private MainMenuSelections GetCurrentSelectionBasedOnContent()
        {
            if (Content == null)
                throw new NullReferenceException("Content was null");

            if (!ContentTypesToMenuSelections.ContainsKey(Content.GetType()))
            {
                throw new KeyNotFoundException("Please register this content type for menu item selection");
            }

            return ContentTypesToMenuSelections[Content.GetType()];
        }

        public static async Task<MainScreenViewModel> LoadAsync(BaseViewModel parent, AccountDataItem account, bool syncAccount = true)
        {
            if (account == null)
                throw new ArgumentNullException("account");

            MainScreenViewModel model = new MainScreenViewModel(parent, account);

            if (account.CurrentSemesterId != Guid.Empty)
            {
                // Check that semester is valid
                if (await CheckThatSemesterIsValidAsync(account.LocalAccountId, account.CurrentSemesterId))
                {
                    model.CurrentSemesterId = account.CurrentSemesterId;
                    await model.OnSemesterChanged(); // Loads the classes
                }
            }

            // If no current semester, see if they have semesters, and if they only have one, select it
            if (model.CurrentSemesterId == Guid.Empty)
            {
                var semesterIds = await GetSemestersAsync(account.LocalAccountId);
                if (semesterIds.Length == 1)
                {
                    await account.SetCurrentSemesterAsync(semesterIds[0]);
                    model.CurrentSemesterId = semesterIds[0];
                    await model.OnSemesterChanged(); // Loads the classes

                    TelemetryExtension.Current?.TrackEvent("NoCurrentSemester_AutoSelected");
                }
                else
                {
                    TelemetryExtension.Current?.TrackEvent("NoCurrentSemester", new Dictionary<string, string>()
                    {
                        { "Semesters", semesterIds.Length.ToString() }
                    });
                }
            }

            model.updateAvailableItems();

            MainMenuSelections? selectedItem = null;

            if (model.AvailableItems.Contains(NavigationManager.MainMenuSelection))
                selectedItem = NavigationManager.MainMenuSelection;
            else if (model.AvailableItems.Any())
            {
                selectedItem = model.AvailableItems.First();
            }

#if DEBUG
            if (VxTestingGroundViewModel.ShowTestingGround)
            {
                selectedItem = MainMenuSelections.Settings;
            }
#endif

            if (!PowerPlannerApp.ShowClassesAsPopups && selectedItem.GetValueOrDefault() == NavigationManager.MainMenuSelections.Classes && model.Classes != null)
            {
                var c = model.Classes.FirstOrDefault(i => NavigationManager.ClassSelection == i.Identifier);
                if (c != null)
                {
                    await model.SelectClass(c.Identifier);
                }
                else
                {
                    model.SelectedItem = selectedItem;
                }
            }
            else
            {
                model.SelectedItem = selectedItem;
            }

            try
            {
                if (syncAccount)
                {
                    var dontWait = Sync.SyncAccountAsync(account);
                }
            }

            catch { }

            return model;
        }

        private static async Task<bool> CheckThatSemesterIsValidAsync(Guid localAccountId, Guid semesterId)
        {
            return await Task.Run(async delegate
            {
                return await CheckThatSemesterIsValidBlocking(localAccountId, semesterId);
            });
        }

        private static async Task<bool> CheckThatSemesterIsValidBlocking(Guid localAccountId, Guid semesterId)
        {
            var dataStore = await AccountDataStore.Get(localAccountId);

            using (await Locks.LockDataForReadAsync())
            {
                return dataStore.SemesterExists(semesterId);
            }
        }

        private static async Task<Guid[]> GetSemestersAsync(Guid localAccountId)
        {
            return await Task.Run(async delegate
            {
                return await GetSemestersBlocking(localAccountId);
            });
        }

        private static async Task<Guid[]> GetSemestersBlocking(Guid localAccountId)
        {
            var dataStore = await AccountDataStore.Get(localAccountId);

            using (await Locks.LockDataForReadAsync())
            {
                return dataStore.GetSemesters().Select(i => i.Identifier).ToArray();
            }
        }

        private async void AccountDataStore_DataChangedEvent(object sender, DataChangedEvent e)
        {
            lock (_changedItemListeners)
            {
                for (int i = 0; i < _changedItemListeners.Count; i++)
                {
                    IDataChangeListener listener;
                    _changedItemListeners[i].TryGetTarget(out listener);

                    if (listener == null)
                    {
                        _changedItemListeners.RemoveAt(i);
                        i--;
                    }

                    else
                    {
                        listener.HandleDataChangedEvent(e);
                    }
                }
            }

            // If there's no semester right now, nothing needs changing
            if (CurrentSemesterId == Guid.Empty)
                return;

            // If the changes are for this account
            if (e.LocalAccountId == CurrentLocalAccountId)
            {
                try
                {
                    // We fall back to current thread since the view model should remain correct even
                    // if the view is disconnected.
                    await Dispatcher.RunOrFallbackToCurrentThreadAsync(async delegate
                    {
                        try
                        {
                            // If this semester was deleted
                            if (e.DeletedItems.Contains(CurrentSemesterId))
                            {
                                await SetCurrentSemester(Guid.Empty);
                                return;
                            }
                        }
                        catch (Exception ex)
                        {
                            TelemetryExtension.Current?.TrackException(ex);
                        }
                    });
                }

                catch (Exception ex)
                {
                    TelemetryExtension.Current?.TrackException(ex);
                }
            }
        }

        private List<WeakReference<IDataChangeListener>> _changedItemListeners = new List<WeakReference<IDataChangeListener>>();

        public ChangedItemListener ListenToItem(Guid identifier)
        {
            var listener = new ChangedItemListener(CurrentLocalAccountId, identifier, Dispatcher);
            _changedItemListeners.Add(new WeakReference<IDataChangeListener>(listener));
            return listener;
        }

        public ItemsEditedLocallyListener<T> ListenToLocalEditsFor<T>() where T : BaseDataItem
        {
            var listener = new ItemsEditedLocallyListener<T>(CurrentLocalAccountId);
            _changedItemListeners.Add(new WeakReference<IDataChangeListener>(listener));
            return listener;
        }

        public interface IDataChangeListener
        {
            void HandleDataChangedEvent(DataChangedEvent e);
        }

        public class ItemsEditedLocallyListener<T> : IDataChangeListener where T : BaseDataItem
        {
            /// <summary>
            /// Note that this does NOT run on the UI thread
            /// </summary>
            public event EventHandler<Guid[]> ChangedItems;
            private Guid _localAccountId;

            public ItemsEditedLocallyListener(Guid accountId)
            {
                _localAccountId = accountId;
            }

            public void HandleDataChangedEvent(DataChangedEvent e)
            {
                if (e.LocalAccountId == _localAccountId && e.WasLocalChanges)
                {
                    var changedItems = e.NewItems.Union(e.EditedItems).OfType<T>().Select(i => i.Identifier).ToArray();
                    if (changedItems.Length > 0 && ChangedItems != null)
                    {
                        ChangedItems.Invoke(this, changedItems);
                    }
                }
            }
        }

        public class ChangedItemListener : IDataChangeListener
        {
            public event EventHandler Deleted;
            private Guid _localAccountId;
            private Guid _identifier;
            private PortableDispatcher _dispatcher;

            public ChangedItemListener(Guid accountId, Guid identifier, PortableDispatcher dispatcher)
            {
                _localAccountId = accountId;
                _identifier = identifier;
                _dispatcher = dispatcher;
            }

            public void HandleDataChangedEvent(DataChangedEvent e)
            {
                if (e.LocalAccountId == _localAccountId)
                {
                    if (e.DeletedItems.Contains(_identifier))
                    {
                        _dispatcher.Run(delegate
                        {
                            Deleted?.Invoke(this, new EventArgs());
                        });
                    }
                }
            }
        }

        private void UpdateAvailableItemsAndTriggerUpdateDisplay()
        {
            updateAvailableItems();
        }

        //void Data_OnChangesDone(object sender, EventArgs e)
        //{
        //    updateAvailableItems();

        //    //if there's currently a selected class, we'll make sure it's valid
        //    if (SelectedClass != null)
        //    {
        //        //if the class is no longer in the active semester, be sure to clear it (might have been deleted)
        //        if (Store.Data.ActiveSemester == null || !Store.Data.ActiveSemester.Classes.Contains(SelectedClass))
        //            SelectedClass = null;
        //    }
        //}

        private NavigationManager.MainMenuSelections? _selectedItem;
        /// <summary>
        /// Will log the user out if LogIn is selected. Will set active semester to null if Years is selected.
        /// </summary>
        public NavigationManager.MainMenuSelections? SelectedItem
        {
            get
            {
                return _selectedItem;
            }
            set
            {
                // The actual property will be written when the page content changes
                if (value != null)
                    setSelectedItem(value.Value);
            }
        }

        private ViewItemClass _selectedClass;
        public ViewItemClass SelectedClass
        {
            get
            {
                if (Classes.Contains(_selectedClass))
                    return _selectedClass;

                return null;
            }

            private set { SetProperty(ref _selectedClass, value, "SelectedClass"); }
        }

        /// <summary>
        /// Selects the class, or if not found, searches all the semesters and switches to that semester in order to select the class
        /// </summary>
        /// <param name="classId"></param>
        /// <returns></returns>
        public async Task<bool> SelectClass(Guid classId)
        {
            if (classId == Guid.Empty)
                return false;

            // If there's no classes, or none matched, we need to check other semesters
            if (Classes == null || !Classes.Any(i => i.Identifier == classId))
            {
                var data = await AccountDataStore.Get(CurrentLocalAccountId);

                // Otherwise we have to see what semester this class might be in...
                Guid semesterId = await data.GetSemesterIdForClassAsync(classId);

                if (semesterId == Guid.Empty)
                    return false;

                await SetCurrentSemester(semesterId);
            }


            // Now try selecting the class
            if (Classes != null)
            {
                return SelectClassWithoutLoading(classId, false);
            }

            return false;
        }

        public void KeepBackStack()
        {
            _shouldKeepBackStack = true;
        }

        private bool _shouldKeepBackStack;

        /// <summary>
        /// Call this once when navigating. Calling this resets it to false.
        /// </summary>
        /// <returns></returns>
        public bool ShouldKeepBackStack()
        {
            if (_shouldKeepBackStack)
            {
                _shouldKeepBackStack = false;
                return true;
            }

            return false;
        }

        private bool SelectClassWithoutLoading(Guid classId, bool allowGoingBack)
        {
            if (Classes == null)
                return false;

            ViewItemClass c;

            if (classId == Guid.Empty)
                c = null;
            else
            {
                c = Classes.FirstOrDefault(i => i.Identifier == classId);
                if (c == null)
                    return false;
            }
            
            NavigationManager.ClassSelection = classId;

            if (c != null)
            {
                if (PowerPlannerApp.ShowClassesAsPopups)
                {
                    ViewClass(c);
                }
                else
                {
                    SetContent(new ClassViewModel(this, CurrentLocalAccountId, classId, DateTime.Today, CurrentSemester)
                    {
                        InitialPage = ClassViewModel.LastSelectedPage
                    }, preserveBack: allowGoingBack);
                }
            }
            else
            {
                SetContent(new ClassesViewModel(this));
            }
            return true;
        }

        public void SelectClassWithinSemester(ViewItemClass classToSelect, bool allowGoingBack = false)
        {
            if (classToSelect == null)
                SelectClassWithoutLoading(Guid.Empty, allowGoingBack);
            else
                SelectClassWithoutLoading(classToSelect.Identifier, allowGoingBack);
        }

        private void setSelectedItem(NavigationManager.MainMenuSelections value, bool preserveBack = false)
        {
            if (!AvailableItems.Contains(value))
            {
                return;
            }

            // If already selected, do nothing
            if (value == SelectedItem)
            {
                if (value == MainMenuSelections.Classes && SelectedClass != null)
                {
                    // Clear selected class
                    SelectClassWithinSemester(null);
                }
                return;   
            }

            NavigationManager.MainMenuSelection = value;

            updateAvailableItems();

            try
            {
                switch (value)
                {
                    case NavigationManager.MainMenuSelections.Calendar:
                        SetContent(new CalendarViewModel(this, CurrentLocalAccountId, CurrentSemester), preserveBack);
                        break;

                    case NavigationManager.MainMenuSelections.Day:
                        SetContent(new DayViewModel(this, CurrentLocalAccountId, CurrentSemester), preserveBack);
                        break;

                    case NavigationManager.MainMenuSelections.Agenda:
                        SetContent(new AgendaViewModel(this, CurrentLocalAccountId, CurrentSemester, DateTime.Today), preserveBack);
                        break;

                    case MainMenuSelections.Schedule:
                        SetContent(new ScheduleViewModel(this), preserveBack);
                        break;

                    case MainMenuSelections.Classes:

                        if (this.SelectedClass != null)
                            SetContent(new ClassViewModel(this, CurrentLocalAccountId, SelectedClass.Identifier, DateTime.Today, CurrentSemester), preserveBack);
                        else
                            SetContent(new ClassesViewModel(this), preserveBack);

                        break;

                    case MainMenuSelections.Years:
                        SetContent(new YearsViewModel(this), preserveBack);
                        break;

                    case MainMenuSelections.Settings:
                        if (PowerPlannerApp.ShowSettingsPagesAsPopups)
                            SetContent(new SettingsListViewModel(this), preserveBack);
                        else
                            SetContent(new SettingsViewModel(this), preserveBack);
                        break;
                }
            }
            catch (SemesterNotFoundException ex)
            {
                // Should rarely happen
                TelemetryExtension.Current?.TrackEvent("SemesterNotFound", new Dictionary<string, string>
                {
                    { "Method", "MainScreenViewModel.setSelectedItem" },
                    { "Message", ex.Message },
                    { "StackTrace", ex.StackTrace }
                });

                _ = SetCurrentSemester(Guid.Empty);
            }
        }

        private EventHandler<DataChangedEvent> _scheduleChangesOccurredHandler;
        private async Task OnSemesterChanged()
        {
            // Null this out so that when we set the item for the new semester, it loads
            _selectedItem = null;

            // Restore the default stored items
            NavigationManager.RestoreDefaultMemoryItems();

            // Disconnect the previous
            if (ScheduleViewItemsGroup != null)
            {
                Classes.EndMakeThisACopyOf(ScheduleViewItemsGroup.Classes);
                if (_scheduleChangesOccurredHandler != null)
                {
                    ScheduleViewItemsGroup.OnChangesOccurred -= _scheduleChangesOccurredHandler;
                }
                ScheduleViewItemsGroup = null;
            }

            // Clear the current classes
            Classes.Clear();

            // If there's believed to be a semester (although that semester may not exist, this simply means Guid isn't empty)
            if (!hasNoSemester())
            {
                // Load the classes/schedules
                try
                {
                    ScheduleViewItemsGroup = await ScheduleViewItemsGroup.LoadAsync(this.CurrentLocalAccountId, this.CurrentSemesterId);
                }
                catch (SemesterNotFoundException)
                {
                    // Semester didn't actually exist
                    CurrentSemesterId = Guid.Empty;
                    return;
                }

                // Change the default date

                // If semester has already ended
                if (!PowerPlannerSending.DateValues.IsUnassigned(CurrentSemester.End) && DateTime.SpecifyKind(CurrentSemester.End, DateTimeKind.Local).Date < DateTime.Today)
                {
                    NavigationManager.SetDisplayMonth(DateTime.SpecifyKind(CurrentSemester.End, DateTimeKind.Local), preserveForever: true);
                    NavigationManager.SetSelectedDate(DateTime.SpecifyKind(CurrentSemester.End, DateTimeKind.Local), preserveForever: true);
                }

                // If semester hasn't started yet
                else if (!PowerPlannerSending.DateValues.IsUnassigned(CurrentSemester.Start) && DateTime.SpecifyKind(CurrentSemester.Start, DateTimeKind.Local).Date > DateTime.Today)
                {
                    NavigationManager.SetDisplayMonth(DateTime.SpecifyKind(CurrentSemester.Start, DateTimeKind.Local), preserveForever: true);
                    NavigationManager.SetSelectedDate(DateTime.SpecifyKind(CurrentSemester.Start, DateTimeKind.Local), preserveForever: true);
                }

                // Make this a copy of the Classes list
                Classes.MakeThisACopyOf(ScheduleViewItemsGroup.Classes);

                if (_scheduleChangesOccurredHandler == null)
                {
                    _scheduleChangesOccurredHandler = new WeakEventHandler<DataChangedEvent>(ViewModelSchedule_OnChangesOccurred).Handler;
                }
                ScheduleViewItemsGroup.OnChangesOccurred += _scheduleChangesOccurredHandler;
            }
        }

        private void ViewModelSchedule_OnChangesOccurred(object sender, DataChangedEvent e)
        {
            UpdateAvailableItemsAndTriggerUpdateDisplay();
        }

        #region ItemLists

        private static readonly NavigationManager.MainMenuSelections[] DEFAULT_ITEMS = new NavigationManager.MainMenuSelections[]
        {
            NavigationManager.MainMenuSelections.Calendar,
            NavigationManager.MainMenuSelections.Day,
            NavigationManager.MainMenuSelections.Agenda,
            NavigationManager.MainMenuSelections.Schedule,
            NavigationManager.MainMenuSelections.Classes,
            NavigationManager.MainMenuSelections.Years,
            NavigationManager.MainMenuSelections.Settings
        };

        private static MainMenuSelections[] GetDefaultItems()
        {
            return DEFAULT_ITEMS;
        }

        private static readonly NavigationManager.MainMenuSelections[] SELECTING_SEMESTER_ITEMS = new NavigationManager.MainMenuSelections[]
        {
            NavigationManager.MainMenuSelections.Years,
            NavigationManager.MainMenuSelections.Settings
        };

        #endregion

        private bool hasNoSemester()
        {
            return CurrentSemesterId == Guid.Empty;
        }

        private bool hasNoClasses()
        {
            return hasNoSemester() || Classes.Count == 0;
        }

        private ObservableCollection<NavigationManager.MainMenuSelections> _availableItems = new ObservableCollection<NavigationManager.MainMenuSelections>(GetDefaultItems());
        public ObservableCollection<NavigationManager.MainMenuSelections> AvailableItems
        {
            get { return _availableItems; }
        }

        public ScheduleViewItemsGroup ScheduleViewItemsGroup { get; private set; }

        public MyObservableList<ViewItemClass> Classes { get; private set; } = new MyObservableList<ViewItemClass>();

        /// <summary>
        /// Restores the dates to today, etc.
        /// </summary>
        private void restoreDefaultMemoryItems()
        {
            NavigationManager.RestoreDefaultMemoryItems();
        }

        /// <summary>
        /// Does not modify the current SelectedItem
        /// </summary>
        /// <returns></returns>
        private bool updateAvailableItems()
        {
            // if they haven't picked a semester, we MUST display selecting semester options
            if (hasNoSemester())
            {
                _selectedClass = null;

                if (makeAvailableItemsLike(SELECTING_SEMESTER_ITEMS))
                    restoreDefaultMemoryItems();
            }

            else
                makeAvailableItemsLike(GetDefaultItems());

            return false;
        }

        /// <summary>
        /// Returns true if changes were made
        /// </summary>
        /// <param name="desired"></param>
        /// <returns></returns>
        private bool makeAvailableItemsLike(params NavigationManager.MainMenuSelections[] desired)
        {
            var desiredList = new List<MainMenuSelections>(desired);

            if (PowerPlannerApp.UseUnifiedCalendarDayTabItem)
            {
                desiredList.Remove(MainMenuSelections.Day);
            }

            if (PowerPlannerApp.ShowYearsAsPopups)
            {
                desiredList.Remove(MainMenuSelections.Years);
            }

            bool answer = IListExtensions.MakeListLike(_availableItems, desiredList);

            if (PowerPlannerApp.ShowYearsAsPopups && !AvailableItems.Any() && Popups.Count == 0)
            {
                OpenYears();
            }

            return answer;
        }

        public void SetContent(BaseViewModel viewModel, bool preserveBack = false)
        {
            if (preserveBack)
                base.Navigate(viewModel);
            else
            {
                base.ClearBackStack();
                base.Replace(viewModel);
            }
        }

        public Task SaveChanges(DataChanges changes)
        {
            return PowerPlannerApp.Current.SaveChanges(CurrentAccount, changes);
        }

        public void AddClass(bool navigateToClassAfterAdd = false, Action<DataLayer.DataItems.DataItemClass> onClassAddedAction = null)
        {
            try
            {
                if (Classes == null)
                {
                    throw new InvalidOperationException("Classes list was null");
                }

                if (CurrentSemesterId == Guid.Empty)
                {
                    throw new InvalidOperationException("CurrentSemesterId was empty");
                }

                ShowPopup(AddClassViewModel.CreateForAdd(this, new AddClassViewModel.AddParameter()
                {
                    Classes = Classes.ToArray(),
                    SemesterIdentifier = CurrentSemesterId,
                    NavigateToClassAfterAdd = navigateToClassAfterAdd,
                    OnClassAddedAction = onClassAddedAction
                }));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void EditClass(ViewItemClass c)
        {
            try
            {
                ShowPopup(AddClassViewModel.CreateForEdit(this, c));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void ShowChat()
        {
            try
            {
                if (_chatViewModelState == null)
                {
                    _chatViewModelState = new ChatViewModelState(this);
                }

                ShowPopup(new ChatViewModel(this, _chatViewModelState));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void ShowItem(ViewItemTaskOrEvent item)
        {
            try
            {
                ShowPopup(ViewTaskOrEventViewModel.Create(this, item));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public async Task<bool> ShowTaskOrEventAsync(Guid itemId)
        {
            try
            {
                var semesterItems = SemesterItemsViewGroup.Load(CurrentLocalAccountId, CurrentSemester);
                await semesterItems.LoadingTask;
                var item = semesterItems.Items.OfType<ViewItemTaskOrEvent>().FirstOrDefault(i => i.Identifier == itemId);
                if (item != null)
                {
                    ShowItem(item);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
                return false;
            }
        }

        public async Task<bool> ShowHolidayAsync(Guid itemId)
        {
            try
            {
                var semesterItems = SemesterItemsViewGroup.Load(CurrentLocalAccountId, CurrentSemester);
                await semesterItems.LoadingTask;
                var item = semesterItems.Items.OfType<ViewItemHoliday>().FirstOrDefault(i => i.Identifier == itemId);
                if (item != null)
                {
                    ViewHoliday(item);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
                return false;
            }
        }

        public void EditTaskOrEvent(ViewItemTaskOrEvent item)
        {
            try
            {
                ShowPopup(AddTaskOrEventViewModel.CreateForEdit(this, new AddTaskOrEventViewModel.EditParameter()
                {
                    Item = item
                }));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void DuplicateAndEditTaskOrEvent(ViewItemTaskOrEvent item)
        {
            try
            {
                ShowPopup(AddTaskOrEventViewModel.CreateForClone(this, new AddTaskOrEventViewModel.CloneParameter()
                {
                    Item = item,
                    Classes = Classes.ToArray()
                }));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        /// /// <summary>
        /// Duplicates a Task or Event
        /// </summary>
        /// <param name="item">The task or event being duplicated</param>
        /// <param name="date">The date the task or event should be copied to. Defaults to same date as item</param>
        /// <param name="weightCategoryIdentifier">The weight the task or event should be copied to. Defaults to same weight as item</param>
        public async void DuplicateTaskOrEvent(ViewItemTaskOrEvent item, DateTime? date = null, Guid? weightCategoryIdentifier = null, Guid? classIdentifier = null)
        {
            try
            {
                DataChanges changes = new DataChanges();
                DateTime now = DateTime.UtcNow;

                DataItemMegaItem copiedDataItem = (DataItemMegaItem)item.DataItem.Clone();
                copiedDataItem.Identifier = await PowerPlannerApp.Current.NewGuidForCurrentAccountAsync(); // Create new Guid
                copiedDataItem.DateCreated = now;   // The copy was created now
                copiedDataItem.Updated = now;       // The copy was created now
                copiedDataItem.Date = date ?? copiedDataItem.Date;  // If date is defined, set it
                copiedDataItem.WeightCategoryIdentifier = weightCategoryIdentifier ?? copiedDataItem.WeightCategoryIdentifier; // If weight is defined, set it
                copiedDataItem.UpperIdentifier = classIdentifier ?? copiedDataItem.UpperIdentifier; // If class is defined, set it

                changes.Add(copiedDataItem);

                await PowerPlannerApp.Current.SaveChanges(changes);
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        /// /// <summary>
        /// Duplicates a grade
        /// </summary>
        /// <param name="item">The grade being duplicated</param>
        /// <param name="date">The date the grade should be copied to. Defaults to same date as item</param>
        /// <param name="weightCategoryIdentifier">The weight the grade should be copied to. Defaults to same weight as item</param>
        public async void DuplicateGrade(ViewItemGrade item, DateTime? date = null, Guid? weightCategoryIdentifier = null)
        {
            try
            {
                DataChanges changes = new DataChanges();
                DateTime now = DateTime.UtcNow;

                DataItemGrade copiedDataItem = (DataItemGrade)item.DataItem.Clone();
                copiedDataItem.Identifier = await PowerPlannerApp.Current.NewGuidForCurrentAccountAsync(); // Create new Guid
                copiedDataItem.DateCreated = now;   // The copy was created now
                copiedDataItem.Updated = now;       // The copy was created now
                copiedDataItem.Date = date ?? copiedDataItem.Date;  // If date is defined, set it
                copiedDataItem.UpperIdentifier = weightCategoryIdentifier ?? copiedDataItem.UpperIdentifier; // If weight is defined, set it

                changes.Add(copiedDataItem);

                await PowerPlannerApp.Current.SaveChanges(changes);
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public async void ConvertTaskOrEventType(ViewItemTaskOrEvent item, BaseViewModel viewModel = null)
        {
            await BaseMainScreenViewModelDescendant.TryHandleUserInteractionAsync(viewModel ?? this, "ChangeItemType", async (cancellationToken) =>
            {
                DataItemMegaItem dataItem = new DataItemMegaItem()
                {
                    Identifier = item.Identifier
                };

                PowerPlannerSending.MegaItemType newMegaItemType;

                switch ((item.DataItem as DataItemMegaItem).MegaItemType)
                {
                    case PowerPlannerSending.MegaItemType.Task:
                        newMegaItemType = PowerPlannerSending.MegaItemType.Event;
                        break;

                    case PowerPlannerSending.MegaItemType.Homework:
                        newMegaItemType = PowerPlannerSending.MegaItemType.Exam;
                        break;

                    case PowerPlannerSending.MegaItemType.Event:
                        newMegaItemType = PowerPlannerSending.MegaItemType.Task;
                        break;

                    case PowerPlannerSending.MegaItemType.Exam:
                        newMegaItemType = PowerPlannerSending.MegaItemType.Homework;
                        break;

                    default:
                        throw new NotImplementedException();
                }

                dataItem.MegaItemType = newMegaItemType;

                DataChanges editChanges = new DataChanges();
                editChanges.Add(dataItem);
                await PowerPlannerApp.Current.SaveChanges(editChanges);

                TelemetryExtension.Current?.TrackEvent("ConvertedItemType");

            }, "Failed to change item type. Your error has been reported.");
        }

        public void SetTaskPercentComplete(ViewItemTaskOrEvent task, double percentComplete)
        {
            if (task == null || task.PercentComplete == percentComplete || task.Type != TaskOrEventType.Task)
            {
                return;
            }

            BaseMainScreenViewModelDescendant.TryStartDataOperationAndThenNavigate(delegate
            {
                DataChanges changes = new DataChanges();

                changes.Add(new DataItemMegaItem()
                {
                    Identifier = task.Identifier,
                    PercentComplete = percentComplete
                });

                return PowerPlannerApp.Current.SaveChanges(changes);

            }, delegate
            {
                if (percentComplete == 1)
                {
                    if (CurrentAccount.IsSoundEffectsEnabled)
                    {
                        SoundsExtension.Current?.TryPlayTaskCompletedSound();
                    }

                    try
                    {
                        // Don't prompt for non-class tasks
                        if (!task.Class.IsNoClassClass)
                        {
                            BareSnackbar.Make(PowerPlannerResources.GetString("String_TaskCompleted"), PowerPlannerResources.GetString("String_AddGrade"), delegate { AddGradeAfterCompletingTask(task); }).Show();
                        }
                    }
                    catch (Exception ex)
                    {
                        TelemetryExtension.Current?.TrackException(ex);
                    }
                }
            });
        }

        private async void AddGradeAfterCompletingTask(ViewItemTaskOrEvent task)
        {
            try
            {
                TelemetryExtension.Current?.TrackEvent("ClickedSnackbarAddGrade");

                // We need to load the class with the weight categories
                var ViewItemsGroupClass = await ClassViewItemsGroup.LoadAsync(CurrentLocalAccountId, task.Class.Identifier, DateTime.Today, CurrentSemester);

                ViewItemsGroupClass.LoadTasksAndEvents();
                ViewItemsGroupClass.LoadGrades();
                await ViewItemsGroupClass.LoadTasksAndEventsTask;
                await ViewItemsGroupClass.LoadGradesTask;

                var loadedTask = ViewItemsGroupClass.Tasks.FirstOrDefault(i => i.Identifier == task.Identifier);
                if (loadedTask == null)
                {
                    ViewItemsGroupClass.ShowPastCompletedTasks();
                    await ViewItemsGroupClass.LoadPastCompleteTasksAndEventsTask;

                    loadedTask = ViewItemsGroupClass.PastCompletedTasks.FirstOrDefault(i => i.Identifier == task.Identifier);
                    if (loadedTask == null)
                    {
                        return;
                    }
                }

                var viewModel = ViewTaskOrEventViewModel.CreateForUnassigned(this, loadedTask);
                viewModel.AddGrade(showViewGradeSnackbarAfterSaving: SelectedItem != NavigationManager.MainMenuSelections.Classes); // Don't show view grades when already on class page
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public void EditGrade(BaseViewItemMegaItem grade, bool whatIf = false)
        {
            try
            {
                ShowPopup(AddGradeViewModel.CreateForEdit(this, new AddGradeViewModel.EditParameter()
                {
                    Item = grade,
                    IsInWhatIfMode = whatIf
                }));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public Task DeleteItem(BaseViewItem item)
        {
            return DeleteItem(item.Identifier);
        }

        public async Task DeleteItem(Guid identifier)
        {
            DataChanges changes = new DataChanges();
            changes.DeleteItem(identifier);

            await PowerPlannerApp.Current.SaveChanges(changes);
        }

        public void ViewHoliday(ViewItemHoliday holiday)
        {
            try
            {
                this.ShowPopup(AddHolidayViewModel.CreateForEdit(this, holiday));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        /// <summary>
        /// Only should be called from devices that don't show Years in the tab items (Android/iOS)
        /// </summary>
        public void OpenYears()
        {
            try
            {
                if (!PowerPlannerApp.ShowYearsAsPopups)
                {
                    throw new InvalidOperationException("If you're using this, you should have set DoNotShowYearsInTabItems to true");
                }

                ShowPopup(new YearsViewModel(this));
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        /// <summary>
        /// Works from all devices
        /// </summary>
        public void OpenOrShowYears()
        {
            if (PowerPlannerApp.ShowYearsAsPopups)
            {
                OpenYears();
            }
            else
            {
                setSelectedItem(MainMenuSelections.Years, preserveBack: true);
            }
        }

        public void ViewClass(ViewItemClass c, ClassViewModel.ClassPages? initialPage = null)
        {
            if (PowerPlannerApp.ShowClassesAsPopups)
            {
                OpenClassAsPopup(c, initialPage ?? ClassViewModel.LastSelectedPage);
            }
            else
            {
                Navigate(new ClassViewModel(this, CurrentLocalAccountId, c.Identifier, DateTime.Today, CurrentSemester)
                {
                    InitialPage = initialPage ?? ClassViewModel.LastSelectedPage
                });
            }
        }

        public async void CancelScheduleOccurrence(ViewItemSchedule s, DateOnly date)
        {
            try
            {
                if (s.VEvent.ExcludedDates.Contains(date))
                {
                    return;
                }

                var updatedVEvent = s.VEvent.Clone();
                updatedVEvent.ExcludedDates = updatedVEvent.ExcludedDates.Append(date).ToArray();

                await HandleUserInteractionAsync("CancelScheduleOccurrence", async (cancellationToken) =>
                {
                    DataChanges changes = new DataChanges();
                    changes.Add(new DataItemSchedule()
                    {
                        Identifier = s.Identifier,
                        Details = Serialization.PowerPlannerJson.Serialize(updatedVEvent)
                    });
                    await PowerPlannerApp.Current.SaveChanges(changes);
                });
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        public async void RestoreScheduleOccurrence(ViewItemSchedule s, DateOnly date)
        {
            try
            {
                if (!s.VEvent.ExcludedDates.Contains(date))
                {
                    return;
                }

                var updatedVEvent = s.VEvent.Clone();
                updatedVEvent.ExcludedDates = updatedVEvent.ExcludedDates.Where(d => d != date).ToArray();

                await HandleUserInteractionAsync("RestoreScheduleOccurrence", async (cancellationToken) =>
                {
                    DataChanges changes = new DataChanges();
                    changes.Add(new DataItemSchedule()
                    {
                        Identifier = s.Identifier,
                        Details = Serialization.PowerPlannerJson.Serialize(updatedVEvent)
                    });
                    await PowerPlannerApp.Current.SaveChanges(changes);
                });
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        private void OpenClassAsPopup(ViewItemClass c, ClassViewModel.ClassPages? initialPage = null)
        {
            try
            {
                if (!PowerPlannerApp.ShowClassesAsPopups)
                {
                    throw new InvalidOperationException("If you're using this, you should have set ShowClassesAsPopups to true");
                }

                if (c == null)
                {
                    throw new ArgumentNullException(nameof(c));
                }

                if (CurrentSemester == null)
                {
                    throw new InvalidOperationException("CurrentSemester was null");
                }

                ShowPopup(new ClassViewModel(this, CurrentLocalAccountId, c.Identifier, DateTime.Today, CurrentSemester)
                {
                    InitialPage = initialPage
                });
            }
            catch (Exception ex)
            {
                TelemetryExtension.Current?.TrackException(ex);
            }
        }

        /// <summary>
        /// Note that you still must await the LoadingTask within the answer if you want the Items to be populated.
        /// </summary>
        /// <param name="semesterIdentifier"></param>
        /// <returns></returns>
        public async Task<SemesterItemsViewGroup> LoadSemesterItemsViewGroupAsync(Guid semesterIdentifier)
        {
            if (CurrentSemester != null && semesterIdentifier == CurrentSemester.Identifier)
            {
                return SemesterItemsViewGroup.Load(CurrentLocalAccountId, CurrentSemester);
            }
            else
            {
                return await SemesterItemsViewGroup.LoadAsync(CurrentLocalAccountId, semesterIdentifier);
            }
        }

        public async Task<ClassViewItemsGroup> LoadClassViewItemsGroupAsync(Guid classIdentifier, bool includeWeights = false)
        {
            if (CurrentSemester != null && Classes != null && Classes.Any(i => i.Identifier == classIdentifier))
            {
                return await ClassViewItemsGroup.LoadAsync(CurrentLocalAccountId, classIdentifier, DateTime.Today, CurrentSemester, includeWeights: includeWeights);
            }
            else
            {
                var data = await AccountDataStore.Get(CurrentLocalAccountId);
                Guid semesterIdentifier = await data.GetSemesterIdForClassAsync(classIdentifier);
                if (semesterIdentifier == Guid.Empty)
                    throw new InvalidOperationException("Could not find the semester for the specified class.");
                var scheduleViewItemGroup = await ScheduleViewItemsGroup.LoadAsync(CurrentLocalAccountId, semesterIdentifier);
                return await ClassViewItemsGroup.LoadAsync(CurrentLocalAccountId, classIdentifier, DateTime.Today, scheduleViewItemGroup.Semester, includeWeights: includeWeights);
            }
        }
    }
}
