using System.ComponentModel;
using System.Runtime.InteropServices;
using AoE4CheatTasten.Core;
using AoE4CheatTasten.Game;

namespace AoE4CheatTasten.Input;

internal sealed class KeyboardInput(IGameDetector game, GameSession target, AppSettings settings, ModifierRelease modifiers)
{
    private readonly nint _layout = NativeMethods.GetKeyboardLayout(NativeMethods.GetWindowThreadProcessId(target.WindowHandle, out _));

    internal void Guard(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!game.IsForeground(target)) throw new OperationCanceledException("Das Spiel hat den Fokus verloren.");
        if (target.IsElevated == true && !game.State.IsAppElevated)
            throw new InvalidOperationException("UIPI: Das Spiel läuft als Administrator. Starte die App ebenfalls als Administrator.");
    }

    internal Task EnterAsync(CancellationToken token) => PressAsync([0x0D], token);

    internal async Task TypeAsync(string text, CancellationToken token)
    {
        // Vorab vollständig prüfen, damit kein halber Cheat bei ungeeignetem Layout entsteht.
        var strokes = text.Select(GetCharacterKeys).ToArray();
        for (var index = 0; index < strokes.Length; index++)
        {
            await PressAsync(strokes[index], token);
            if (index + 1 < strokes.Length && settings.CharacterDelayMs > 0)
                await Task.Delay(settings.CharacterDelayMs, token);
        }
    }

    private int[] GetCharacterKeys(char character)
    {
        var mapping = NativeMethods.VkKeyScanEx(character, _layout);
        if (mapping == -1 || ((mapping >> 8) & ~7) != 0)
            throw new InvalidOperationException($"Das Tastaturlayout des Spiels unterstützt das Zeichen „{character}“ nicht.");
        var result = new List<int>();
        if ((mapping & 0x100) != 0) result.Add(0xA0);
        if ((mapping & 0x200) != 0) result.Add(0xA2);
        if ((mapping & 0x400) != 0) result.Add(0xA4);
        result.Add(mapping & 0xFF);
        return result.ToArray();
    }

    private async Task PressAsync(int[] keys, CancellationToken token)
    {
        Guard(token);
        // Der Ziffernblock kann gehaltene Modifier zwischenzeitlich erneut melden.
        // Vor jedem eigenen Tastendruck lösen, bevor benötigte eigene Modifier folgen.
        modifiers.Release();
        var down = keys.Select(key => CreateKey(key, false, _layout)).ToArray();
        var up = keys.Reverse().Select(key => CreateKey(key, true, _layout)).ToArray();
        try
        {
            Send(down);
            if (settings.KeyHoldDelayMs > 0) await Task.Delay(settings.KeyHoldDelayMs, token);
        }
        finally
        {
            // Eigene Tastendrücke auch nach Abbruch lösen, damit Strg niemals hängen bleibt.
            Send(up);
        }
        Guard(token);
    }

    internal static NativeMethods.Input CreateKey(int key, bool up, nint layout)
    {
        var scan = NativeMethods.MapVirtualKeyEx((uint)key, 4, layout);
        if (scan == 0) throw new InvalidOperationException($"Kein Scancode für Taste 0x{key:X2} verfügbar.");
        return new NativeMethods.Input
        {
            Type = 1,
            Data = new NativeMethods.InputUnion
            {
                Keyboard = new NativeMethods.KeyboardInput
                {
                    Scan = (ushort)(scan & 0xFF),
                    ExtraInfo = NativeMethods.InputTag,
                    Flags = NativeMethods.Scancode | (up ? NativeMethods.KeyUp : 0)
                        | ((scan & 0xFF00) == 0xE000 ? NativeMethods.ExtendedKey : 0)
                }
            }
        };
    }

    internal static void Send(NativeMethods.Input[] inputs)
    {
        if (inputs.Length == 0) return;
        var count = NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());
        if (count != inputs.Length)
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"SendInput hat nur {count}/{inputs.Length} Ereignisse gesendet. Mögliche Ursache: UIPI oder Fokuswechsel.");
    }
}
