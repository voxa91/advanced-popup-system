namespace Popups
{
    /// <summary>Which phase of the load pipeline reported the failure.</summary>
    public enum PopupLoadPhase
    {
        AssetLoad = 0,
        ContentBind = 1,
        Transition = 2,
    }
}
