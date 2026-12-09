namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 034-ui-flow-polish FR-002/FR-006: turns a view model's load flags into the one state its StatePanel shows.
// Data already on screen wins: a refresh that is running stays Content, and a refresh that failed stays Content
// with RefreshFailed so the page can show the small "No se pudo actualizar" line above it.
public static class ScreenStateResolver
{
    public static (ScreenState State, bool RefreshFailed) From(bool isBusy, bool hasError, bool isEmpty, bool hasStaleData)
    {
        if (hasError)
        {
            return hasStaleData ? (ScreenState.Content, true) : (ScreenState.Error, false);
        }

        if (isBusy)
        {
            return hasStaleData ? (ScreenState.Content, false) : (ScreenState.Loading, false);
        }

        return isEmpty ? (ScreenState.Empty, false) : (ScreenState.Content, false);
    }
}
