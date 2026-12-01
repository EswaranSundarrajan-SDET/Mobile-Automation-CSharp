using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.iOS;

namespace MobileAutomation.Gestures;

/// <summary>Runs native XCUITest gestures through Appium's ExecuteScript method.</summary>
public sealed class IosGestures
{
    private readonly IOSDriver driver;

    /// <summary>Use the current iOS Appium session to send gestures.</summary>
    /// <param name="driver">An active session using XCUITest.</param>
    public IosGestures(IOSDriver driver)
    {
        this.driver = driver ?? throw new ArgumentNullException(nameof(driver));
    }

    /// <summary>Tap coordinates using mobile: tap.</summary>
    /// <param name="point">The coordinates in the app, or the offset from the supplied element.</param>
    /// <param name="element">The element whose top-left corner should be used as the origin, if supplied.</param>
    public void Tap(ScreenPoint point, AppiumElement? element = null) =>
        driver.ExecuteScript("mobile: tap", PointArguments(point, element));

    /// <summary>Tap the same coordinates twice using mobile: doubleTap.</summary>
    /// <param name="point">The coordinates in the app, or the offset from the supplied element.</param>
    /// <param name="element">The element whose top-left corner should be used as the origin, if supplied.</param>
    public void DoubleTap(ScreenPoint point, AppiumElement? element = null) =>
        driver.ExecuteScript("mobile: doubleTap", PointArguments(point, element));

    /// <summary>Hold a point using mobile: touchAndHold.</summary>
    /// <param name="point">The coordinates in the app, or the offset from the supplied element.</param>
    /// <param name="holdTime">How long to press. The default is one second.</param>
    /// <param name="element">The element whose top-left corner should be used as the origin, if supplied.</param>
    public void LongPress(ScreenPoint point, TimeSpan? holdTime = null, AppiumElement? element = null)
    {
        // XCUITest expects duration as seconds, including any fraction.
        var seconds = (holdTime ?? TimeSpan.FromSeconds(1)).TotalSeconds;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(seconds, 0, nameof(holdTime));
        var arguments = PointArguments(point, element);
        arguments["duration"] = seconds;
        driver.ExecuteScript("mobile: touchAndHold", arguments);
    }

    /// <summary>Tap once with two fingers using mobile: twoFingerTap.</summary>
    /// <param name="element">The element to tap. Omit it to tap on the active app.</param>
    public void TwoFingerTap(AppiumElement? element = null) =>
        driver.ExecuteScript("mobile: twoFingerTap", ElementArguments(element));

    /// <summary>Swipe in a direction using mobile: swipe.</summary>
    /// <param name="direction">The direction the finger moves.</param>
    /// <param name="element">The element to swipe on. Omit it to use the active app.</param>
    public void Swipe(GestureDirection direction, AppiumElement? element = null)
    {
        var arguments = ElementArguments(element);
        arguments["direction"] = direction.ToString().ToLowerInvariant();
        driver.ExecuteScript("mobile: swipe", arguments);
    }

    /// <summary>Move through content by about one page using mobile: scroll.</summary>
    /// <param name="direction">The direction to move through the content.</param>
    /// <param name="container">The scrollable element. Omit it to use the active app.</param>
    public void Scroll(GestureDirection direction, AppiumElement? container = null)
    {
        var arguments = ElementArguments(container);
        arguments["direction"] = direction.ToString().ToLowerInvariant();
        driver.ExecuteScript("mobile: scroll", arguments);
    }

    /// <summary>Scroll a known element into view using mobile: scrollToElement.</summary>
    /// <param name="element">The destination in a scrollable container, already found by the driver.</param>
    public void ScrollToElement(AppiumElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        driver.ExecuteScript("mobile: scrollToElement", ElementArguments(element));
    }

    /// <summary>Hold the starting point, then drag to the destination using mobile: dragFromToForDuration.</summary>
    /// <param name="start">The screen coordinates of the item to drag.</param>
    /// <param name="end">The screen coordinates of the drop point.</param>
    /// <param name="holdTime">The time to hold before dragging, from half a second to 60 seconds. The default is one second.</param>
    public void DragAndDrop(ScreenPoint start, ScreenPoint end, TimeSpan? holdTime = null)
    {
        var seconds = (holdTime ?? TimeSpan.FromSeconds(1)).TotalSeconds;
        ArgumentOutOfRangeException.ThrowIfLessThan(seconds, 0.5, nameof(holdTime));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seconds, 60, nameof(holdTime));

        driver.ExecuteScript("mobile: dragFromToForDuration", new Dictionary<string, object>
        {
            ["fromX"] = start.X,
            ["fromY"] = start.Y,
            ["toX"] = end.X,
            ["toY"] = end.Y,
            ["duration"] = seconds
        });
    }

    /// <summary>Move two fingers apart or together using mobile: pinch.</summary>
    /// <param name="scale">Use a value above one to zoom in, or between zero and one to zoom out.</param>
    /// <param name="velocity">How quickly to pinch, in scale units per second.</param>
    /// <param name="element">The element to pinch. Omit it to use the active app.</param>
    public void Pinch(double scale, double velocity, AppiumElement? element = null)
    {
        if (!double.IsFinite(scale) || scale <= 0 || scale == 1)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "Use a positive scale other than one.");
        }

        var arguments = ElementArguments(element);
        arguments["scale"] = scale;
        arguments["velocity"] = velocity;
        driver.ExecuteScript("mobile: pinch", arguments);
    }

    /// <summary>Turn two fingers using mobile: rotateElement.</summary>
    /// <param name="radians">The angle in radians. A negative angle turns clockwise.</param>
    /// <param name="velocity">The rotation speed in radians per second.</param>
    /// <param name="element">The element to rotate on. Omit it to use the active app.</param>
    public void Rotate(double radians, double velocity, AppiumElement? element = null)
    {
        var arguments = ElementArguments(element);
        arguments["rotation"] = radians;
        arguments["velocity"] = velocity;
        driver.ExecuteScript("mobile: rotateElement", arguments);
    }

    /// <summary>Add the coordinates and an optional element origin to a gesture command.</summary>
    /// <param name="point">The app coordinates or element offset.</param>
    /// <param name="element">The optional element used as the origin.</param>
    /// <returns>The values to send to Appium.</returns>
    private static Dictionary<string, object> PointArguments(ScreenPoint point, AppiumElement? element)
    {
        var arguments = ElementArguments(element);
        arguments["x"] = point.X;
        arguments["y"] = point.Y;
        return arguments;
    }

    /// <summary>Include an element ID when the caller wants the gesture to target an element.</summary>
    /// <param name="element">The optional element for the command.</param>
    /// <returns>A dictionary to fill with the gesture's arguments.</returns>
    private static Dictionary<string, object> ElementArguments(AppiumElement? element) =>
        element is null ? new() : new() { ["elementId"] = element.Id };
}
