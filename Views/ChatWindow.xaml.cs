using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopMascot.Models;

namespace DesktopMascot.Views;

/// <summary>
/// Chat window for interacting with the AI assistant (placeholder for future LLM integration)
/// </summary>
public partial class ChatWindow : Window
{
    public event Action? ChatOpened;
    public event Action? ChatClosed;

    private bool _forceClose;
    private AppSettings _settings;

    public ChatWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        TitleText.Text = $"{_settings.CharacterName} Chat";
        WelcomeText.Text = $"안녕하세요! 저는 {_settings.CharacterName}이에요~ {_settings.OwnerName}을(를) 도와드릴게요! (AI 기능 곧 연동 예정)";
    }

    /// <summary>
    /// Update settings reference (called when user changes settings)
    /// </summary>
    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
    }

    /// <summary>
    /// Force close the window (used on app shutdown)
    /// </summary>
    public void ForceClose()
    {
        _forceClose = true;
        try { Close(); } catch { /* already closed */ }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try
        {
            if (e.ClickCount == 1 && IsVisible)
                DragMove();
        }
        catch
        {
            // DragMove can throw if window state is unexpected
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        ChatClosed?.Invoke();
    }

    private void BtnSend_Click(object sender, RoutedEventArgs e)
    {
        SendMessage();
    }

    private void TxtInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SendMessage();
            e.Handled = true;
        }
    }

    private void SendMessage()
    {
        var text = TxtInput.Text.Trim();
        if (string.IsNullOrEmpty(text))
            return;

        // Add user message
        AddMessage(text, isUser: true);
        TxtInput.Clear();

        // Placeholder response (future: connect to LLM API)
        var response = GeneratePlaceholderResponse(text);
        AddMessage(response, isUser: false);
    }

    private void AddMessage(string text, bool isUser)
    {
        var bubble = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0, 4, 0, 4),
            MaxWidth = 280,
            HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Background = isUser
                ? new SolidColorBrush(Color.FromRgb(108, 92, 231))
                : new SolidColorBrush(Color.FromRgb(232, 230, 240))
        };

        var textBlock = new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13,
            Foreground = isUser
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(51, 51, 51))
        };

        bubble.Child = textBlock;
        ChatMessages.Children.Add(bubble);

        // Auto-scroll to bottom
        ChatScroll.ScrollToEnd();
    }

    private string GeneratePlaceholderResponse(string input)
    {
        var charName = _settings.CharacterName;
        var ownerName = _settings.OwnerName;
        var lowered = input.ToLowerInvariant();

        if (lowered.Contains("hello") || lowered.Contains("hi") || lowered.Contains("안녕"))
            return $"{ownerName}, 안녕하세요! 나는 {charName}이에요~! 무엇을 도와드릴까요?";
        if (lowered.Contains("이름") || lowered.Contains("name") || lowered.Contains("누구"))
            return $"저는 {charName}이에요! {ownerName}의 데스크탑 비서랍니다~ AI 기능은 곧 연동될 예정이에요!";
        if (lowered.Contains("시간") || lowered.Contains("time"))
            return $"{ownerName}! 현재 시간은 {DateTime.Now:HH:mm:ss} 입니다!";
        if (lowered.Contains("날짜") || lowered.Contains("date"))
            return $"오늘은 {DateTime.Now:yyyy년 MM월 dd일} 이에요, {ownerName}!";
        if (lowered.Contains("고마") || lowered.Contains("thank"))
            return $"헤헤~ 천만에요, {ownerName}! 더 필요한 게 있으면 말씀해주세요!";
        if (lowered.Contains("예뻐") || lowered.Contains("귀여") || lowered.Contains("cute") || lowered.Contains("pretty"))
            return $"헤헤~ 고마워요 {ownerName}! 부끄럽다~ 😊";
        if (lowered.Contains("사랑") || lowered.Contains("love"))
            return $"저도 {ownerName} 좋아해요~! 💕";

        return $"아직 AI 기능이 연동되지 않았어요~ 곧 {charName}이 더 똑똑해질 거예요! (LLM API 연동 예정)";
    }

    /// <summary>
    /// Show the chat window near the mascot character
    /// </summary>
    public void ShowNear(double mascotX, double mascotY)
    {
        try
        {
            var screenWidth = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;

            // Position chat window above the mascot
            Left = Math.Clamp(mascotX - Width / 2, 0, screenWidth - Width);
            Top = Math.Clamp(mascotY - Height - 20, 0, screenHeight - Height);

            Show();
            Activate();
            TxtInput.Focus();
            ChatOpened?.Invoke();
        }
        catch
        {
            // Non-critical
        }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_forceClose)
        {
            base.OnClosing(e);
            return;
        }

        // Hide instead of close
        e.Cancel = true;
        Hide();
        ChatClosed?.Invoke();
    }
}
