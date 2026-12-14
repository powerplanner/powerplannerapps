using Microsoft.Extensions.AI;
using PowerPlannerAppDataLibrary.Helpers;
using PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat.ChatTools;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vx.Views;

namespace PowerPlannerAppDataLibrary.ViewModels.MainWindow.MainScreen.Chat
{
    public partial class ChatViewModel : PopupComponentViewModel
    {
        private readonly ChatViewModelState _state;

        public ChatViewModel(MainScreenViewModel mainScreenViewModel, ChatViewModelState state) : base(mainScreenViewModel)
        {
            _state = state;
            Subscribe(_state);
            SubscribeToCollection(_state.Messages);

            // Enable platform keyboard height updates for software keyboard
            EnablePlatformKeyboardHeight = true;

            Title = R.S("AiEdit_Title");

            PrimaryCommand = new PopupCommand
            {
                Glyph = MaterialDesign.MaterialDesignIcons.Refresh,
                Text = "New chat",
                Click = _state.NewChat
            };
        }

        private const float MESSAGE_INDENT = 24;
        private const float MESSAGE_SPACING = 12;

        protected override View Render()
        {
            var renderedMessages = new LinearLayout
            {
                Margin = new Thickness(
                    Theme.Current.PageMargin + NookInsets.Left,
                    Theme.Current.PageMargin + NookInsets.Top,
                    Theme.Current.PageMargin + NookInsets.Right,
                    Theme.Current.PageMargin)
            };

            renderedMessages.Children.Add(new TextBlock
            {
                Text = "Beta feature, requires internet, uses generative AI. Actions that modify your data require user approval.",
                FontSize = 10,
                TextColor = Theme.Current.SubtleForegroundColor,
                Margin = new Thickness(0, 0, 0, MESSAGE_SPACING)
            });

            bool needsToolCallApproval = _state.ToolsPendingApproval != null && _state.ToolsPendingApproval.Length > 0;

            foreach (var m in _state.Messages)
            {
                if (m.Role == ChatRole.Assistant)
                {
                    foreach (var group in ApprovedToolCallsGroupedWithCounts(m.Contents.OfType<FunctionCallContent>()))
                    {
                        var localTool = group.Item1;
                        var count = group.Item2;

                        renderedMessages.Children.Add(new TextBlock
                        {
                            Text = (localTool.DisplayName ?? localTool.Name) + (count > 1 ? $" ({count}x)" : ""),
                            FontSize = Theme.Current.CaptionFontSize,
                            TextColor = Theme.Current.SubtleForegroundColor,
                            Margin = new Thickness(MESSAGE_INDENT + 6, 0, 0, MESSAGE_SPACING),
                            IsTextSelectionEnabled = true
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(m.Text))
                    {
                        renderedMessages.Children.Add(RenderMessageFromAgent(m.Text));
                    }
                }
                else if (m.Role == ChatRole.User)
                {
                    renderedMessages.Children.Add(new Border
                    {
                        BackgroundColor = Theme.Current.BackgroundAlt1Color,
                        CornerRadius = 6,
                        Padding = new Thickness(6),
                        Content = new HyperlinkTextBlock
                        {
                            Text = m.Text,
                            WrapText = true,
                            TextColor = Theme.Current.ForegroundColor,
                            IsTextSelectionEnabled = true
                        },
                        Margin = new Thickness(MESSAGE_INDENT, 0, 0, MESSAGE_SPACING)
                    });
                }
            }

            if (needsToolCallApproval)
            {
                var renderedApproval = RenderApproval();
                renderedApproval.Margin = new Thickness(MESSAGE_INDENT, 0, 0, MESSAGE_SPACING);
                renderedMessages.Children.Add(renderedApproval);
            }

            if (_state.IsLoading && !needsToolCallApproval)
            {
                renderedMessages.Children.Add(new Border
                {
                    BackgroundColor = Theme.Current.AccentColor,
                    CornerRadius = 6,
                    Padding = new Thickness(6),
                    Content = new ProgressBar
                    {
                        IsIndeterminate = true,
                        Color = System.Drawing.Color.White
                    },
                    Margin = new Thickness(0, 0, MESSAGE_INDENT, MESSAGE_SPACING)
                });
            }

            if (!_state.IsLoading && !needsToolCallApproval && _state.Messages.Count <= 1)
            {
                renderedMessages.Children.Add(new TextButton
                {
                    Text = "⚡ Tell me what you can do",
                    Margin = new Thickness(MESSAGE_INDENT, 0, 0, MESSAGE_SPACING),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Click = () =>
                    {
                        _state.SetCurrentInputSilently("What actions can you help me with in Power Planner?");
                        _state.SendMessage();
                    }
                });
            }

            bool canSend = _state.HasInput && !_state.IsLoading && !needsToolCallApproval;
            bool canCancel = _state.IsLoading || needsToolCallApproval;

            var sendButton = new Border
            {
                BackgroundColor = canCancel ? Theme.Current.BackgroundAlt1Color : canSend ? Theme.Current.AccentColor : Theme.Current.AccentColor.Opacity(0.8),
                CornerRadius = 6,
                Margin = new Thickness(12, 0, 0, 0),
                Content = new FontIcon
                {
                    Glyph = canCancel ? MaterialDesign.MaterialDesignIcons.Cancel : MaterialDesign.MaterialDesignIcons.Send,
                    Color = canCancel ? Theme.Current.ForegroundColor : canSend ? System.Drawing.Color.White : System.Drawing.Color.White.Opacity(0.8),
                    FontSize = 18,
                    Margin = new Thickness(6)
                },
                Tapped = () =>
                {
                    if (canCancel)
                    {
                        _state.Cancel();
                    }
                    else
                    {
                        _state.SendMessage();
                    }
                }
            };

            LinearLayout attachments = new LinearLayout();
            foreach (var a in _state.InputAttachments)
            {
                attachments.Children.Add(RenderAttachment(a));
            }

            return new LinearLayout
            {
                BackgroundColor = Theme.Current.PopupPageBackgroundColor,
                Children =
                {
                    new ScrollView
                    {
                        Content = renderedMessages,
                        ScrollToBottomWhenContentHeightChanges = true
                    }.LinearLayoutWeight(1),

                    attachments,

                    new LinearLayout
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(Theme.Current.PageMargin + NookInsets.Left, 12, Theme.Current.PageMargin + NookInsets.Right, Theme.Current.PageMargin + Math.Max(NookInsets.Bottom, PlatformKeyboardHeight)),
                        Children =
                        {
                            new MultilineTextBox
                            {
                                PlaceholderText = "Type your message...",
                                Text = new VxValue<string>(_state.CurrentInput, v => _state.SetCurrentInputSilently(v)),
                                OnSubmit = _state.SendMessage,
                                AutoFocus = true,
                                IsEnabled = _state.IsLoading == false,
                                OnImagesPasted = _state.HandlePastedImages
                            }.LinearLayoutWeight(1),

                            sendButton
                        }
                    }
                }
            };
        }

        private View RenderAttachment(ChatViewModelState.Attachment attachment)
        {
            bool isUploadingOrPending = attachment.State == ChatViewModelState.AttachmentState.Uploading || attachment.State == ChatViewModelState.AttachmentState.Pending;
            string glyph;
            switch (attachment.State)
            {
                case ChatViewModelState.AttachmentState.Pending:
                case ChatViewModelState.AttachmentState.Uploading:
                    glyph = MaterialDesign.MaterialDesignIcons.FileUpload;
                    break;

                case ChatViewModelState.AttachmentState.Uploaded:
                    glyph = MaterialDesign.MaterialDesignIcons.Check;
                    break;

                default:
                    glyph = MaterialDesign.MaterialDesignIcons.ErrorOutline;
                    break;
            }

            return new Border
            {
                BackgroundColor = Theme.Current.BackgroundAlt1Color,
                CornerRadius = 6,
                Margin = new Thickness(0, 6, 0, 0),
                Content = new FrameLayout
                {
                    Children =
                    {
                        new LinearLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Children =
                            {
                                new FontIcon
                                {
                                    Glyph = glyph,
                                    Color = Theme.Current.SubtleForegroundColor,
                                    FontSize = 14,
                                    Margin = new Thickness(0, 0, 6, 0)
                                },
                                new TextBlock
                                {
                                    Text = attachment.FileName,
                                    TextColor = Theme.Current.ForegroundColor,
                                    IsTextSelectionEnabled = true,
                                    WrapText = false,
                                    FontSize = Theme.Current.CaptionFontSize
                                }.LinearLayoutWeight(1),
                                new FontIcon
                                {
                                    Glyph = MaterialDesign.MaterialDesignIcons.Close,
                                    Color = Theme.Current.SubtleForegroundColor,
                                    FontSize = 14,
                                    Tapped = () => _state.RemoveAttachment(attachment)
                                }
                            }
                        },

                        isUploadingOrPending ? new ProgressBar
                        {
                            IsIndeterminate = attachment.State == ChatViewModelState.AttachmentState.Pending,
                            Color = Theme.Current.AccentColor,
                            Value = attachment.TotalBytes > 0 ? (double)attachment.BytesSent / attachment.TotalBytes : 0,
                            VerticalAlignment = VerticalAlignment.Bottom
                        } : null
                    }
                }
            };
        }

