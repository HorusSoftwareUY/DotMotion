using DotMotion;
using DotMotion.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

int passed = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    passed++; Console.WriteLine($"PASS {description}");
}

var rest = new LightAppearance { LineEnabled = false, LineWidth = .5, LineOpacity = 0, LengthRatio = .25, PulseAmount = .55 };
var focused = InputFocusAppearance.Resolve(rest, true, true);
Check(focused.LineEnabled && focused.LineWidth == 1.5 && focused.LengthRatio == 1, "Focus adds a 1.5-unit full outline to an inner-only resting style");
Check(focused.LineOpacity == 1 && rest.LineOpacity == 0, "The focus outline stays visible when the resting line is transparent");
Check(focused.PulseAmount == 0, "Focus is static");
Check(!rest.LineEnabled && rest.LineWidth == .5 && rest.LengthRatio == .25 && rest.PulseAmount == .55, "Focus does not overwrite the consumer's resting values");
Check(ReferenceEquals(rest, InputFocusAppearance.Resolve(rest, false, true)), "Unfocus restores the original appearance");
var inactiveFocus = InputFocusAppearance.Resolve(rest, true, false);
Check(inactiveFocus.LineEnabled && !inactiveFocus.InnerGlowEnabled && !inactiveFocus.OuterGlowEnabled && inactiveFocus.PulseAmount == 0,
    "Decorative light off retains a static focus outline without halos");
var noPulse = rest with { PulseAmount = 0, LineWidth = 4 };
var customFocus = InputFocusAppearance.Resolve(noPulse, true, true);
Check(customFocus.PulseAmount == 0 && customFocus.LineWidth == 4, "Focus respects disabled breathing and a thicker custom line");

var timeline = new LightTimeline();
timeline.Advance(1, true, false);
double rotation = timeline.RotationProgress, breath = timeline.PulseProgress;
timeline.Advance(.5, true, false, rotate: false);
Check(timeline.RotationProgress == rotation && timeline.PulseProgress != breath, "Timeline supports independently pausing travel");
timeline.Advance(.5, true, false, rotate: true);
Check(timeline.RotationProgress > rotation, "Timeline resumes travel from the retained phase");

var builder = MauiApp.CreateBuilder(false);
builder.AddDotMotionRenderer<FirstFactory>(); builder.AddDotMotionRenderer<FirstFactory>();
Check(builder.Services.Count(x => x.ServiceType == typeof(IDotMotionSurfaceFactory)) == 1, "Repeating the chosen renderer does not duplicate registration");
bool refused = false;
try { builder.AddDotMotionRenderer<SecondFactory>(); }
catch (InvalidOperationException e) { refused = e.Message.Contains("Choose one"); }
Check(refused, "Registering a second engine fails with an actionable message");
using var services = builder.Services.BuildServiceProvider();
Check(services.GetRequiredService<IDotMotionSurfaceFactory>() is FirstFactory, "The app resolves exactly the selected renderer");
var press = new CardPressSession();
press.Begin(50, 50, true); press.Release(50, 50, 100, 100, 10);
Check(press.TryActivate() && !press.TryActivate(), "A completed card gesture activates exactly once");
press.Begin(50, 50, true);
Check(!press.TryActivate(), "Down alone never activates a card");
press.Begin(50, 50, false); press.Release(50, 50, 100, 100, 10);
Check(!press.TryActivate(), "A disallowed down cannot arm a later release");
press.Begin(99, 50, true); press.Release(101, 50, 100, 100, 10);
Check(!press.TryActivate(), "Release outside cancels even without a move event");
press.Begin(50, 50, true); press.Move(61, 50, 100, 100, 10); press.Move(50, 50, 100, 100, 10); press.Release(50, 50, 100, 100, 10);
Check(!press.TryActivate(), "Dragging out and back never re-arms the gesture");
press.Begin(50, 50, true); press.Move(50, 61, 100, 100, 10); press.Release(50, 50, 100, 100, 10);
Check(!press.TryActivate(), "Vertical scrolling cancels card activation");
press.Begin(50, 50, true); press.Move(55, 55, 100, 100, 10); press.Release(55, 55, 100, 100, 10);
Check(press.TryActivate(), "Small in-bounds finger movement remains a tap");
press.Begin(50, 50, true); press.Cancel(); press.Release(50, 50, 100, 100, 10);
Check(!press.TryActivate(), "Cancellation survives a stale native release");
press.Begin(50, 50, true); press.Release(50, 50, 100, 100, 10); press.Cancel();
Check(!press.TryActivate(), "Cancellation also invalidates a queued native click");
press.Begin(50, 50, true); press.Release(50, 50, 100, 100, 10);
Check(press.TryActivate(), "A fresh gesture works after previous cancellations");
Console.WriteLine($"{passed} DotMotion integration, focus and gesture checks passed.");

sealed class FirstFactory : IDotMotionSurfaceFactory
{
    public IDotMotionSurface Create(IDotMotionDrawing drawing) => throw new NotSupportedException();
}
sealed class SecondFactory : IDotMotionSurfaceFactory
{
    public IDotMotionSurface Create(IDotMotionDrawing drawing) => throw new NotSupportedException();
}
