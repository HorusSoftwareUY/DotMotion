global using Microsoft.Maui;
global using Microsoft.Maui.Controls;
using System.Reflection;
using DotMotion.Rendering;

int failures = 0;
void Check(string name, Action action) { try { action(); Console.WriteLine("PASS " + name); } catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + ": " + (e.InnerException ?? e).Message); } }
var handler = new UiNotificationCanvasHandler();
((IElementHandler)handler).DisconnectHandler();
Check("Late queued callback after disconnect is harmless", () => typeof(UiNotificationCanvasHandler).GetMethod("Drain", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(handler, null));
Check("Late property notification after disconnect is harmless", () => handler.UpdateValue("Width"));
Check("Repeated late callbacks do not throw", () => { for (int i = 0; i < 100; i++) { handler.UpdateValue("Height"); typeof(UiNotificationCanvasHandler).GetMethod("Drain", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(handler, null); } });
Environment.ExitCode = failures == 0 ? 0 : 1;

namespace DotMotion.Rendering
{
 // The callback's detached branch must not access a canvas or dispatcher.
 // This consumer stub avoids loading a native renderer into the portable test.
 internal sealed class DrawnDrawingSurface
 {
  internal sealed class UiNotificationCanvas : ContentView
  { public bool IsDisposed { get; set; } public bool IsDisposing { get; set; } }
 }
}
