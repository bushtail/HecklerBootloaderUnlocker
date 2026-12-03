namespace HecklerBootloaderUnlocker.Core.Models;

public sealed record PhoneCheckResult(bool IsUnlocked, UnlockSession? UnlockSession);
