using System.Runtime.CompilerServices;
using AfterHours;

public interface IInteractable
{
    bool OnToolUse(Item itemUsed = null);
    void ShowToolHighlight(bool show);
}
