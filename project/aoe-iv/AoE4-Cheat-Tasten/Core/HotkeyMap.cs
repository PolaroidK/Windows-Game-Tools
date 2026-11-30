namespace AoE4CheatTasten.Core;

public sealed class HotkeyMap
{
    public IReadOnlyList<HotkeyBinding> Bindings { get; }

    public HotkeyMap(IEnumerable<HotkeyBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        var items = bindings.ToArray();
        if (items.Length != CheatCatalog.All.Count || items.Any(item => item is null))
            throw new ArgumentException("Die Belegung muss für jeden der 17 Cheats genau einen Eintrag enthalten.");
        foreach (var item in items)
        {
            CheatCatalog.Get(item.CheatId);
            item.Validate();
        }
        if (items.Select(item => item.CheatId).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("Ein Cheat kommt mehrfach in der Belegung vor.");
        var duplicate = items.GroupBy(item => (item.Key, item.Modifiers)).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Tastenkonflikt: {duplicate.First().DisplayName} ist mehrfach belegt.");
        Bindings = Array.AsReadOnly(CheatCatalog.All.Select(cheat => items.Single(item => item.CheatId == cheat.Id)).ToArray());
    }

    public HotkeyBinding Get(string cheatId) => Bindings.Single(binding => binding.CheatId == cheatId);

    public string? FindConflict(HotkeyBinding candidate)
    {
        try { candidate.Validate(); CheatCatalog.Get(candidate.CheatId); }
        catch (ArgumentException exception) { return exception.Message; }
        var conflict = Bindings.FirstOrDefault(binding => binding.CheatId != candidate.CheatId
            && binding.Key == candidate.Key && binding.Modifiers == candidate.Modifiers);
        return conflict is null ? null : $"{candidate.DisplayName} ist bereits für „{CheatCatalog.Get(conflict.CheatId).Effect}“ belegt.";
    }

    public HotkeyMap WithBinding(HotkeyBinding candidate)
    {
        var conflict = FindConflict(candidate);
        if (conflict is not null) throw new ArgumentException(conflict);
        return new HotkeyMap(Bindings.Select(binding => binding.CheatId == candidate.CheatId ? candidate : binding));
    }

    public HotkeyMap WithModifier(HotkeyModifiers modifier)
    {
        OverlaySettings.ValidateModifier(modifier);
        return new HotkeyMap(Bindings.Select(binding => binding with
        {
            Modifiers = (binding.Modifiers & HotkeyModifiers.Shift) | modifier
        }));
    }

    public static HotkeyMap CreateDefault(HotkeyModifiers modifier = HotkeyModifiers.Control)
    {
        OverlaySettings.ValidateModifier(modifier);
        return new HotkeyMap(CheatCatalog.All.Select(cheat => new HotkeyBinding(cheat.Id, cheat.DefaultKey,
            modifier | (cheat.DefaultShift ? HotkeyModifiers.Shift : HotkeyModifiers.None))));
    }
}
