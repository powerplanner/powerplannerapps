using Microsoft.Extensions.AI;
using PowerPlannerAppDataLibrary.App;
using PowerPlannerAppDataLibrary.DataLayer;
using PowerPlannerAppDataLibrary.DataLayer.DataItems.BaseItems;
using PowerPlannerAppDataLibrary.Extensions;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatDataTypes;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Class;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Schedule;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ToolsPortable;
using Vx.Views;
using static PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatViewModelState;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat
{
    public class ChatViewModelState : BindableBase
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private const string TurnUrl = "https://powerplannerai-gjfgfzfecwhhapey.westus-01.azurewebsites.net/api/v1/ai/chat/turn";
        //private const string TurnUrl = "http://localhost:7074/api/v1/ai/chat/turn";
        private readonly MainScreenViewModel _mainScreenViewModel;
        private Guid _chatSessionId = Guid.NewGuid();

        public ObservableCollection<ChatMessage> Messages { get; private init; } = [];

        public string CurrentInput { get; private set; }

        public List<Attachment> InputAttachments { get; private set; } = [];

        private CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

        public void SetCurrentInputSilently(string value)
        {
            CurrentInput = value;
            HasInput = !string.IsNullOrWhiteSpace(value);
        }

        public void SetCurrentInput(string value)
        {
            if (CurrentInput != value)
            {
                SetCurrentInputSilently(value);
                OnPropertyChanged(nameof(CurrentInput));
            }
        }

        public void InitializeDefaultMessages()
        {
            _chatSessionId = Guid.NewGuid();
            Messages.Add(new ChatMessage(ChatRole.Assistant, "How can I help you today?"));
            InputAttachments = [];
        }

        private bool _hasInput;
        public bool HasInput
        {
            get => _hasInput;
            set => SetProperty(ref _hasInput, value, nameof(HasInput));
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => SetProperty(ref _isLoading, value, nameof(IsLoading));
        }

        private LocalToolCall[] _toolsPendingApproval;
        internal LocalToolCall[] ToolsPendingApproval
        {
            get => _toolsPendingApproval;
            private set => SetProperty(ref _toolsPendingApproval, value, nameof(ToolsPendingApproval));
        }

        public ChatViewModelState(MainScreenViewModel mainScreenViewModel)
        {
            InitializeDefaultMessages();
            _mainScreenViewModel = mainScreenViewModel;

            LocalTools =
            [
                new NavigateToPageTool(_mainScreenViewModel),
                new GetClassesTool(_mainScreenViewModel),
                new GetTasksAndEventsTool(_mainScreenViewModel),
                new GetHolidaysTool(_mainScreenViewModel),
                new GetGradesTool(_mainScreenViewModel),
                new GetYearsAndSemestersTool(_mainScreenViewModel),
                new GetFullTasksAndEventsTool(_mainScreenViewModel),

                // Open items
                new DisplayItemTool(_mainScreenViewModel)
                {
                    ItemType = PowerPlannerSending.ItemType.Class,
                    ItemName = "class",
                    DisplayName = "Open class"
                },

                new DisplayItemTool(_mainScreenViewModel)
                {
                    ItemType = PowerPlannerSending.ItemType.MegaItem,
                    ItemName = "task_or_event",
                    DisplayName = "Open task or event"
                },

                new DisplayItemTool(_mainScreenViewModel)
                {
                    ItemType = PowerPlannerSending.ItemType.MegaItem,
                    ItemName = "holiday",
                    DisplayName = "Open holiday"
                },

                new DisplayItemTool(_mainScreenViewModel)
                {
                    ItemType = PowerPlannerSending.ItemType.Semester,
                    ItemName = "semester",
                    DisplayName = "Open semester"
                },

                // Add classes
                new CreateClassTool(_mainScreenViewModel)
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add class"
                },

                // Edit classes
                new CreateOrUpdateItemTool<AddOrEditClassDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit class"
                },

                // Add tasks
                new CreateOrUpdateItemTool<AddOrEditTaskDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add task"
                },

                // Edit tasks
                new CreateOrUpdateItemTool<AddOrEditTaskDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit task"
                },

                // Add events
                new CreateOrUpdateItemTool<AddOrEditEventDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add event"
                },

                // Edit events
                new CreateOrUpdateItemTool<AddOrEditEventDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit event"
                },

                // Add holidays
                new CreateOrUpdateItemTool<AddOrEditHolidayDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add holiday"
                },

                // Edit holidays
                new CreateOrUpdateItemTool<AddOrEditHolidayDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit holiday"
                },

                // Add weight categories
                new CreateOrUpdateItemTool<AddOrEditWeightCategoryDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add weight category"
                },

                // Edit weight categories
                new CreateOrUpdateItemTool<AddOrEditWeightCategoryDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit weight category"
                },

                // Add grades
                new CreateOrUpdateItemTool<AddOrEditGradeDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add grade"
                },

                // Edit grades
                new CreateOrUpdateItemTool<AddOrEditGradeDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit grade"
                },

                // Add schedules
                new CreateOrUpdateItemTool<AddOrEditScheduleDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add schedule item"
                },

                // Edit schedules
                new CreateOrUpdateItemTool<AddOrEditScheduleDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit schedule item"
                },

                // Add semesters
                new CreateOrUpdateItemTool<AddOrEditSemesterDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add semester"
                },

                // Edit semesters
                new CreateOrUpdateItemTool<AddOrEditSemesterDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit semester"
                },

                // Add years
                new CreateOrUpdateItemTool<AddOrEditYearDataItem>()
                {
                    Mode = AddOrEditMode.Add,
                    DisplayName = "Add year"
                },

                // Edit years
                new CreateOrUpdateItemTool<AddOrEditYearDataItem>()
                {
                    Mode = AddOrEditMode.Edit,
                    DisplayName = "Edit year"
                },

                // Delete items
                new DeleteItemTool()
                {
                    ItemTypeName = "class",
                    DisplayName = "Delete a class",
                    HasChildren = true
                },

                new DeleteItemTool
                {
                    ItemTypeName = "schedule_entry",
                    DisplayName = "Delete a schedule",
                    HasChildren = false
                },

                new DeleteItemTool()
                {
                    ItemTypeName = "task_or_event",
                    DisplayName = "Delete a task or event",
                    HasChildren = false
                },

                new DeleteItemTool()
                {
                    ItemTypeName = "holiday",
                    DisplayName = "Delete a holiday",
                    HasChildren = false
                },

                new DeleteItemTool()
                {
                    ItemTypeName = "weight_category",
                    DisplayName = "Delete weight category",
                    HasChildren = true
                },

                new DeleteGradeTool()
                {
                    ItemTypeName = "grade_item",
                    DisplayName = "Delete a grade",
                    HasChildren = false
                },

                new ConvertTaskAndEventTool
                {
                    DisplayName = "Convert to event",
                    DestinationType = ViewItems.TaskOrEventType.Event
                },

                new ConvertTaskAndEventTool
                {
                    DisplayName = "Convert to task",
                    DestinationType = ViewItems.TaskOrEventType.Task
                }
            ];
        }

        public void Cancel()
        {
            _cancellationTokenSource.Cancel();
        }

        public void NewChat()
        {
            Cancel();
            Messages.Clear();
            InitializeDefaultMessages();
            SetCurrentInput(string.Empty);
        }

        internal LocalTool GetLocalTool(string toolName)
        {
            return LocalTools.FirstOrDefault(i => i.Name.Equals(toolName, StringComparison.OrdinalIgnoreCase));
        }

        public async void SendMessage()
        {
            if (string.IsNullOrWhiteSpace(CurrentInput))
            {
                new PortableMessageDialog("Please enter a message before sending.", "Error").Show();
                return;
            }

            Messages.Add(new ChatMessage(ChatRole.User, CurrentInput));
            SetCurrentInput(string.Empty);
            IsLoading = true;
            string errorMessage = null;
            bool wasCancelled = false;

            try
            {
                _cancellationTokenSource = new CancellationTokenSource();
                await SendMessageAndHandleResponseAsync(_cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                wasCancelled = true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                new PortableMessageDialog(ex.Message, "Error").Show();
            }
            finally
            {
                IsLoading = false;

                if (!wasCancelled)
                {
                    try
                    {
                        var props = new Dictionary<string, string>
                        {
                            ["ChatSession"] = _chatSessionId.ToString(),
                            ["Successful"] = (errorMessage == null).ToString(),
                            ["UserMessages"] = Messages.Count(i => i.Role == ChatRole.User).ToString(),
                            ["ToolCallCount"] = Messages.SelectMany(i => i.Contents).OfType<FunctionCallContent>().Count().ToString(),
                            ["ToolCalls"] = string.Join(";", Messages.SelectMany(i => i.Contents).OfType<FunctionCallContent>().Select(i => i.Name).Distinct())
                        };

                        if (errorMessage != null)
                        {
                            props["Error"] = errorMessage;
                        }

                        TelemetryExtension.Current?.TrackEvent("ChatTurnCompleted", props);
                    }
                    catch { }
                }
            }
        }

        private LocalTool[] LocalTools;

        private async Task SendMessageAndHandleResponseAsync(CancellationToken cancellationToken)
        {
            var response = await GetResponseAsync(cancellationToken);
            await HandleResponseAsync(response, cancellationToken);
        }

        private async Task HandleResponseAsync(ChatTurnResponse response, CancellationToken cancellationToken)
        {
            if (response.Messages != null)
            {
                var toolCalls = response.Messages.SelectMany(i => i.Contents).OfType<FunctionCallContent>().ToArray();

                foreach (var m in response.Messages)
                {
                    Messages.Add(m);
                }

                await HandleToolCallsAsync(toolCalls, cancellationToken);

                // If we had tool calls, we need to repeat the cycle now that we've responded to them
                if (toolCalls.Any())
                {
                    await SendMessageAndHandleResponseAsync(cancellationToken);
                }
            }
        }

        /// <summary>
        /// Processes a batch of tool calls, executing calls that do not require approval and queuing approval-required
        /// calls for later handling.
        /// </summary>
        /// <remarks>Calls mapped to local tools that require approval are tracked as pending approval and
        /// are not executed in this operation.</remarks>
        /// <param name="functionCalls">The function calls to evaluate for local approval requirements and immediate execution.</param>
        /// <returns><see langword="true"/> when all calls were handled immediately; <see langword="false"/> when one or more
        /// calls were deferred for approval.</returns>
        private async Task HandleToolCallsAsync(FunctionCallContent[] functionCalls, CancellationToken cancellationToken)
        {
            if (functionCalls.Length == 0)
            {
                return;
            }

            List<LocalToolCall> localToolCalls = [];

            // Collect the local tools
            foreach (var call in functionCalls)
            {
                var localTool = GetLocalTool(call.Name);
                if (localTool != null)
                {
                    var localToolCall = localTool.CreateLocalToolCall(call.CallId, call.Arguments);
                    localToolCalls.Add(localToolCall);
                }
                else
                {
                    AddToolCallResponse(call.CallId, "Error: Unknown tool: " + call.Name);
                }
            }

            // Validate them first
            List<LocalToolCall> validToolCalls = [];
            foreach (var tool in localToolCalls)
            {
                var validationError = tool.ValidateArguments();
                if (validationError != null)
                {
                    AddToolCallResponse(tool.CallId, validationError);
                }
                else
                {
                    validToolCalls.Add(tool);
                }
            }

            // Populate required existing IDs and set those, we do this before approval so we can display names of items to the user.
            await PopulateExistingItemsForToolCalls(validToolCalls);

            // Approval
            var requiresApproval = validToolCalls.Where(i => i.ToolDefinition.RequiresApproval).ToArray();
            if (requiresApproval.Length > 0)
            {
                // Bulk approval
                try
                {
                    // If they did NOT approve, we error out all calls and stop.
                    if (!await RequestApprovalAsync(requiresApproval, cancellationToken))
                    {
                        foreach (var tool in validToolCalls)
                        {
                            AddToolCallResponse(tool.CallId, "Denied: User did not approve this operation. No changes were made.");
                        }
                        return;
                    }
                }
                catch (OperationCanceledException)
                {
                    foreach (var tool in validToolCalls)
                    {
                        AddToolCallCancelledResponse(tool.CallId);
                    }
                    return;
                }
            }

            // Cancel if needed
            if (cancellationToken.IsCancellationRequested)
            {
                foreach (var tool in validToolCalls)
                {
                    AddToolCallCancelledResponse(tool.CallId);
                }
                return;
            }

            // See if we need data changes
            var toolCallsRequiringDataChanges = validToolCalls.OfType<ILocalToolCallRequiringDataChanges>().ToArray();
            DataChanges changes = null;
            if (toolCallsRequiringDataChanges.Length > 0)
            {
                // Get unique new IDs that are needed
                Stack<Guid> newIds = [];
                var newIdsNeeded = toolCallsRequiringDataChanges.Sum(i => i.NewIdsNeeded);
                if (newIdsNeeded > 0)
                {
                    newIds = new(await PowerPlannerApp.Current.NewGuidsForCurrentAccountAsync(newIdsNeeded));
                }

                // Cancel if needed
                if (cancellationToken.IsCancellationRequested)
                {
                    foreach (var tool in validToolCalls)
                    {
                        AddToolCallCancelledResponse(tool.CallId);
                    }
                    return;
                }

                // Create the data changes
                changes = new DataChanges();

                // And share these with the tools
                foreach (var t in toolCallsRequiringDataChanges)
                {
                    t.SetDataChanges(changes, newIds);
                }
            }

            // Actually execute the tools
            List<Tuple<LocalToolCall, object>> toolsAwaitingSave = [];
            foreach (var tool in validToolCalls)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    AddToolCallCancelledResponse(tool.CallId);
                }
                else
                {
                    try
                    {
                        var result = await tool.ExecuteAsync();
                        if (tool is ILocalToolCallRequiringDataChanges)
                        {
                            toolsAwaitingSave.Add(new Tuple<LocalToolCall, object>(tool, result));
                        }
                        else
                        {
                            AddToolCallResponse(tool.CallId, result);
                        }
                    }
                    catch (Exception ex)
                    {
                        AddToolCallResponse(tool.CallId, "Error: " + ex.Message);
                        TelemetryExtension.Current?.TrackException(ex, properties: new Dictionary<string, string>
                        {
                            ["ToolCall"] = tool.CallId,
                            ["ChatSession"] = _chatSessionId.ToString(),
                            ["ErrorContext"] = "Error executing tool call"
                        });
                    }
                }
            }

            // And if we had changes, save them
            string saveError = null;
            try
            {
                if (changes != null && !changes.IsEmpty())
                {
                    await _mainScreenViewModel.SaveChanges(changes);
                }
            }
            catch (Exception ex)
            {
                saveError = "Error saving changes: " + ex.Message;
                TelemetryExtension.Current?.TrackException(ex, properties: new Dictionary<string, string>
                {
                    ["ChatSession"] = _chatSessionId.ToString(),
                    ["ErrorContext"] = "Error saving changes after tool calls"
                });
            }

            // And report status of the tools awaiting save
            foreach (var t in toolsAwaitingSave)
            {
                AddToolCallResponse(t.Item1.CallId, saveError ?? t.Item2);
            }
        }

        private async Task PopulateExistingItemsForToolCalls(IEnumerable<LocalToolCall> localTools)
        {
            HashSet<Guid> existingIdsToFetch = [];
            var toolsThatRequireItems = localTools.OfType<ILocalToolCallRequiringExistingIds>().ToArray();
            foreach (var tool in toolsThatRequireItems)
            {
                foreach (var id in tool.RequiredIds)
                {
                    existingIdsToFetch.Add(id);
                }
            }

            if (existingIdsToFetch.Count == 0)
            {
                return;
            }

            var accountStore = await AccountDataStore.Get(_mainScreenViewModel.CurrentLocalAccountId);
            var existing = await accountStore.GetAllAsync(existingIdsToFetch.ToArray());
            var existingDictionary = existing.ToDictionary(i => i.Identifier, i => i);

            foreach (var tool in toolsThatRequireItems)
            {
                tool.SetExistingItems(existingDictionary);
            }
        }

        private TaskCompletionSource<bool> _pendingApprovalCompletionSource = new TaskCompletionSource<bool>();

        private Task<bool> RequestApprovalAsync(LocalToolCall[] localToolCalls, CancellationToken cancellationToken)
        {
            if (localToolCalls == null || localToolCalls.Length == 0)
            {
                throw new ArgumentException("localToolCalls must be a non-empty array.", nameof(localToolCalls));
            }

            _pendingApprovalCompletionSource = new TaskCompletionSource<bool>();

            cancellationToken.Register(() =>
            {
                _pendingApprovalCompletionSource.TrySetCanceled();
                ToolsPendingApproval = null;
            });

            ToolsPendingApproval = localToolCalls;

            return _pendingApprovalCompletionSource.Task;
        }

        public void ApproveToolCalls(bool approved)
        {
            ToolsPendingApproval = null;
            _pendingApprovalCompletionSource.SetResult(approved);
        }

        public bool HasBeenApproved(string callId)
        {
            return ToolsPendingApproval == null || !ToolsPendingApproval.Any(i => i.CallId == callId);
        }

        private void AddToolCallCancelledResponse(string callId)
        {
            AddToolCallResponse(callId, "Error: User cancelled the operation.");
        }

        private void AddToolCallResponse(string callId, object result)
        {
            AddChatMessage(new ChatMessage(ChatRole.Tool, [new FunctionResultContent(callId, result)]));
        }

        private void AddChatMessage(ChatMessage chatMessage)
        {
            Messages.Add(chatMessage);
        }

        private async Task<ChatTurnResponse> GetResponseAsync(CancellationToken cancellationToken)
        {
            var systemContextMessage = new ChatMessage(ChatRole.System, $"""
                You are Power Planner's AI assistant.
                - Power Planner is the ultimate homework planner for students.
                - The user has our local app open.
                - You have access to the user's class schedule and semester information. Use this information to provide helpful responses to the user's queries about their classes, assignments, and schedule.
                - Be concise and clear in your responses. Stay focused on the user's schedule and avoid providing unrelated information.
                - Always be polite and professional in your responses.
                - If the tools aren't available to help with the user's request, respond with a clear message indicating that you cannot assist with that request.
                - Power Planner has the following data structure... Years -> Semesters -> Classes. Then there are...
                  - Tasks: Homework / assignments, etc... things that can be marked complete and are due by a specific date. These can be under a class, or under a semester for "no class" tasks.
                  - Events: Exams / quizzes, etc... things that can't be marked complete and are events that simply happen and are done after they've passed. These can also be under a class, or under a semester for "no class" events. Class schedules should NOT be created using events.
                  - Schedules: Weekly schedule entries for a specific class.
                  - Grades: Grades under a specific class.
                  - Holidays: Holidays under a specific semester.
                - The term "semester" is used in the app, but Power Planner also supports "trimesters" and "quarters" (each year can have 0-many semesters).
                - For any "how to" questions about using the app that you can't help with using the existing tools, refer the user to https://support.powerplanner.net, or ask them to email support@powerplanner.net. Include the "https://" portion of the URL in your response.
                - Power Planner does have a MCP server, it's in beta, refer the user to https://support.powerplanner.net/misc/mcp/ only if they explicitly ask about MCP.
                - If the user asks what you can do or what actions you can perform, mention the editing/adding tools before others, since users will primarily use this to bulk edit or add data.
                - When creating or updating items, feel free to improve/fix the user's input, such as fixing typos, improving grammar, or rewording for clarity as you see fit, since the user's input message may be quickly written or written using speech-to-text. However, do not change the meaning of the user's input.
                - Respond to the user in plain text (but feel free to format with bullets or use emojis!). We do not support Markdown rendering.
                """);

            var contextMessage = "Current app state:\n" + string.Join("\n", GetCurrentAppState());

            var currentContextMessage = new ChatMessage(ChatRole.System, contextMessage);

            var messages = Messages.ToList();
            messages.Insert(0, systemContextMessage);
            messages.Add(currentContextMessage);

            var request = new ChatTurnRequest
            {
                Messages = messages.ToArray(),
                Tools = LocalTools.Select(i => i.ToChatTurnTool()).ToArray()
            };

            var requestJson = JsonSerializer.Serialize(request, ChatTurnJsonContext.Default.ChatTurnRequest);
            var content = new StringContent(requestJson, System.Text.Encoding.UTF8, new System.Net.Http.Headers.MediaTypeHeaderValue("application/json"));

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, TurnUrl);
            httpRequest.Content = content;

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            response.EnsureSuccessStatusCode();
            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize(responseJson, ChatTurnJsonContext.Default.ChatTurnResponse);
            return result;
        }

        private IEnumerable<string> GetCurrentAppState()
        {
            yield return $"- Current date and time: {DateTime.Now.ToString("yyyy-MM-ddTHH:mm")}";
            yield return $"- Current week (a.k.a. week A/B): {_mainScreenViewModel.CurrentAccount.CurrentWeek}";

            if (_mainScreenViewModel.CurrentSemester != null)
            {
                yield return $"- Current semester: \"{_mainScreenViewModel.CurrentSemester.Name}\", ID: {_mainScreenViewModel.CurrentSemester.Identifier}";

                if (_mainScreenViewModel.Classes.Count == 0)
                {
                    yield return "- Current classes in the semester: None";
                }
                else
                {
                    yield return $"- Current classes in the semester ({_mainScreenViewModel.Classes.Count}):";

                    foreach (var c in _mainScreenViewModel.Classes)
                    {
                        yield return $"  - Class: \"{c.Name}\", ID: {c.Identifier}, Color: {ColorHelper.ToString(c.Color)}";
                    }
                }
            }
            else
            {
                yield return "- Current semester: None";
            }

            if (_mainScreenViewModel.SelectedItem == NavigationManager.MainMenuSelections.Classes)
            {
                if (_mainScreenViewModel.SelectedClass != null)
                {
                    yield return $"- Current displayed page: Class: \"{_mainScreenViewModel.SelectedClass.Name}\", ID: {_mainScreenViewModel.SelectedClass.Identifier}";
                    yield return $"  - Current page within class: {ClassViewModel.LastSelectedPage}";
                }
                else
                {
                    yield return "- Current displayed page: Classes";
                }
            }
            else
            {
                yield return $"- Current displayed page: {_mainScreenViewModel.SelectedItem}";

                if (_mainScreenViewModel.SelectedItem == NavigationManager.MainMenuSelections.Calendar)
                {
                    yield return $"  - Current displayed month on calendar: {NavigationManager.GetDisplayMonth().ToString("yyyy-MM")}";
                }

                if (_mainScreenViewModel.SelectedItem == NavigationManager.MainMenuSelections.Schedule)
                {
                    if (_mainScreenViewModel.Content is ScheduleViewModel scheduleViewModel)
                    {
                        yield return $"  - Current displayed week on schedule: {DateTools.ToLocalizedString(scheduleViewModel.DisplayStartDate.DayOfWeek)} {scheduleViewModel.DisplayStartDate.ToString("yyyy-MM-dd")} - {DateTools.ToLocalizedString(scheduleViewModel.DisplayEndDate.DayOfWeek)} {scheduleViewModel.DisplayEndDate.ToString("yyyy-MM-dd")}, {scheduleViewModel.CurrentWeek.ToString()}";
                    }
                }
            }
        }

        public async void HandlePastedImages(IReadOnlyList<PastedImage> pastedImages)
        {
            if (pastedImages == null || pastedImages.Count == 0)
            {
                return;
            }

            foreach (var image in pastedImages)
            {
                InputAttachments.Add(new Attachment
                {
                    Data = image.Data,
                    FileName = "Image " + (InputAttachments.Count + 1),
                    MediaType = image.MediaType,
                    BytesSent = 0,
                    TotalBytes = image.Data.Length
                });
            }
            OnPropertyChanged(nameof(InputAttachments));

            UploadNextAttachment();
        }

        public void RemoveAttachment(Attachment attachment)
        {
            if (InputAttachments.Contains(attachment))
            {
                attachment.CancellationTokenSource.Cancel();
                InputAttachments.Remove(attachment);
                OnPropertyChanged(nameof(InputAttachments));
            }
        }

        private void UploadNextAttachment()
        {
            if (InputAttachments.Any(i => i.State == AttachmentState.Uploading))
            {
                return;
            }

            var nextAttachment = InputAttachments.FirstOrDefault(i => i.State == AttachmentState.Pending);
            if (nextAttachment != null)
            {
                UploadAttachment(nextAttachment);
            }
        }

        private async void UploadAttachment(Attachment attachment)
        {
            attachment.State = AttachmentState.Uploading;
            attachment.BytesSent = 0;
            attachment.CancellationTokenSource = new CancellationTokenSource();
            OnPropertyChanged(nameof(InputAttachments));

            try
            {
                await SyncLayer.FileUploader.UploadFileAsync(
                    _mainScreenViewModel.CurrentAccount,
                    attachment.Data,
                    attachment.FileName,
                    new Progress<Tuple<long, long>>(progress =>
                    {
                        attachment.BytesSent = progress.Item1;
                        attachment.TotalBytes = progress.Item2;

                        PortableDispatcher.GetCurrentDispatcher().Run(delegate
                        {
                            OnPropertyChanged(nameof(InputAttachments));
                        });
                    }),
                    attachment.CancellationTokenSource.Token);

                attachment.State = AttachmentState.Uploaded;
                OnPropertyChanged(nameof(InputAttachments));
            }
            catch (OperationCanceledException)
            {
                attachment.State = AttachmentState.Failed;
                OnPropertyChanged(nameof(InputAttachments));
            }
            catch (Exception ex)
            {
                attachment.State = AttachmentState.Failed;
                attachment.Error = ex.Message;
                OnPropertyChanged(nameof(InputAttachments));
            }
            finally
            {
                UploadNextAttachment();
            }
        }

        public class Attachment
        {
            public byte[] Data { get; set; }
            public string FileName { get; set; }
            public string MediaType { get; set; }
            public long BytesSent { get; set; }
            public long TotalBytes { get; set; }
            public AttachmentState State { get; set; } = AttachmentState.Pending;
            public CancellationTokenSource CancellationTokenSource { get; set; } = new CancellationTokenSource();
            public string Error { get; set; }
        }

        public enum AttachmentState
        {
            Pending,
            Uploading,
            Uploaded,
            Failed
        }

        public class ChatTurnTool
        {
            /// <summary>
            /// Gets or sets the name.
            /// </summary>
            [JsonPropertyName("name")]
            public required string Name { get; set; }
            [JsonPropertyName("description")]
            public required string Description { get; set; }
            [JsonPropertyName("parametersSchema")]
            public required JsonElement ParametersSchema { get; set; }
            [JsonPropertyName("returnSchema")]
            public JsonElement? ReturnSchema { get; set; }
        }

        public enum ChatPageType
        {
            Calendar,
            Agenda,
            Schedule,
            Classes,
            Years,
            Settings
        }
    }

    [JsonSourceGenerationOptions(
            PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(ChatTurnRequest))]
    [JsonSerializable(typeof(ChatTurnResponse))]
    [JsonSerializable(typeof(Guid))] // Guid is required so we can return a guid in our CreateItem tool
    internal partial class ChatTurnJsonContext : JsonSerializerContext
    {
    }

    internal class ChatTurnRequest
    {
        [JsonPropertyName("messages")]
        public required ChatMessage[] Messages { get; set; }

        [JsonPropertyName("tools")]
        public required ChatTurnTool[] Tools { get; set; }
    }

    internal class ChatTurnResponse
    {
        [JsonPropertyName("finishReason")]
        public ChatFinishReason? FinishReason { get; set; }

        [JsonPropertyName("messages")]
        public required IList<ChatMessage> Messages { get; set; }
    }
}
