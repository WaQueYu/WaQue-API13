namespace WrathCombo.AutoRotation;
// Pure managed guard; no native memory writes or new hooks.
internal static class TW_LBProtection
{
    private static long until;
    private static ulong owner;
    private static uint lastId;
    private static ushort lastSequence;
    private static long lastAt;
    internal static int DurationMs(uint id) => id switch
    {
        197 => 1930,
        198 or 199 or 4240 or 4241 or 17105 => 3860,
        200 or 201 => 3860,
        202 or 4242 or 4243 or 7861 or 24858 or 34866 => 3700,
        4238 or 4239 or 203 => 3100,
        4244 or 4245 or 17106 => 3700,
        204 => 5100,
        205 or 4246 or 7862 or 34867 => 8100,
        206 => 2100,
        207 => 5130,
        208 or 4247 or 4248 or 24859 => 8100,
        _ => 0
    };
    internal static bool Observe(uint id, int actionType, long now, ulong playerId, ushort sequence)
    {
        if (actionType != 1 || playerId == 0) return false;
        int ms = DurationMs(id);
        if (ms == 0) return false;
        if (owner == playerId && lastId == id && lastSequence == sequence && now >= lastAt && now < until) return false;
        owner = playerId;
        lastId = id;
        lastSequence = sequence;
        lastAt = now;
        until = now + ms;
        return true;
    }
    internal static bool Hold(float castTime, float nativeLock, long now, ulong playerId)
    {
        if (castTime > 0f || nativeLock > 0f) return true;
        return playerId != 0 && owner == playerId && now >= lastAt && now < until;
    }
}
