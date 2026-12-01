using System.Drawing;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;

namespace MobileAutomation.Gestures;

/// <summary>Runs native UiAutomator2 gestures through Appium's ExecuteScript method.</summary>
public sealed class AndroidGestures
{
    private readonly AndroidDriver driver;

    /// <summary>Use the current Android Appium session to send gestures.</summary>
    /// <param name="driver">An active session using UiAutomator2.</param>
    public AndroidGestures(AndroidDriver driver)
    {
        this.driver = driver ?? throw new ArgumentNullException(nameof(driver));
    }

    /// <summary>Tap screen coordinates using mobile: clickGesture.</summary>
    /// <param name="point">The coordinates to tap in the Android window.</param>
    public void Tap(ScreenPoint point) =>
        driver.ExecuteScript("mobile: clickGesture", PointArguments(point));

    /// <summary>Tap an element using mobile: clickGesture.</summary>
    /// <param name="element">The Android element to tap.</param>
    public void Tap(AppiumElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        driver.ExecuteScript("mobile: clickGesture", new Dictionary<string, object> { ["elementId"] = element.Id });
    }

    /// <summary>Tap the same coordinates twice using mobile: doubleClickGesture.</summary>
    /// <param name="point">The coordinates to tap twice.</param>
    public void DoubleTap(ScreenPoint point) =>
        driver.ExecuteScript("mobile: doubleClickGesture", PointArguments(point));

    /// <summary>Hold a point using mobile: longClickGesture.</summary>
    /// <param name="point">The coordinates to press.</param>
    /// <param name="holdTime">How long to hold the press. The default is one second.</param>
    public void LongPress(ScreenPoint point, TimeSpan? holdTime = null)
    {
        // UiAutomator2 expects the hold time in milliseconds.
        var milliseconds = (holdTime ?? TimeSpan.FromSeconds(1)).TotalMilliseconds;
        ArgumentOutOfRangeException.ThrowIfLessThan(milliseconds, 1, nameof(holdTime));
        var arguments = PointArguments(point);
        arguments["duration"] = (long)milliseconds;
        driver.ExecuteScript("mobile: longClickGesture", arguments);
    }

    /// <summary>Swipe inside a rectangle using mobile: swipeGesture.</summary>
    /// <param name="area">The bounds of the part of the app that should receive the gesture.</param>
    /// <param name="direction">The direction the finger moves.</param>
    /// <param name="fraction">The fraction of the area's width or height to swipe, greater than zero and at most one.</param>
    public void Swipe(Rectangle area, GestureDirection direction, double fraction = 0.75) =>
        driver.ExecuteScript("mobile: swipeGesture", AreaArguments(area, direction, GestureFraction(fraction)));

    /// <summary>Scroll through content using mobile: scrollGesture.</summary>
    /// <param name="area">The bounds of the scrollable part of the app.</param>
    /// <param name="direction">The direction to move through the content.</param>
    /// <param name="fraction">The distance relative to the area. For example, 1.5 scrolls one and a half areas.</param>
    /// <returns>True if there is more content in that direction.</returns>
    public bool Scroll(Rectangle area, GestureDirection direction, double fraction = 0.75)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(fraction, 0);
        if (!double.IsFinite(fraction))
        {
            throw new ArgumentOutOfRangeException(nameof(fraction));
        }

