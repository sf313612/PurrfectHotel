public static class CatStateMachine
{
    public static bool CanTransition(CatState from, CatState to)
    {
        switch (from)
        {
            case CatState.Roaming: return to == CatState.Carried || to == CatState.Hiding;
            case CatState.Carried: return to == CatState.Roaming || to == CatState.AtStation;
            case CatState.AtStation: return to == CatState.Roaming;
            case CatState.Hiding: return to == CatState.Found;
            case CatState.Found: return to == CatState.Roaming || to == CatState.Carried;
            default: return false;
        }
    }

    public static bool CanBeCarried(CatState s) => s == CatState.Roaming || s == CatState.Found;

    public static bool IsInteractableByClick(CatState s) => s != CatState.Hiding;
}
