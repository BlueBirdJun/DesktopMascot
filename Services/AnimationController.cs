using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DesktopMascot.Models;

namespace DesktopMascot.Services;

/// <summary>
/// Controls all character animations using WPF transforms on a single image.
/// Creates breathing, walking bobble, reaction bounce, and other effects.
/// </summary>
public class AnimationController
{
    private readonly Image _characterImage;
    private readonly TranslateTransform _translate;
    private readonly ScaleTransform _scale;
    private readonly RotateTransform _rotate;
    private readonly TransformGroup _transformGroup;

    private Storyboard? _currentStoryboard;
    private bool _isStopping;

    /// <summary>
    /// Fired when a one-shot animation (React, Wave) completes naturally.
    /// Used to auto-return to Idle state.
    /// </summary>
    public event Action? OneShotAnimationCompleted;

    public AnimationController(Image characterImage)
    {
        _characterImage = characterImage;

        _translate = new TranslateTransform(0, 0);
        _scale = new ScaleTransform(1, 1, 0.5, 1.0); // pivot at center-bottom
        _rotate = new RotateTransform(0, 0.5, 0.8);

        _transformGroup = new TransformGroup();
        _transformGroup.Children.Add(_scale);
        _transformGroup.Children.Add(_rotate);
        _transformGroup.Children.Add(_translate);

        _characterImage.RenderTransform = _transformGroup;
        _characterImage.RenderTransformOrigin = new Point(0.5, 1.0);
    }

    /// <summary>
    /// Play animation for the given state
    /// </summary>
    public void PlayAnimation(MascotState state)
    {
        try
        {
            StopCurrent();

            switch (state)
            {
                case MascotState.Idle:
                    PlayIdleAnimation();
                    break;
                case MascotState.WalkLeft:
                    PlayWalkAnimation(facingLeft: true);
                    break;
                case MascotState.WalkRight:
                    PlayWalkAnimation(facingLeft: false);
                    break;
                case MascotState.Reacting:
                    PlayReactAnimation();
                    break;
                case MascotState.Sitting:
                    PlaySitAnimation();
                    break;
                case MascotState.Waving:
                    PlayWaveAnimation();
                    break;
                case MascotState.Chatting:
                    PlayChattingAnimation();
                    break;
                case MascotState.Dragging:
                    PlayDragAnimation();
                    break;
            }
        }
        catch
        {
            // If any animation fails to play, ensure we're in a clean state
            _currentStoryboard = null;
        }
    }

    public void StopCurrent()
    {
        if (_isStopping) return;
        _isStopping = true;
        try
        {
            if (_currentStoryboard != null)
            {
                _currentStoryboard.Completed -= OnStoryboardCompleted;
                _currentStoryboard.Stop();
                _currentStoryboard.Remove();
            }
        }
        catch
        {
            // Storyboard may not have been started or already removed
        }
        _currentStoryboard = null;
        _isStopping = false;
    }

    /// <summary>
    /// Storyboard completed callback for one-shot animations
    /// </summary>
    private void OnStoryboardCompleted(object? sender, EventArgs e)
    {
        try
        {
            OneShotAnimationCompleted?.Invoke();
        }
        catch { /* safe */ }
    }

    /// <summary>
    /// Start a storyboard and optionally wire up Completed event for one-shot animations
    /// </summary>
    private void BeginStoryboard(Storyboard sb, bool isOneShot = false)
    {
        _currentStoryboard = sb;
        if (isOneShot)
        {
            sb.Completed += OnStoryboardCompleted;
        }
        sb.Begin();
    }