        return ReadScrollResult("mobile: scrollGesture", AreaArguments(area, direction, fraction));
    }

    /// <summary>Send a fast scrolling gesture using mobile: flingGesture.</summary>
    /// <param name="area">The bounds of the scrollable part of the app.</param>
    /// <param name="direction">The direction to move through the content.</param>
    /// <returns>True if there is more content in that direction.</returns>
    public bool Fling(Rectangle area, GestureDirection direction) =>
        ReadScrollResult("mobile: flingGesture", AreaArguments(area, direction));

    /// <summary>Move from a starting point to a drop point using mobile: dragGesture.</summary>
    /// <param name="start">The window coordinates of the item to drag.</param>
    /// <param name="end">The coordinates of the drop point.</param>
    public void DragAndDrop(ScreenPoint start, ScreenPoint end) =>
        driver.ExecuteScript("mobile: dragGesture", new Dictionary<string, object>
        {
            ["startX"] = start.X,
            ["startY"] = start.Y,
            ["endX"] = end.X,
            ["endY"] = end.Y
        });

    /// <summary>Spread two fingers to zoom in using mobile: pinchOpenGesture.</summary>
    /// <param name="area">The bounds of the part of the app to zoom.</param>
    /// <param name="fraction">The fraction of the area to cover, greater than zero and at most one.</param>
    public void PinchOpen(Rectangle area, double fraction = 0.75) =>
        driver.ExecuteScript("mobile: pinchOpenGesture", AreaArguments(area, fraction: GestureFraction(fraction)));

    /// <summary>Bring two fingers together to zoom out using mobile: pinchCloseGesture.</summary>
    /// <param name="area">The bounds of the part of the app to zoom.</param>
    /// <param name="fraction">The fraction of the area to cover, greater than zero and at most one.</param>
    public void PinchClose(Rectangle area, double fraction = 0.75) =>
        driver.ExecuteScript("mobile: pinchCloseGesture", AreaArguments(area, fraction: GestureFraction(fraction)));

    /// <summary>Convert a screen point to the x and y values Appium expects.</summary>
    /// <param name="point">The coordinates in the Android window.</param>
    /// <returns>The arguments for a coordinate tap or press.</returns>
    private static Dictionary<string, object> PointArguments(ScreenPoint point) =>
        new() { ["x"] = point.X, ["y"] = point.Y };

    /// <summary>Build the arguments that UiAutomator2 expects for a gesture inside an area.</summary>
    /// <param name="area">A rectangle in the Android window with a positive width and height.</param>
    /// <param name="direction">The direction to send for a swipe, scroll, or fling.</param>
    /// <param name="fraction">The optional distance to send as Appium's percent value.</param>
    /// <returns>The coordinates and any other requested arguments.</returns>
    private static Dictionary<string, object> AreaArguments(
        Rectangle area, GestureDirection? direction = null, double? fraction = null)
    {
        if (area.Width <= 0 || area.Height <= 0)
        {
            throw new ArgumentException("Use a gesture area with positive width and height.", nameof(area));
        }

        var arguments = new Dictionary<string, object>
        {
            ["left"] = area.Left,
            ["top"] = area.Top,
            ["width"] = area.Width,
            ["height"] = area.Height
        };

        if (direction is { } chosenDirection)
        {
            arguments["direction"] = chosenDirection.ToString().ToLowerInvariant();
        }

        if (fraction is { } distance)
        {
            arguments["percent"] = distance;
        }

        return arguments;
    }

    /// <summary>Check the fractional distance for swipes and pinches.</summary>
    /// <param name="fraction">The requested distance as a fraction of the gesture area.</param>
    /// <returns>The checked fraction to send to Appium.</returns>
    private static double GestureFraction(double fraction)
    {
        if (!(fraction > 0 && fraction <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(fraction), "Use a fraction greater than zero and at most one.");
        }

        return fraction;
    }

    /// <summary>Run a scroll or fling and read whether the device can scroll farther.</summary>
    /// <param name="command">The Appium scroll or fling command.</param>
    /// <param name="arguments">The area and direction to send to UiAutomator2.</param>
    /// <returns>Whether Appium reports any content left in that direction.</returns>
    private bool ReadScrollResult(string command, Dictionary<string, object> arguments) =>
        driver.ExecuteScript(command, arguments) is bool canScrollMore
            ? canScrollMore
            : throw new InvalidOperationException($"{command} did not return a Boolean scroll result.");
}
