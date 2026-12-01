using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Interactions;

namespace MobileAutomation.Gestures;

/// <summary>Performs touch gestures using Selenium pointer actions.</summary>
public static class TouchGestures
{
    /// <summary>Press at the start point, move to the end point, then lift the finger. The default swipe takes half a second.</summary>
    public static void Swipe(AppiumDriver driver, ScreenPoint start, ScreenPoint end, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(driver);

        var touch = new PointerInputDevice(PointerKind.Touch);
        var sequence = new ActionSequence(touch, 0);
        var swipeDuration = duration ?? TimeSpan.FromMilliseconds(500);

        sequence.AddAction(touch.CreatePointerMove(CoordinateOrigin.Viewport, start.X, start.Y, TimeSpan.Zero));
        sequence.AddAction(touch.CreatePointerDown(MouseButton.Touch));
        sequence.AddAction(touch.CreatePointerMove(CoordinateOrigin.Viewport, end.X, end.Y, swipeDuration));
        sequence.AddAction(touch.CreatePointerUp(MouseButton.Touch));

        driver.PerformActions(new[] { sequence });
    }
    /// <summary>Tap a screen point once.</summary>
    /// <param name="driver">The Appium session that sends the touch actions.</param>
    /// <param name="point">The viewport coordinates to tap.</param>
    public static void Tap(AppiumDriver driver, ScreenPoint point)
    {
        ArgumentNullException.ThrowIfNull(driver);
        driver.PerformActions(new[] { CreateTap(point, "finger") });
    }

    /// <summary>Tap the same point twice in quick succession.</summary>
    /// <param name="driver">The Appium session that sends the touch actions.</param>
    /// <param name="point">The viewport coordinates for both taps.</param>
    public static void DoubleTap(AppiumDriver driver, ScreenPoint point)
    {
        ArgumentNullException.ThrowIfNull(driver);
        var finger = new PointerInputDevice(PointerKind.Touch, "finger");
        var taps = StartTouch(finger, point);

        // Leave a short gap so the app can recognize two distinct taps.
        taps.AddAction(finger.CreatePointerUp(MouseButton.Touch));
        taps.AddAction(finger.CreatePause(TimeSpan.FromMilliseconds(100)));
        taps.AddAction(finger.CreatePointerDown(MouseButton.Touch));
        taps.AddAction(finger.CreatePointerUp(MouseButton.Touch));
        driver.PerformActions(new[] { taps });
    }

    /// <summary>Keep a finger pressed on a point before lifting it.</summary>
    /// <param name="driver">The Appium session that sends the touch actions.</param>
    /// <param name="point">The viewport coordinates to press.</param>
    /// <param name="holdTime">How long to hold the finger down. The default is one second.</param>
    public static void LongPress(AppiumDriver driver, ScreenPoint point, TimeSpan? holdTime = null)
    {
        ArgumentNullException.ThrowIfNull(driver);
        var duration = holdTime ?? TimeSpan.FromSeconds(1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero, nameof(holdTime));

        var finger = new PointerInputDevice(PointerKind.Touch, "finger");
        var press = StartTouch(finger, point);
        press.AddAction(finger.CreatePause(duration));
        press.AddAction(finger.CreatePointerUp(MouseButton.Touch));
        driver.PerformActions(new[] { press });
    }

    /// <summary>Hold an item, move it to another point, and release it.</summary>
    /// <param name="driver">The Appium session that sends the touch actions.</param>
    /// <param name="start">The viewport coordinates of the item to drag.</param>
    /// <param name="end">The viewport coordinates where the item should be dropped.</param>
    /// <param name="holdTime">How long to hold the item before moving it. The default is one second.</param>
    /// <param name="moveTime">How long to spend moving to the destination. The default is half a second.</param>
    public static void DragAndDrop(
        AppiumDriver driver, ScreenPoint start, ScreenPoint end, TimeSpan? holdTime = null, TimeSpan? moveTime = null)
    {
        ArgumentNullException.ThrowIfNull(driver);
        var holdDuration = holdTime ?? TimeSpan.FromSeconds(1);
        var moveDuration = moveTime ?? TimeSpan.FromMilliseconds(500);
        ArgumentOutOfRangeException.ThrowIfLessThan(holdDuration, TimeSpan.Zero, nameof(holdTime));
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(moveDuration, TimeSpan.Zero, nameof(moveTime));

        var finger = new PointerInputDevice(PointerKind.Touch, "finger");
        var drag = StartTouch(finger, start);
        drag.AddAction(finger.CreatePause(holdDuration));
        drag.AddAction(finger.CreatePointerMove(CoordinateOrigin.Viewport, end.X, end.Y, moveDuration));
        drag.AddAction(finger.CreatePointerUp(MouseButton.Touch));
        driver.PerformActions(new[] { drag });
    }

