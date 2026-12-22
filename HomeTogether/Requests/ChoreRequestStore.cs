using StardewValley;

namespace HomeTogether.Requests;

public static class ChoreRequestStore
{
    private const string RequestedChoreKey = "Alaska.HomeTogether/RequestedChore";
    private const string RequestedForDayKey = "Alaska.HomeTogether/RequestedForDay";
    private const string RequestedSpouseKey = "Alaska.HomeTogether/RequestedSpouse";
    private const string DoneAskingOnDayKey = "Alaska.HomeTogether/AskedOnDay";
    private const string AskedOnDayKeyPrefix = DoneAskingOnDayKey + "/";

    public static int Today => Game1.Date.TotalDays;

    public static bool AskedToday(Farmer farmer, NPC spouse) => ReadDay(farmer, AskedOnDayKeyPrefix + spouse.Name) == Today;

    public static bool DoneAskingToday(Farmer farmer) => ReadDay(farmer, DoneAskingOnDayKey) == Today;

    public static void StopAskingToday(Farmer farmer)
    {
        farmer.modData[DoneAskingOnDayKey] = Today.ToString();
    }

    public static void MarkAsked(Farmer farmer, NPC spouse)
    {
        farmer.modData[AskedOnDayKeyPrefix + spouse.Name] = Today.ToString();
    }

    public static void Accept(Farmer farmer, ChoreId id, NPC spouse)
    {
        SaveForTomorrow(farmer, new SavedRequest(id, spouse.Name));
        StopAskingToday(farmer);
    }

    public static void SaveForTomorrow(Farmer farmer, SavedRequest request)
    {
        farmer.modData[RequestedChoreKey] = request.Chore.ToString();
        farmer.modData[RequestedForDayKey] = (Today + 1).ToString();
        if (request.SpouseName is null)
            farmer.modData.Remove(RequestedSpouseKey);
        else
            farmer.modData[RequestedSpouseKey] = request.SpouseName;
    }

    public static SavedRequest? RequestedToday(Farmer farmer)
    {
        if (ReadDay(farmer, RequestedForDayKey) != Today)
            return null;

        if (!farmer.modData.TryGetValue(RequestedChoreKey, out string? raw) || !Enum.TryParse(raw, out ChoreId id) || !Enum.IsDefined(id))
            return null;

        return new SavedRequest(id, farmer.modData.TryGetValue(RequestedSpouseKey, out string? spouse) ? spouse : null);
    }

    private static int? ReadDay(Farmer farmer, string key) =>
        farmer.modData.TryGetValue(key, out string? raw) && int.TryParse(raw, out int day) ? day : null;
}

public sealed record SavedRequest(ChoreId Chore, string? SpouseName);