    /// <summary>
    /// Idle: gentle breathing/bobbing motion
    /// </summary>
    private void PlayIdleAnimation()
    {
        // Face right (default) - only if currently at 0 (broken state)
        if (_scale.ScaleX == 0) _scale.ScaleX = 1;

        var sb = new Storyboard();

        // Subtle vertical bob (breathing)
        var bobY = new DoubleAnimation
        {
            From = 0,
            To = -6,
            Duration = TimeSpan.FromSeconds(2.0),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(bobY, _characterImage);
        Storyboard.SetTargetProperty(bobY, new PropertyPath("RenderTransform.Children[2].Y"));

        // Subtle scale (breathing effect)
        var breatheY = new DoubleAnimation
        {
            From = 1.0,
            To = 1.015,
            Duration = TimeSpan.FromSeconds(1.5),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(breatheY, _characterImage);
        Storyboard.SetTargetProperty(breatheY, new PropertyPath("RenderTransform.Children[0].ScaleY"));

        sb.Children.Add(bobY);
        sb.Children.Add(breatheY);

        BeginStoryboard(sb);
    }

    /// <summary>
    /// Walk: bobbing up/down + slight rotation to simulate steps
    /// </summary>
    private void PlayWalkAnimation(bool facingLeft)
    {
        // Flip horizontally for walk direction
        _scale.ScaleX = facingLeft ? -1 : 1;

        var sb = new Storyboard();

        // Walking bob (faster, more pronounced)
        var bobY = new DoubleAnimation
        {
            From = 0,
            To = -10,
            Duration = TimeSpan.FromSeconds(0.3),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(bobY, _characterImage);
        Storyboard.SetTargetProperty(bobY, new PropertyPath("RenderTransform.Children[2].Y"));

        // Slight rotation tilt while walking
        var tilt = new DoubleAnimation
        {
            From = -3,
            To = 3,
            Duration = TimeSpan.FromSeconds(0.3),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(tilt, _characterImage);
        Storyboard.SetTargetProperty(tilt, new PropertyPath("RenderTransform.Children[1].Angle"));

        sb.Children.Add(bobY);
        sb.Children.Add(tilt);

        BeginStoryboard(sb);
    }

    /// <summary>
    /// Click reaction: bounce + squash & stretch (one-shot, auto-returns to Idle)
    /// </summary>
    private void PlayReactAnimation()
    {
        var sb = new Storyboard();

        // Big bounce up
        var bounce = new DoubleAnimationUsingKeyFrames();
        bounce.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        bounce.KeyFrames.Add(new EasingDoubleKeyFrame(-50, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.15)),
            new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut }));
        bounce.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.4)),
            new BounceEase { Bounces = 2, Bounciness = 3, EasingMode = EasingMode.EaseOut }));
        bounce.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.8))));
        Storyboard.SetTarget(bounce, _characterImage);
        Storyboard.SetTargetProperty(bounce, new PropertyPath("RenderTransform.Children[2].Y"));

        // Squash Y only (avoid ScaleX animation conflict with flip direction)
        var squashY = new DoubleAnimationUsingKeyFrames();
        squashY.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        squashY.KeyFrames.Add(new EasingDoubleKeyFrame(0.85, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.1))));
        squashY.KeyFrames.Add(new EasingDoubleKeyFrame(1.12, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.25))));
        squashY.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.5))));
        squashY.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.8))));
        Storyboard.SetTarget(squashY, _characterImage);
        Storyboard.SetTargetProperty(squashY, new PropertyPath("RenderTransform.Children[0].ScaleY"));

        // Slight rotation wiggle for reaction
        var wiggle = new DoubleAnimationUsingKeyFrames();
        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(-8, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.1))));
        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(8, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.2))));
        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(-4, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.3))));
        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.5))));
        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.8))));
        Storyboard.SetTarget(wiggle, _characterImage);
        Storyboard.SetTargetProperty(wiggle, new PropertyPath("RenderTransform.Children[1].Angle"));

        sb.Children.Add(bounce);
        sb.Children.Add(squashY);
        sb.Children.Add(wiggle);

        // One-shot: fires OneShotAnimationCompleted when done
        BeginStoryboard(sb, isOneShot: true);
    }

    /// <summary>
    /// Sitting: character squishes down a bit
    /// </summary>
    private void PlaySitAnimation()
    {
        var sb = new Storyboard();

        // Sit down (scale down Y slightly, move down)
        var sitDown = new DoubleAnimation
        {
            From = 0, To = 15,
            Duration = TimeSpan.FromSeconds(0.5),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(sitDown, _characterImage);
        Storyboard.SetTargetProperty(sitDown, new PropertyPath("RenderTransform.Children[2].Y"));

        var squish = new DoubleAnimation
        {
            From = 1.0, To = 0.93,
            Duration = TimeSpan.FromSeconds(0.5),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(squish, _characterImage);
        Storyboard.SetTargetProperty(squish, new PropertyPath("RenderTransform.Children[0].ScaleY"));

        // Gentle idle breath while sitting
        var sitBreathe = new DoubleAnimation
        {
            From = 0.93, To = 0.95,
            BeginTime = TimeSpan.FromSeconds(0.5),
            Duration = TimeSpan.FromSeconds(2),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(sitBreathe, _characterImage);
        Storyboard.SetTargetProperty(sitBreathe, new PropertyPath("RenderTransform.Children[0].ScaleY"));

        sb.Children.Add(sitDown);
        sb.Children.Add(squish);
        sb.Children.Add(sitBreathe);

        BeginStoryboard(sb);
    }

    /// <summary>
    /// Waving: tilt back and forth (one-shot)
    /// </summary>
    private void PlayWaveAnimation()
    {
        var sb = new Storyboard();

        var wave = new DoubleAnimation
        {
            From = -10, To = 10,
            Duration = TimeSpan.FromSeconds(0.4),
            AutoReverse = true,
            RepeatBehavior = new RepeatBehavior(3),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(wave, _characterImage);
        Storyboard.SetTargetProperty(wave, new PropertyPath("RenderTransform.Children[1].Angle"));

        // Small bounce
        var bob = new DoubleAnimation
        {
            From = 0, To = -8,
            Duration = TimeSpan.FromSeconds(0.4),
            AutoReverse = true,
            RepeatBehavior = new RepeatBehavior(3),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(bob, _characterImage);
        Storyboard.SetTargetProperty(bob, new PropertyPath("RenderTransform.Children[2].Y"));

        sb.Children.Add(wave);
        sb.Children.Add(bob);

        // One-shot: fires OneShotAnimationCompleted when done
        BeginStoryboard(sb, isOneShot: true);
    }

    /// <summary>
    /// Chatting: gentle thoughtful bob
    /// </summary>
    private void PlayChattingAnimation()
    {
        var sb = new Storyboard();

        var bob = new DoubleAnimation
        {
            From = 0, To = -8,
            Duration = TimeSpan.FromSeconds(1.0),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(bob, _characterImage);
        Storyboard.SetTargetProperty(bob, new PropertyPath("RenderTransform.Children[2].Y"));

        var tilt = new DoubleAnimation
        {
            From = -3, To = 3,
            Duration = TimeSpan.FromSeconds(2.0),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(tilt, _characterImage);
        Storyboard.SetTargetProperty(tilt, new PropertyPath("RenderTransform.Children[1].Angle"));

        sb.Children.Add(bob);
        sb.Children.Add(tilt);

        BeginStoryboard(sb);
    }

    /// <summary>
    /// Dragging: slight transparency pulse
    /// </summary>
    private void PlayDragAnimation()
    {
        var sb = new Storyboard();

        var pulse = new DoubleAnimation
        {
            From = 1.0, To = 0.7,
            Duration = TimeSpan.FromSeconds(0.3),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(pulse, _characterImage);
        Storyboard.SetTargetProperty(pulse, new PropertyPath("Opacity"));

        sb.Children.Add(pulse);

        BeginStoryboard(sb);
    }

    /// <summary>
    /// Reset all transforms to default
    /// </summary>
    public void ResetTransforms()
    {
        try
        {
            StopCurrent();
            _translate.X = 0;
            _translate.Y = 0;
            _rotate.Angle = 0;
            // Preserve facing direction but ensure ScaleX is never 0
            if (_scale.ScaleX == 0) _scale.ScaleX = 1;
            _scale.ScaleY = 1;
            _characterImage.Opacity = 1;

            // Clear any lingering animations on transforms
            _characterImage.BeginAnimation(UIElement.OpacityProperty, null);
        }
        catch
        {
            // Fail safe - don't crash on transform reset
        }
    }
}
