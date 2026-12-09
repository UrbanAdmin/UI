using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish US1 (data-model.md LoadGate): one load per screen at a time, stale results dropped.
public class LoadGateTests
{
    [Fact]
    public void Begin_ReturnsIncreasingTickets()
    {
        var gate = new LoadGate();

        var first = gate.Begin();
        var second = gate.Begin();

        Assert.True(second > first);
    }

    [Fact]
    public void IsCurrent_IsFalseAfterANewerBegin()
    {
        var gate = new LoadGate();
        var first = gate.Begin();

        Assert.True(gate.IsCurrent(first));

        var second = gate.Begin();

        Assert.False(gate.IsCurrent(first));
        Assert.True(gate.IsCurrent(second));
    }

    [Fact]
    public void IsRunning_IsTrueBetweenBeginAndEnd()
    {
        var gate = new LoadGate();
        Assert.False(gate.IsRunning);

        var ticket = gate.Begin();
        Assert.True(gate.IsRunning);

        gate.End(ticket);
        Assert.False(gate.IsRunning);
    }

    [Fact]
    public void EndOfAStaleTicket_LeavesTheCurrentLoadRunning()
    {
        var gate = new LoadGate();
        var stale = gate.Begin();
        var current = gate.Begin();

        gate.End(stale);

        Assert.True(gate.IsRunning);
        gate.End(current);
        Assert.False(gate.IsRunning);
    }
}
