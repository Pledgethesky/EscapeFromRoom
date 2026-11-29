using UnityEngine;

public static class SymbolColorRules
{
    // Shared order used by the wardrobe inscription and both rooms' light puzzles.
    public static CandleFlameColor[] InDoorOrder=>new[]{CandleFlameColor.Yellow,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Green};
    public const string Legend="해는 노랑, 달은 보라.\n별은 빨강, 눈은 초록.";
}