    /// <summary>Tap two distinct points at the same time.</summary>
    /// <param name="driver">The Appium session that sends the touch actions.</param>
    /// <param name="firstPoint">Where the first finger taps.</param>
    /// <param name="secondPoint">Where the second finger taps.</param>
    public static void TwoFingerTap(AppiumDriver driver, ScreenPoint firstPoint, ScreenPoint secondPoint)
    {
        ArgumentNullException.ThrowIfNull(driver);
        if (firstPoint == secondPoint)
        {
            throw new ArgumentException("Choose a different point for each finger.", nameof(secondPoint));
        }

        driver.PerformActions(new[] { CreateTap(firstPoint, "first finger"), CreateTap(secondPoint, "second finger") });
    }

    /// <summary>Move two fingers apart to zoom in or together to zoom out.</summary>
    /// <param name="driver">The Appium session that sends the touch actions.</param>
    /// <param name="center">The point halfway between the fingers.</param>
    /// <param name="startOffset">The starting horizontal distance from the center to each finger.</param>
    /// <param name="endOffset">The ending horizontal distance from the center to each finger.</param>
    /// <param name="duration">How long the two fingers move. The default is half a second.</param>
    public static void Pinch(
        AppiumDriver driver, ScreenPoint center, int startOffset, int endOffset, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(driver);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(startOffset);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(endOffset);
        if (startOffset == endOffset)
        {
            throw new ArgumentException("Use different starting and ending offsets for a pinch.", nameof(endOffset));
        }

        var moveDuration = duration ?? TimeSpan.FromMilliseconds(500);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(moveDuration, TimeSpan.Zero, nameof(duration));

        // Submit both sequences in one call so the fingers move together.
        var leftFinger = new PointerInputDevice(PointerKind.Touch, "left finger");
        var rightFinger = new PointerInputDevice(PointerKind.Touch, "right finger");
        var left = StartTouch(leftFinger, new ScreenPoint(center.X - startOffset, center.Y));
        var right = StartTouch(rightFinger, new ScreenPoint(center.X + startOffset, center.Y));
        left.AddAction(leftFinger.CreatePointerMove(CoordinateOrigin.Viewport, center.X - endOffset, center.Y, moveDuration));
        right.AddAction(rightFinger.CreatePointerMove(CoordinateOrigin.Viewport, center.X + endOffset, center.Y, moveDuration));
        left.AddAction(leftFinger.CreatePointerUp(MouseButton.Touch));
        right.AddAction(rightFinger.CreatePointerUp(MouseButton.Touch));
        driver.PerformActions(new[] { left, right });
    }

    /// <summary>Build a press and release for one named finger.</summary>
    /// <param name="point">The coordinates to tap.</param>
    /// <param name="fingerName">A distinct name for this finger in the gesture.</param>
    /// <returns>The actions to send to Appium for that finger.</returns>
    private static ActionSequence CreateTap(ScreenPoint point, string fingerName)
    {
        var finger = new PointerInputDevice(PointerKind.Touch, fingerName);
        var tap = StartTouch(finger, point);
        tap.AddAction(finger.CreatePointerUp(MouseButton.Touch));
        return tap;
    }

    /// <summary>Position a finger and press it onto the screen.</summary>
    /// <param name="finger">The virtual finger that performs the move and press.</param>
    /// <param name="point">The coordinates where the finger touches down.</param>
    /// <returns>The sequence that the caller can extend before lifting the finger.</returns>
    private static ActionSequence StartTouch(PointerInputDevice finger, ScreenPoint point)
    {
        var sequence = new ActionSequence(finger, 0);
        sequence.AddAction(finger.CreatePointerMove(CoordinateOrigin.Viewport, point.X, point.Y, TimeSpan.Zero));
        sequence.AddAction(finger.CreatePointerDown(MouseButton.Touch));
        return sequence;
    }
}

/// <summary>A point in the viewport measured from its top-left corner.</summary>
public readonly record struct ScreenPoint(int X, int Y);
