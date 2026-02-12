using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DesktopMascot.Helpers;
using DesktopMascot.Models;
using DesktopMascot.Services;
using DesktopMascot.Views;

namespace DesktopMascot;

/// <summary>
/// Main window hosting the desktop mascot character
/// </summary>
public partial class MainWindow : Window
{
    private AnimationController _animController = null!;
    private StateMachine _stateMachine = null!;
    private MovementController _moveController = null!;
    private ChatWindow? _chatWindow;
    private AppSettings _settings = null!;

    // Drag state
    private bool _isDragging;
    private Point _dragStartPoint;
    private Point _windowStartPos;

    // Speech bubble
    private readonly DispatcherTimer _speechTimer;
    private readonly DispatcherTimer _randomSpeechTimer;
    private readonly Random _random = new();
    private bool _isPaused;
    private bool _isClosing;

    public MainWindow()
    {
        InitializeComponent();

        _speechTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _speechTimer.Tick += (_, _) =>
        {
            try { HideSpeechBubble(); } catch { /* safe */ }
            _speechTimer.Stop();
        };

        _randomSpeechTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(15)
        };
        _randomSpeechTimer.Tick += OnRandomSpeechTick;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            InitializeApp();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Initialization error: {ex.Message}", "Desktop Mascot",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void InitializeApp()
    {
        // Load settings
        _settings = AppSettings.Load();

        // Initialize controllers
        _animController = new AnimationController(CharacterImage);
        _stateMachine = new StateMachine();
        _moveController = new MovementController(this);

        // Apply settings
        _moveController.Speed = _settings.MoveSpeed;
        ApplyCharacterScale(_settings.CharacterScale);
        ApplyCharacterImage(_settings.CharacterImageFile);

        // Wire up events
        _stateMachine.StateChanged += OnStateChanged;

        // When one-shot animation (react, wave) completes, auto return to Idle
        _animController.OneShotAnimationCompleted += OnOneShotAnimationCompleted;

        // Position: restore last position or center
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        if (_settings.LastX >= 0 && _settings.LastX < screenWidth)
            Left = _settings.LastX;
        else
            Left = (screenWidth - Width) / 2;
        Top = _moveController.GetGroundY();

        // Start everything
        _stateMachine.Start();
        _moveController.Start();
        _animController.PlayAnimation(MascotState.Idle);

        // Random speech timer
        _randomSpeechTimer.Start();

        // Make window not show in Alt+Tab (WS_EX_TOOLWINDOW)
        MakeToolWindow();

        // Greeting
        ShowSpeechBubble($"{_settings.OwnerName}, 안녕하세요!");
    }

    private void ApplyCharacterScale(double scale)
    {
        // Adjust window size based on character scale
        // Base size: 280x400
        Width = 280 * scale;
        Height = 400 * scale;
        _moveController?.UpdateBounds();
    }

