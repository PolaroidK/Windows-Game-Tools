namespace AoE4CheatTasten.Core;

public sealed record CheatDefinition(string Id, string Text, string Effect, HotkeyKey DefaultKey, bool DefaultShift = false);
