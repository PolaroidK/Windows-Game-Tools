namespace Anno117ModStudio.Core;

public static class GuidPolicy
{
    public const long ModdingStart = 1337471142;
    public const long ModdingEnd = 2147483647;
    public const long PersonalStart = 2001000000;
    public const long PersonalEnd = 2001009999;
    public const string Source = "https://github.com/anno-mods/GuidRanges/blob/main/117/guids.md";
    public static bool IsModdingGuid(long guid) => guid >= ModdingStart && guid <= ModdingEnd;
    public static bool IsPersonalGuid(long guid) => guid >= PersonalStart && guid <= PersonalEnd;
}
