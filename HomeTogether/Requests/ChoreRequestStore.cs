using StardewValley;

namespace HomeTogether.Requests;

public static class ChoreRequestStore
{
    private const string RequestedChoreKey = "Alaska.HomeTogether/RequestedChore";
    private const string RequestedForDayKey = "Alaska.HomeTogether/RequestedForDay";
    private const string AskedOnDayKey = "Alaska.HomeTogether/AskedOnDay";

    public static int Today => Game1.Date.TotalDays;

    public static bool AskedToday(Farmer farmer) => ReadDay(farmer, AskedOnDayKey) == Today;

    public static void MarkAsked(Farmer farmer)
    {
        farmer.modData[AskedOnDayKey] = Today.ToString();
    }

    public static void SaveForTomorrow(Farmer farmer, ChoreId id)
    {
        farmer.modData[RequestedChoreKey] = id.ToString();
        farmer.modData[RequestedForDayKey] = (Today + 1).ToString();
    }

    public static ChoreId? RequestedToday(Farmer farmer)
    {
        if (ReadDay(farmer, RequestedForDayKey) != Today)
            return null;

        if (!farmer.modData.TryGetValue(RequestedChoreKey, out string? raw))
            return null;

        return Enum.TryParse(raw, out ChoreId id) && Enum.IsDefined(id) ? id : null;
    }

    private static int? ReadDay(Farmer farmer, string key) =>
        farmer.modData.TryGetValue(key, out string? raw) && int.TryParse(raw, out int day) ? day : null;
}