        private List<Tuple<LocalTool, int>> ApprovedToolCallsGroupedWithCounts(IEnumerable<FunctionCallContent> functionCalls)
        {
            List<Tuple<LocalTool, int>> grouped = [];
            foreach (var toolCall in functionCalls)
            {
                var localTool = _state.GetLocalTool(toolCall.Name);
                if (localTool != null && (!localTool.RequiresApproval || _state.HasBeenApproved(toolCall.CallId)))
                {
                    var mostRecent = grouped.LastOrDefault();
                    if (mostRecent == null || mostRecent.Item1.Name != localTool.Name)
                    {
                        grouped.Add(new Tuple<LocalTool, int>(localTool, 1));
                    }
                    else
                    {
                        grouped[grouped.Count - 1] = new Tuple<LocalTool, int>(mostRecent.Item1, mostRecent.Item2 + 1);
                    }
                }
            }
            return grouped;
        }

        private View RenderMessageFromAgent(string text)
        {
            return new Border
            {
                BackgroundColor = Theme.Current.AccentColor,
                CornerRadius = 6,
                Padding = new Thickness(6),
                Content = new TextBlock
                {
                    Text = text,
                    TextColor = System.Drawing.Color.White,
                    IsTextSelectionEnabled = true
                },
                Margin = new Thickness(0, 0, MESSAGE_INDENT, 12)
            };
        }

