using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Sims4Translate.Core;

namespace Sims4Translate;
internal static class PackagedSmoke
{
    public static void Run(string root)
    {
        root = Path.GetFullPath(root);
        Directory.CreateDirectory(root);
        var store = new UserStore(Path.Combine(root, "profile"));
        var dictionaries = store.LoadMaster();
        var stbl = Stbl.Write(new[] { new StblString(1, "Hello {0.SimFirstName}", 7) });
        string source = Path.Combine(root, "source.package"), target = Path.Combine(root, "translation.package");
        Package.Create(new[] { new Resource(Resource.StblType, 0, 0, 7, 0, 1, (uint)stbl.Length, stbl) }).Save(source, false);
        var session = PackageSession.CreateWorkCopy(source, target);
        session.Rows[0].German = "Hallo {0.SimFirstName}";
        session.Save(target);
        if (Stbl.Read(Package.Load(target).Entries.Single().Data())[0].Text != "Hallo {0.SimFirstName}")
            throw new InvalidDataException("Installierte Package-Bearbeitung fehlgeschlagen.");
        var icon = BitmapFrame.Create(new Uri("pack://application:,,,/Sims4-Translate;component/Assets/sims4-translate.ico"));
        if (icon.PixelWidth < 16)
            throw new InvalidDataException("Eingebettetes Icon fehlt.");
        AtomicFile.Text(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new { product = "Sims4-Translate", version = "1.0", dictionaryCount = dictionaries.Count, packageRoundtrip = true, germanLocale = Package.Load(target).Entries[0].High >> 24, embeddedIcon = true }));
    }
}