    /// <summary>
    /// Change the character image at runtime
    /// </summary>
    private void ApplyCharacterImage(string imageFileName)
    {
        try
        {
            var fullPath = AppSettings.GetCharacterImagePath(imageFileName);
            if (File.Exists(fullPath))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(fullPath);
                bitmap.EndInit();
                bitmap.Freeze();
                CharacterImage.Source = bitmap;
            }
            // If file doesn't exist, keep whatever is currently loaded (XAML default)
        }
        catch
        {
            // Keep current image if loading fails
        }
    }

    private void MakeToolWindow()
    {
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                var exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE,
                    exStyle | NativeMethods.WS_EX_TOOLWINDOW);
            }
        }
        catch
        {
            // Non-critical - just means it'll show in Alt+Tab
        }
    }

    private void CharacterImage_ImageFailed(object sender, ExceptionRoutedEventArgs e)
    {
        // Image failed to load - show placeholder text
        try
        {
            ShowSpeechBubble("Assets/character.png 이미지를 찾을 수 없어요!");
        }
        catch { }
    }

    private void TrayIcon_DoubleClick(object sender, RoutedEventArgs e)
    {
        // Show/focus the mascot window on tray icon double-click
        try
        {
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            Topmost = true;
        }
        catch { }
    }

    #region Speech Messages (with names)

    private string[] GetIdleMessages()
    {
        var name = _settings.OwnerName;
        return
        [
            "...", "~♪", "Hmm...", "💤",
            $"{name}, 뭐 도와줄까?",
            "심심해~",
            "클릭해봐!",
            $"{name}, 오늘도 화이팅!",
            "좋은 하루~",
            $"{name}~ 나 여기 있어!",
            "후후... 뭐 재밌는 거 없나~"
        ];
    }

    private string[] GetClickMessages()
    {
        var charName = _settings.CharacterName;
        var name = _settings.OwnerName;
        return
        [
            "왜왜?!",
            $"{name}~! 뭐야~!",
            "깜짝이야!",
            "살살 눌러줘!",
            $"안녕! 나는 {charName}!",
            "반가워!",
            "헤헤 간지러워~",
            $"{name}, 뭐 필요해?",
            $"나 {charName}야, 잊지마~!"
        ];
    }

    #endregion

    #region State Machine Handler

    private void OnStateChanged(MascotState oldState, MascotState newState)
    {
        try
        {
            _animController.ResetTransforms();
            _animController.PlayAnimation(newState);
            _moveController.SetState(newState);

            // If walking and hitting edge, reverse
            if ((newState == MascotState.WalkLeft || newState == MascotState.WalkRight)
                && _moveController.IsAtEdge())
            {
                _stateMachine.ForceState(
                    newState == MascotState.WalkLeft ? MascotState.WalkRight : MascotState.WalkLeft,
                    _random.Next(3, 6));
            }
        }
        catch
        {
            // Don't let state change crash the app
        }
    }

    /// <summary>
    /// Called when React or Wave animation completes naturally.
    /// Returns to Idle state automatically.
    /// </summary>
    private void OnOneShotAnimationCompleted()
    {
        try
        {
            if (_isClosing) return;
            var current = _stateMachine.CurrentState;
            if (current == MascotState.Reacting || current == MascotState.Waving)
            {
                _stateMachine.ForceState(MascotState.Idle);
            }
        }
        catch { /* safe */ }
    }

    #endregion

    #region Random Speech

    private void OnRandomSpeechTick(object? sender, EventArgs e)
    {
        try
        {
            if (!_isPaused && _stateMachine.CurrentState == MascotState.Idle && _random.Next(100) < 30)
            {
                var msgs = GetIdleMessages();
                ShowSpeechBubble(msgs[_random.Next(msgs.Length)]);
            }
            _randomSpeechTimer.Interval = TimeSpan.FromSeconds(_random.Next(10, 30));
        }
        catch
        {
            // Safe
        }
    }

    #endregion

    #region Mouse Interaction

    // Guard against re-entrant state changes during mouse events
    private bool _isProcessingMouse;

    private void Character_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isProcessingMouse || _isClosing) return;
        _isProcessingMouse = true;

        try
        {
            if (e.ClickCount == 2)
            {
                _isDragging = false;
                ReleaseMouseSafe();
                OpenChat();
                e.Handled = true;
                return;
            }

            _isDragging = true;
            _dragStartPoint = e.GetPosition(this);
            _windowStartPos = new Point(Left, Top);

            // Don't change state here - wait until mouse moves to confirm drag
            try { CharacterImage.CaptureMouse(); } catch { }
            e.Handled = true;
        }
        catch
        {
            _isDragging = false;
        }
        finally
        {
            _isProcessingMouse = false;
        }
    }

    private void Character_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isProcessingMouse || _isClosing) return;
        _isProcessingMouse = true;

        try
        {
            var wasDragging = _isDragging;
            _isDragging = false;
            ReleaseMouseSafe();

            if (!wasDragging) return;

            var currentPos = e.GetPosition(this);
            var distance = (_dragStartPoint - currentPos).Length;

            if (distance < 8)
            {
                // It was a click, not a drag - play reaction
                OnCharacterClicked();
            }
            else
            {
                // It was a real drag - snap back and go idle
                _moveController.SnapToGround();
                _stateMachine.ForceState(MascotState.Idle);
            }

            // Save position
            _settings.LastX = Left;
            _settings.Save();
        }
        catch
        {
            _isDragging = false;
        }
        finally
        {
            _isProcessingMouse = false;
        }
    }

    private void Character_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || _isClosing) return;

        try
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                var currentPos = e.GetPosition(this);
                var distance = (_dragStartPoint - currentPos).Length;

                // Only start visual drag after threshold
                if (distance > 8 && _stateMachine.CurrentState != MascotState.Dragging)
                {
                    _stateMachine.ForceState(MascotState.Dragging);
                }

                if (_stateMachine.CurrentState == MascotState.Dragging)
                {
                    var offset = currentPos - _dragStartPoint;
                    Left = _windowStartPos.X + offset.X;
                    Top = _windowStartPos.Y + offset.Y;
                    _windowStartPos = new Point(Left, Top);
                }
            }
            else
            {
                // Mouse button released outside our detection
                _isDragging = false;
                ReleaseMouseSafe();
            }
        }
        catch
        {
            _isDragging = false;
        }
    }

    private void ReleaseMouseSafe()
    {
        try
        {
            if (CharacterImage.IsMouseCaptured)
                CharacterImage.ReleaseMouseCapture();
        }
        catch { }
    }

    private void OnCharacterClicked()
    {
        try
        {
            // ForceState(Reacting) - animation will auto-return to Idle via OneShotAnimationCompleted
            _stateMachine.ForceState(MascotState.Reacting);

            var msgs = GetClickMessages();
            ShowSpeechBubble(msgs[_random.Next(msgs.Length)]);
        }
        catch { }
    }

    #endregion

    #region Speech Bubble

    private void ShowSpeechBubble(string text)
    {
        try
        {
            SpeechText.Text = text;

            // Cancel any running fade animation first
            SpeechBubble.BeginAnimation(OpacityProperty, null);

            SpeechBubble.Visibility = Visibility.Visible;
            SpeechBubble.Opacity = 1;

            _speechTimer.Stop();
            _speechTimer.Interval = TimeSpan.FromSeconds(3);
            _speechTimer.Start();
        }
        catch
        {
            // Non-critical
        }
    }

    private void HideSpeechBubble()
    {
        try
        {
            // Fade out animation for smooth disappear
            var fadeOut = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromSeconds(0.5),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            // Use a timer to collapse after fade completes (avoids Freeze+Completed crash)
            var collapseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(550)
            };
            collapseTimer.Tick += (_, _) =>
            {
                try
                {
                    collapseTimer.Stop();
                    SpeechBubble.BeginAnimation(OpacityProperty, null);
                    SpeechBubble.Opacity = 0;
                    SpeechBubble.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    try { SpeechBubble.Visibility = Visibility.Collapsed; } catch { }
                }
            };
            collapseTimer.Start();

            SpeechBubble.BeginAnimation(OpacityProperty, fadeOut);
        }
        catch
        {
            try { SpeechBubble.Visibility = Visibility.Collapsed; } catch { }
        }
    }

    #endregion

    #region Context Menu Handlers

    private void Menu_Chat_Click(object sender, RoutedEventArgs e)
    {
        OpenChat();
    }

    private void Menu_Wave_Click(object sender, RoutedEventArgs e)
    {
        // Wave animation will auto-return to Idle via OneShotAnimationCompleted
        _stateMachine.ForceState(MascotState.Waving);
        ShowSpeechBubble($"{_settings.OwnerName}~ 안녕! 👋");
    }

    private void Menu_Pause_Click(object sender, RoutedEventArgs e)
    {
        _isPaused = !_isPaused;
        _stateMachine.IsPaused = _isPaused;

        if (_isPaused)
        {
            _stateMachine.ForceState(MascotState.Idle);
            MenuPause.Header = "▶ Resume";
            ShowSpeechBubble("잠시 쉬는 중... 💤");
        }
        else
        {
            MenuPause.Header = "⏸ Pause";
            ShowSpeechBubble("다시 출발! 🏃");
        }
    }

    private void Menu_SpeedSlow_Click(object sender, RoutedEventArgs e) => _moveController.Speed = 0.8;
    private void Menu_SpeedNormal_Click(object sender, RoutedEventArgs e) => _moveController.Speed = 1.5;
    private void Menu_SpeedFast_Click(object sender, RoutedEventArgs e) => _moveController.Speed = 3.0;

    private void Menu_Settings_Click(object sender, RoutedEventArgs e)
    {
        OpenSettings();
    }

    private void Menu_ResetPos_Click(object sender, RoutedEventArgs e)
    {
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        Left = (screenWidth - Width) / 2;
        _moveController.SnapToGround();
        _stateMachine.ForceState(MascotState.Idle);
        ShowSpeechBubble("여기야! 📍"); 
    }

    private void Menu_About_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            $"Desktop Mascot v1.0\n\n" +
            $"Character: {_settings.CharacterName}\n" +
            $"Owner: {_settings.OwnerName}\n\n" +
            "• Left-click: Reaction\n" +
            "• Double-click: Chat\n" +
            "• Drag: Move character\n" +
            "• Right-click: Menu\n\n" +
            "AI chat feature coming soon!",
            "About Desktop Mascot",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void Menu_Exit_Click(object sender, RoutedEventArgs e)
    {
        SafeShutdown();
    }

    #endregion

    #region Chat

    private void OpenChat()
    {
        try
        {
            if (_chatWindow == null || !_chatWindow.IsLoaded)
            {
                _chatWindow = new ChatWindow(_settings);
                _chatWindow.ChatOpened += () =>
                {
                    try { _stateMachine.ForceState(MascotState.Chatting); } catch { }
                };
                _chatWindow.ChatClosed += () =>
                {
                    try { _stateMachine.ForceState(MascotState.Idle); } catch { }
                };
            }
            _chatWindow.ShowNear(Left + Width / 2, Top);
        }
        catch
        {
            // Safe - create fresh window next time
            _chatWindow = null;
        }
    }

    #endregion

    #region Settings

    private void OpenSettings()
    {
        try
        {
            var settingsWin = new SettingsWindow(_settings);
            settingsWin.SettingsSaved += OnSettingsSaved;
            settingsWin.ShowDialog();
        }
        catch
        {
            // Non-critical
        }
    }

    private void OnSettingsSaved(AppSettings newSettings)
    {
        _settings = newSettings;
        _moveController.Speed = _settings.MoveSpeed;
        ApplyCharacterScale(_settings.CharacterScale);
        ApplyCharacterImage(_settings.CharacterImageFile);
        _moveController.SnapToGround();
        ShowSpeechBubble($"{_settings.OwnerName}, 설정 저장했어!");

        // Update chat window if open
        if (_chatWindow != null && _chatWindow.IsLoaded)
        {
            _chatWindow.UpdateSettings(_settings);
        }
    }

    #endregion

    #region Shutdown

    private void SafeShutdown()
    {
        if (_isClosing) return;
        _isClosing = true;

        try
        {
            // Save last position
            _settings.LastX = Left;
            _settings.Save();

            _stateMachine.Stop();
            _moveController.Stop();
            _animController.StopCurrent();
            _speechTimer.Stop();
            _randomSpeechTimer.Stop();

            TrayIcon.Dispose();

            if (_chatWindow != null)
            {
                _chatWindow.ForceClose();
                _chatWindow = null;
            }
        }
        catch
        {
            // Best effort cleanup
        }

        Application.Current.Shutdown();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (!_isClosing)
            SafeShutdown();
        base.OnClosed(e);
    }

    #endregion
}
