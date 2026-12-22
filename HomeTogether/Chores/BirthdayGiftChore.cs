using System.Globalization;
using StardewValley;

namespace HomeTogether.Chores;

public sealed class BirthdayGiftChore : IChore
{
    private const string NpcToken = "npc";
    private const string GiftDayKey = "Alaska.HomeTogether/BirthdayGiftDay";

    public ChoreId Id => ChoreId.BirthdayGift;

    public bool CanBeDoneBy(NPC spouse) => Utility.getTodaysBirthdayNPC()?.Name != spouse.Name;

    public bool CanBeAskedForTomorrow(Farmer farmer, NPC spouse)
    {
        if (!farmer.IsMainPlayer)
            return false;

        NPC? birthdayNpc = TomorrowsBirthdayNpc();
        return birthdayNpc is not null && birthdayNpc.Name != spouse.Name && farmer.friendshipData.ContainsKey(birthdayNpc.Name);
    }

    public ChoreResult TryPerform(ChoreContext context)
    {
        if (!context.Farmer.IsMainPlayer)
            return ChoreResult.Skipped("only the host's spouse brings birthday presents in multiplayer");

        string today = Game1.Date.TotalDays.ToString(CultureInfo.InvariantCulture);
        if (context.Farmer.modData.TryGetValue(GiftDayKey, out string? giftDay) && giftDay == today)
            return ChoreResult.Skipped("a birthday present was already brought today");

        NPC? birthdayNpc = Utility.getTodaysBirthdayNPC();
        if (birthdayNpc is null)
            return ChoreResult.Skipped("nobody has a birthday today");

        if (!CanBeDoneBy(context.Spouse))
            return ChoreResult.Skipped("it is the spouse's own birthday");

        if (!context.Farmer.friendshipData.ContainsKey(birthdayNpc.Name))
            return ChoreResult.Skipped($"the farmer has not met {birthdayNpc.Name}");

        context.Farmer.changeFriendship(Math.Max(0, context.Config.BirthdayGiftFriendship), birthdayNpc);
        context.Farmer.modData[GiftDayKey] = today;

        return ChoreResult.Done(
            $"gave {birthdayNpc.Name} a birthday gift",
            new Dictionary<string, string> { [NpcToken] = birthdayNpc.displayName });
    }

    private static NPC? TomorrowsBirthdayNpc()
    {
        WorldDate tomorrow = new(Game1.Date) { TotalDays = Game1.Date.TotalDays + 1 };
        NPC? found = null;
        Utility.ForEachVillager(npc =>
        {
            if (npc.Birthday_Season == tomorrow.SeasonKey && npc.Birthday_Day == tomorrow.DayOfMonth)
                found = npc;

            return found is null;
        });

        return found;
    }
}
