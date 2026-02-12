using System.Windows;
using System.Windows.Threading;
using DesktopMascot.Helpers;
using DesktopMascot.Models;

namespace DesktopMascot.Services;

/// <summary>
/// Controls the mascot's movement along the taskbar
/// </summary>
public class MovementController
{
    private readonly Window _window;
    private readonly DispatcherTimer _moveTimer;
    private double _speed = 1.5; // pixels per tick
    private MascotState _currentState = MascotState.Idle;

    private double _minX;
    private double _maxX;
    private double _groundY;

    public double Speed
    {
        get => _speed;
        set => _speed = Math.Clamp(value, 0.5, 5.0);
    }

    public MovementController(Window window)
    {
        _window = window;
        _moveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16) // ~60fps
        };
        _moveTimer.Tick += OnMoveTick;

        UpdateBounds();
    }

    /// <summary>
    /// Recalculate the movement bounds based on taskbar position
    /// </summary>
    public void UpdateBounds()
    {
        var taskbar = TaskbarHelper.GetTaskbarInfo();
        var screenWidth = SystemParameters.PrimaryScreenWidth;

        _minX = 0;
        _maxX = screenWidth - _window.Width;

        // Position the character so feet sit on top of the taskbar
        switch (taskbar.Edge)
        {
            case TaskbarHelper.TaskbarEdge.Bottom:
                _groundY = taskbar.Y - _window.Height + 20; // feet overlap slightly into taskbar
                break;
            case TaskbarHelper.TaskbarEdge.Top:
                _groundY = taskbar.Y + taskbar.Height - 20;
                break;
            default:
                _groundY = SystemParameters.PrimaryScreenHeight - _window.Height - 48;
                break;
        }
    }

    /// <summary>
    /// Get the correct Y position (ground level)
    /// </summary>
    public double GetGroundY()
    {
        UpdateBounds();
        return _groundY;
    }

    public void Start()
    {
        _moveTimer.Start();
    }

    public void Stop()
    {
        _moveTimer.Stop();
    }

    public void SetState(MascotState state)
    {
        _currentState = state;
    }

    private void OnMoveTick(object? sender, EventArgs e)
    {
        if (_currentState == MascotState.Dragging || _currentState == MascotState.Chatting)
            return;

        double dx = 0;
        if (_currentState == MascotState.WalkLeft)
            dx = -_speed;
        else if (_currentState == MascotState.WalkRight)
            dx = _speed;

        if (dx != 0)
        {
            var newX = _window.Left + dx;

            // Bounce off screen edges
            if (newX <= _minX || newX >= _maxX)
            {
                // Don't move past edges
                newX = Math.Clamp(newX, _minX, _maxX);
            }

            _window.Left = newX;
        }

        // Keep on ground level (but don't override during drag)
        if (_currentState != MascotState.Dragging)
        {
            _window.Top = _groundY;
        }
    }

    /// <summary>
    /// Check if the character is at the edge of the screen
    /// </summary>
    public bool IsAtEdge()
    {
        return _window.Left <= _minX + 5 || _window.Left >= _maxX - 5;
    }

    /// <summary>
    /// Snap the character back to ground level
    /// </summary>
    public void SnapToGround()
    {
        UpdateBounds();
        _window.Top = _groundY;
        _window.Left = Math.Clamp(_window.Left, _minX, _maxX);
    }
}
