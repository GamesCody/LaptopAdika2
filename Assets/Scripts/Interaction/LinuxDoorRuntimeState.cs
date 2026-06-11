using System.Collections.Generic;

public static class LinuxDoorRuntimeState
{
    private static readonly HashSet<string> unlockedDoorIds = new HashSet<string>();

    public static bool AnyLinuxDoorUnlocked { get; private set; }

    public static void MarkUnlocked(string doorID)
    {
        string normalizedDoorID = NormalizeDoorID(doorID);
        if (!string.IsNullOrWhiteSpace(normalizedDoorID))
            unlockedDoorIds.Add(normalizedDoorID);

        AnyLinuxDoorUnlocked = true;
    }

    public static bool IsUnlocked(string doorID)
    {
        string normalizedDoorID = NormalizeDoorID(doorID);
        if (string.IsNullOrWhiteSpace(normalizedDoorID))
            return false;

        return unlockedDoorIds.Contains(normalizedDoorID);
    }

    public static string NormalizeDoorID(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return value.Replace("BreakableDoor_", "").Replace("Door_", "").Trim();
    }
}
