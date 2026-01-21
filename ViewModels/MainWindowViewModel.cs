using BreathAIClient.Models;
using BreathAIClient.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveMarkdown.Avalonia;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BreathAIClient.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly OpenAIService _chatService;
    private CancellationTokenSource? _cts;

    public SettingsViewModel SettingsVM { get; }

    public MainWindowViewModel()
    {
        _chatService = new OpenAIService();
        SettingsVM = new SettingsViewModel();

        // 初始欢迎语
        var welcomeVm = new MessageViewModel { Role = "assistant" };
        welcomeVm.SetInitialContent("你好！我是 Breath AI，请在设置中配置 Key 后开始对话。");
        Messages.Add(welcomeVm);
    }

    // 控制设置页面的显示/隐藏
    [ObservableProperty]
    private bool _isSettingsOpen;

    public ObservableCollection<MessageViewModel> Messages { get; } = new();

    [ObservableProperty]
    private string _inputText = string.Empty;

    [ObservableProperty]
    private bool _isGenerating;

    // 打开设置命令
    [RelayCommand]
    private void OpenSettings()
    {
        IsSettingsOpen = true;
    }

    // 关闭设置命令 (在设置页保存时调用，或点击遮罩关闭)
    [RelayCommand]
    private void CloseSettings()
    {
        // 可以在这里重新加载配置（虽然 ViewModel 引用的是同一个对象）
        IsSettingsOpen = false;
    }

    [RelayCommand]
    private void Stop() => _cts?.Cancel();

    [RelayCommand]
    private async Task Send()
    {
        if (string.IsNullOrWhiteSpace(InputText) || IsGenerating) return;

        var config = SettingsVM.Settings;
        if (string.IsNullOrEmpty(config.ApiKey) || string.IsNullOrEmpty(config.ApiUrl))
        {
            var welcomeVm = new MessageViewModel { Role = "assistant" };
            welcomeVm.SetInitialContent("⚠️ 请先配置 API 地址和 Key。");
            Messages.Add(welcomeVm);
            IsSettingsOpen = true;
            return;
        }

        var userMsg = InputText;
        InputText = string.Empty;

        Messages.Add(new MessageViewModel { Role = "user", Content = userMsg });

        // 创建 AI 消息，带独立的 Builder
        var aiMsgVm = new MessageViewModel
        {
            Role = "assistant",
            MarkdownBuilder = new ObservableStringBuilder()
        };
        Messages.Add(aiMsgVm);

        IsGenerating = true;
        _cts = new CancellationTokenSource();

        try
        {
            var history = Messages
                .Where(m => !string.IsNullOrEmpty(m.Content) || m.MarkdownBuilder != null)
                .Select(m => new ChatMessage
                {
                    Role = m.Role,
                    // 对于 AI 消息，用 Builder 的当前内容（或 ToString()）
                    Content = m.IsUser ? m.Content : m.MarkdownBuilder?.ToString() ?? ""
                })
                .ToList();

            await foreach (var textPart in _chatService.StreamChatAsync(
                config.ApiUrl, config.ApiKey, config.Model, history, _cts.Token))
            {
                // 追加到 Builder，而不是 Content
                aiMsgVm.MarkdownBuilder!.Append(textPart);
            }
        }
        catch (OperationCanceledException)
        {
            aiMsgVm.MarkdownBuilder?.Append("\n\n[已停止]");
        }
        catch (Exception ex)
        {
            aiMsgVm.MarkdownBuilder?.Append($"\n\n[错误: {ex.Message}]");
        }
        finally
        {
            IsGenerating = false;
            _cts = null;
        }

    }
    public partial class MessageViewModel : ObservableObject
    {
        public string Role { get; set; } = "user";

        // ── 保留 Content 作为普通文本（用户消息用） ──
        [ObservableProperty]
        private string _content = string.Empty;

        // ── 专给 AI 消息用的 Builder ──
        [ObservableProperty]
        private ObservableStringBuilder? _markdownBuilder;

        public bool IsUser => Role == "user";

        // 辅助：快速判断是否是流式 AI 消息
        public bool IsStreamingAi => Role == "assistant" && _markdownBuilder != null;

        public void SetInitialContent(string content)
        {
            if (MarkdownBuilder == null)
            {
                MarkdownBuilder = new ObservableStringBuilder();
            }
            MarkdownBuilder.Clear();  // 防止重复追加
            MarkdownBuilder.Append(content);
        }
    }
}