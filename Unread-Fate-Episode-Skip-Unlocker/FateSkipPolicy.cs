namespace FateSkip;

public static class FateSkipPolicy
{
    public static bool IsTarget(uint conditionId) => conditionId is 0x4EA41E80 or 0x635542C2 or
        0x241B3591 or 0x6A6E5D87 or 0x3F680589 or 0x37DA5A3E;
    public static bool IsValidFate(uint id) => id is not (0 or uint.MaxValue or 0x887AE0B0);

    public static bool ShouldOverride(bool enabled, int original, uint conditionId,
        uint state, byte invert, uint fateId, byte? flags, uint playResult) =>
        enabled && original == 3 && IsValidFate(fateId) && flags.HasValue &&
        (conditionId, state, invert, playResult) switch
        {
            (0x4EA41E80 or 0x635542C2, 0, 0, 1) => (flags.Value & 2) == 0,
            (0x241B3591 or 0x3F680589, 1, 0, 2) => (flags.Value & 0x0A) == 2,
            // The caller applies inversion after the raw evaluator returns.
            (0x6A6E5D87 or 0x37DA5A3E, 1, 1, 2) => (flags.Value & 0x0A) == 2,
            _ => false
        };
}
