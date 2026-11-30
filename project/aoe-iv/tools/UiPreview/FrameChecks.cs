using System.Runtime.InteropServices;
using AoE4CheatTasten.UI;

internal static class FrameChecks
{
    public static void Validate(ThemedForm form)
    {
        if (form.FormBorderStyle != FormBorderStyle.None)
            throw new InvalidOperationException("Ein nativer Fensterrahmen ist noch aktiv.");
        AssertHit(form, new Point(100, 20), 2); // HTCAPTION
        AssertInputTarget(form, new Point(100, 20), form);
        AssertHit(form, new Point(1, 100), form.Resizable ? 10 : 1); // HTLEFT / HTCLIENT
        AssertHit(form, new Point(1, 1), form.Resizable ? 13 : 2); // HTTOPLEFT / HTCAPTION
        if (form.Resizable) AssertInputTarget(form, new Point(0, 100), form);
        foreach (var button in Program.Descendants(form).OfType<Button>().Where(button => button.Name.StartsWith("Caption")))
        {
            var center = button.PointToScreen(new Point(button.Width / 2, button.Height / 2));
            AssertHit(form, form.PointToClient(center), 1); // Fensterknöpfe dürfen nicht als Ziehfläche gelten.
            AssertInputTarget(form, form.PointToClient(center), button);
        }
        ValidateActivation(form);
        if (!form.Resizable) return;
        var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<MinMaxInfo>());
        try
        {
            Marshal.StructureToPtr(new MinMaxInfo(), pointer, false);
            SendMessage(form.Handle, 0x0024, 0, pointer);
            var info = Marshal.PtrToStructure<MinMaxInfo>(pointer);
            var screen = Screen.FromHandle(form.Handle);
            if (info.MaxSize != new Point(screen.WorkingArea.Width, screen.WorkingArea.Height)
                || info.MaxPosition != new Point(screen.WorkingArea.Left - screen.Bounds.Left, screen.WorkingArea.Top - screen.Bounds.Top))
                throw new InvalidOperationException("Maximieren würde die verfügbare Arbeitsfläche überschreiten.");
        }
        finally { Marshal.FreeHGlobal(pointer); }
        Console.WriteLine("Eigener Fensterrahmen: Ziehfläche, Größenänderung und Maximiergrenzen per Windows-Nachrichten geprüft.");
    }

    private static void AssertInputTarget(Form form, Point clientPoint, Control expected)
    {
        var screenPoint = form.PointToScreen(clientPoint);
        Control target = form;
        while (target.GetChildAtPoint(target.PointToClient(screenPoint), GetChildAtPointSkip.Invisible) is { } child)
            target = child;
        // Wie Windows beim HTTRANSPARENT-Ergebnis alle darunterliegenden Rahmencontainer prüfen.
        while (SendMessage(target.Handle, 0x0084, 0, Pack(screenPoint)) == -1 && target.Parent is { } parent)
            target = parent;
        if (target != expected)
            throw new InvalidOperationException($"Die Maus erreicht bei {clientPoint} {target.GetType().Name} statt {expected.GetType().Name}.");
    }

    private static void ValidateActivation(ThemedForm form)
    {
        var bounds = form.Bounds;
        foreach (var active in new nint[] { 0, 1, 0, 1 })
        {
            if (SendMessage(form.Handle, 0x0086, active, 0) != 1 && active == 0)
                throw new InvalidOperationException("Der eigene Rahmen verhindert den Fokuswechsel.");
            SendMessage(form.Handle, 0x0085, 1, 0); // WM_NCPAINT nach Fokuswechsel oder Freilegen.
            AssertInputTarget(form, new Point(100, 20), form);
            if (form.Bounds != bounds || form.ClientSize != form.Size)
                throw new InvalidOperationException("Der Fokuswechsel hat den eigenen Fensterrahmen verschoben.");
        }
        var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<RectangleEdges>());
        try
        {
            var rectangle = new RectangleEdges { Left = 10, Top = 20, Right = 910, Bottom = 720 };
            Marshal.StructureToPtr(rectangle, pointer, false);
            SendMessage(form.Handle, 0x0083, 0, pointer); // WM_NCCALCSIZE ohne NCCALCSIZE_PARAMS.
            var actual = Marshal.PtrToStructure<RectangleEdges>(pointer);
            if (actual.Left != rectangle.Left || actual.Top != rectangle.Top || actual.Right != rectangle.Right || actual.Bottom != rectangle.Bottom)
                throw new InvalidOperationException("Windows zieht weiterhin einen nativen Rahmen von der Clientfläche ab.");
        }
        finally { Marshal.FreeHGlobal(pointer); }
        Console.WriteLine("Fokuswechsel und tatsächlicher Mausweg durch die Titelleisten-Container geprüft.");
    }

    private static void AssertHit(Form form, Point clientPoint, int expected)
    {
        var point = form.PointToScreen(clientPoint);
        if (SendMessage(form.Handle, 0x0084, 0, Pack(point)) != expected)
            throw new InvalidOperationException($"Fehlerhafte Fenster-Ziehfläche bei {clientPoint}.");
    }

    private static nint Pack(Point point) => (nint)((point.X & 0xffff) | ((point.Y & 0xffff) << 16));

    [StructLayout(LayoutKind.Sequential)]
    private struct RectangleEdges
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
    }

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, uint message, nint wParam, nint lParam);
}
