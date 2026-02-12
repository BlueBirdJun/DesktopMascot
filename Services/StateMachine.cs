using System.Windows.Threading;
using DesktopMascot.Models;

namespace DesktopMascot.Services;

/// <summary>
/// State machine that controls mascot behavior transitions.
/// All state changes go through a single guarded path to prevent re-entrant crashes.
/// </summary>
public class StateMachine
{
    private MascotState _currentState = MascotState.Idle;
    private readonly DispatcherTimer _stateTimer;
    private readonly Random _random = new();
    private bool _isTransitioning;

    public event Action<MascotState, MascotState>? StateChanged;

    public MascotState CurrentState => _currentState;

    public bool IsPaused { get; set; }

    public StateMachine()
    {
        _stateTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _stateTimer.Tick += OnStateTimerTick;
    }

    public void Start()
    {
        _stateTimer.Start();
    }

    public void Stop()
    {
        _stateTimer.Stop();
    }

    public void ForceState(MascotState state, double? durationSeconds = null)
    {
        try
        {
            SetState(state);

            if (durationSeconds.HasValue)
            {
                _stateTimer.Stop();
                _stateTimer.Interval = TimeSpan.FromSeconds(durationSeconds.Value);
                _stateTimer.Start();
            }
        }
        catch
        {
            // Never crash from a state change
        }
    }

    /// <summary>
    /// Single guarded entry point for all state changes.
    /// Prevents re-entrant calls (StateChanged handler calling ForceState again).
    /// </summary>
    private void SetState(MascotState newState)
    {
        // Block re-entrant state changes
        if (_isTransitioning) return;
        if (_currentState == newState) return;

        _isTransitioning = true;
        try
        {
            var old = _currentState;
            _currentState = newState;
            StateChanged?.Invoke(old, newState);
        }
        catch
        {
            // Don't let event handler exceptions crash the state machine
        }
        finally
        {
            _isTransitioning = false;
        }
    }

    private void OnStateTimerTick(object? sender, EventArgs e)
    {
        try
        {
            if (_isTransitioning) return;
            if (IsPaused || _currentState == MascotState.Dragging || _currentState == MascotState.Chatting)
                return;

            // Random interval for next state change (2-8 seconds)
            _stateTimer.Interval = TimeSpan.FromSeconds(_random.Next(2, 8));

            // Decide next state based on weighted random
            var roll = _random.Next(100);
            MascotState next;

            if (_currentState == MascotState.Idle)
            {
                next = roll switch
                {
                    < 35 => MascotState.WalkLeft,
                    < 70 => MascotState.WalkRight,
                    < 85 => MascotState.Sitting,
                    < 95 => MascotState.Waving,
                    _ => MascotState.Idle
                };
            }
            else if (_currentState is MascotState.WalkLeft or MascotState.WalkRight)
            {
                next = roll switch
                {
                    < 50 => MascotState.Idle,
                    < 70 => _currentState == MascotState.WalkLeft ? MascotState.WalkRight : MascotState.WalkLeft,
                    < 85 => MascotState.Sitting,
                    _ => _currentState
                };
            }
            else
            {
                next = MascotState.Idle;
            }

            SetState(next);
        }
        catch
        {
            // Never let state machine crash the app
        }
    }
}
