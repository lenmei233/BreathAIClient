using Avalonia;
using Avalonia.Styling;
using BreathAIClient.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading.Tasks;

namespace BreathAIClient.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly OpenAIService _openAiService;

        // 绑定到 UI 的配置对象
        public AppSettings Settings { get; }

        // 可选模型列表
        public ObservableCollection<string> AvailableModels { get; } = new();

        // 自定义模型输入
        [ObservableProperty]
        private string _customModelName = "";

        [ObservableProperty]
        private string _statusMessage = "";

        public SettingsViewModel()
        {
            _openAiService = new OpenAIService();
            Settings = SettingsService.Load(); // 加载配置

            // 初始模型列表（至少包含当前设置的）
            AvailableModels.Add(Settings.Model);

            // 应用初始主题
            ApplyTheme(Settings.Theme);
        }

        [RelayCommand]
        private async Task RefreshModels()
        {
            StatusMessage = "正在获取模型...";
            try
            {
                var models = await _openAiService.GetModelsAsync(Settings.ApiUrl, Settings.ApiKey);
                AvailableModels.Clear();
                foreach (var m in models) AvailableModels.Add(m);

                // 如果当前选中的模型不在列表里，加进去
                if (!AvailableModels.Contains(Settings.Model))
                {
                    AvailableModels.Insert(0, Settings.Model);
                }
                StatusMessage = $"成功获取 {models.Count} 个模型";
            }
            catch (Exception ex)
            {
                StatusMessage = $"获取失败: {ex.Message}";
            }
        }

        [RelayCommand]
        private void AddCustomModel()
        {
            if (!string.IsNullOrWhiteSpace(CustomModelName))
            {
                if (!AvailableModels.Contains(CustomModelName))
                {
                    AvailableModels.Add(CustomModelName);
                    Settings.Model = CustomModelName; // 自动选中
                    CustomModelName = "";
                }
            }
        }

        [RelayCommand]
        private void SaveAndClose()
        {
            // 保存到文件
            SettingsService.Save(Settings);

            // 应用主题
            ApplyTheme(Settings.Theme);

            // 发送关闭请求（可以通过事件或 Messenger，这里简单处理，由 MainWindow 监听 IsSettingsOpen）
        }

        private void ApplyTheme(string themeMode)
        {
            if (Application.Current == null) return;

            Application.Current.RequestedThemeVariant = themeMode switch
            {
                "Dark" => ThemeVariant.Dark,
                "Light" => ThemeVariant.Light,
                _ => ThemeVariant.Default
            };
        }
    }
}