        private View RenderApproval()
        {
            var toolCalls = _state.ToolsPendingApproval;
            if (toolCalls == null || toolCalls.Length == 0)
            {
                return null;
            }

            if (toolCalls.Length == 1)
            {
                return RenderSingleApproval(toolCalls[0]);
            }

            bool isDestructive = toolCalls.Any(tc => tc.ToolDefinition.IsDeleteItems);

            // If they're all the same tool call, we can show the name of the tool in the approval message.
            bool allSameTool = toolCalls.All(tc => tc.ToolDefinition.Name == toolCalls[0].ToolDefinition.Name);

            return RenderApprovalMessage(
                allSameTool ? $"{toolCalls[0].ToolDefinition.DisplayName ?? toolCalls[0].ToolDefinition.Name} ({toolCalls.Length} calls)" : $"{toolCalls.Length} tool calls",
                string.Join("\n", toolCalls.Select(tc => tc.GetDisplayName() + " " + tc.GetDisplayDetails())),
                isDestructive,
                useDeleteButton: isDestructive && allSameTool,
                tallHeight: true);
        }

        private View RenderSingleApproval(LocalToolCall toolCall)
        {
            return RenderApprovalMessage(toolCall.GetDisplayName(), toolCall.GetDisplayDetails(), toolCall.ToolDefinition.IsDeleteItems, useDeleteButton: toolCall.ToolDefinition.IsDeleteItems);
        }

        private View RenderApprovalMessage(string topApprovalText, string detailsText, bool isDestructive, bool useDeleteButton, bool tallHeight = false)
        {
            return new Border
            {
                BackgroundColor = Theme.Current.BackgroundAlt1Color,
                CornerRadius = 6,
                Padding = new Thickness(6),
                Content = new LinearLayout
                {
                    Children =
                    {
                        new TextBlock
                        {
                            Text = $"Approval needed: {topApprovalText}",
                            Margin = new Thickness(0, 0, 0, 6),
                        },
                        new ScrollView
                        {
                            Height = tallHeight ? 90 : 60,
                            Content = new Border
                            {
                                BackgroundColor = Theme.Current.BackgroundAlt2Color,
                                CornerRadius = 4,
                                Padding = new Thickness(6),
                                Content = new TextBlock
                                {
                                    Text = detailsText,
                                    IsTextSelectionEnabled = true,
                                    TextColor = Theme.Current.SubtleForegroundColor,
                                    FontSize = Theme.Current.CaptionFontSize
                                }
                            },
                            Margin = new Thickness(0, 0, 0, 6)
                        },
                        new LinearLayout
                        {
                            Orientation = Orientation.Horizontal,
                            Children =
                            {
                                isDestructive ? new DestructiveButton
                                {
                                    Text = useDeleteButton ? "Delete items" : "Approve",
                                    Margin = new Thickness(0, 0, 3, 0),
                                    Click = () => _state.ApproveToolCalls(true)
                                } : new AccentButton
                                {
                                    Text = "Approve",
                                    Margin = new Thickness(0, 0, 3, 0),
                                    Click = () => _state.ApproveToolCalls(true)
                                },

                                new Button
                                {
                                    Text = "Deny",
                                    Margin = new Thickness(3, 0, 0, 0),
                                    Click = () => _state.ApproveToolCalls(false)
                                }
                            }
                        }
                    }
                }
            };
        }
    }
}
