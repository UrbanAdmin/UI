namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 034-ui-flow-polish FR-007 (data-model.md LoadGate): one load per screen at a time. Begin() invalidates every
// older ticket, so a load that finishes after the month/service changed drops its result (IsCurrent false), and
// only the current ticket's End() stops IsRunning.
public class LoadGate
{
    private int _current;
    private bool _running;

    public bool IsRunning => _running;

    public int Begin()
    {
        _running = true;
        return ++_current;
    }

    public bool IsCurrent(int ticket) => ticket == _current;

    public void End(int ticket)
    {
        if (IsCurrent(ticket))
        {
            _running = false;
        }
    }
}
