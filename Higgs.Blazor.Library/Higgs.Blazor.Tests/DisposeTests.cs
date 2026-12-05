using System.Reflection;
using Bunit;
using Higgs.Blazor.Components.Platform.Basic;
using Higgs.Blazor.Components.Platform.Mobile;
using Higgs.Blazor.Components.Platform.Mobile.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Higgs.Blazor.Tests;

public class DisposeTests : BunitContext
{
    public DisposeTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static int SubscriberCount(object target, string eventName)
    {
        var field = target.GetType().GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (field.GetValue(target) as Delegate)?.GetInvocationList().Length ?? 0;
    }

    [Fact]
    public async Task MobileHeader_unsubscribes_from_app_state_events_when_removed()
    {
        Services.AddScoped<HiggsAppStateService>();
        Render<HiggsMobileHeader>();
        var appState = Services.GetRequiredService<HiggsAppStateService>();
        Assert.Equal(1, SubscriberCount(appState, nameof(HiggsAppStateService.OnTitleChanged)));

        await DisposeComponentsAsync();

        Assert.Equal(0, SubscriberCount(appState, nameof(HiggsAppStateService.OnTitleChanged)));
        Assert.Equal(0, SubscriberCount(appState, nameof(HiggsAppStateService.OnHeaderVisibilityChanged)));
        Assert.Equal(0, SubscriberCount(appState, nameof(HiggsAppStateService.OnSidebarChanged)));
        Assert.Equal(0, SubscriberCount(appState, nameof(HiggsAppStateService.OnPageChanged)));
    }

    [Fact]
    public async Task OtpVerification_stops_its_countdown_timer_when_removed()
    {
        var cut = Render<HiggsOTPVerification>(p => p.Add(x => x.MobileNumber, "9876543210"));
        var timer = (Timer)typeof(HiggsOTPVerification)
            .GetField("timer", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(cut.Instance)!;
        Assert.True(timer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)));

        await DisposeComponentsAsync();

        // Change returns false once the timer has been disposed.
        Assert.False(timer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)));
    }
}
