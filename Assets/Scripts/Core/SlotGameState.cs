namespace UnderpinSlot.Core
{
    /// <summary>
    /// High-level state machine for the slot machine lifecycle.
    /// </summary>
    public enum SlotGameState
    {
        Idle = 0,
        Spinning = 1,
        Evaluating = 2,
        PopupOpen = 3
    }
}
