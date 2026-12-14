using System;
using System.IO;
using System.IO.Compression;
using System.Text;

// The parts the builder puts into one setup .exe.
class SetupOptions
{
    public string Folder;
    public string ShortcutFile;
    public string AppName;
    public string Version;
    public string OutputFile;
    public string IconFile;
    public string DisclaimerText;
    public string DisclaimerImage;
    public byte[] Stub;
    public byte[] Uninstaller;
}

// Writes one setup .exe: the stub program, then the zipped folder, then a small
// text config and a fixed footer. Stub.cs reads that footer from the end of the file.
static class PackageBuilder
{
    public const string Magic = "FBINST01";

    public static void Create(SetupOptions options)
    {
        if (!Directory.Exists(options.Folder))
            throw new DirectoryNotFoundException("The folder to install was not found: " + options.Folder);
        if (string.IsNullOrEmpty(options.ShortcutFile))
            throw new ArgumentException("Choose the file for the Desktop shortcut.");
        if (!File.Exists(Path.Combine(options.Folder, options.ShortcutFile)))
            throw new FileNotFoundException("The shortcut file was not found: " + options.ShortcutFile);
        if (options.Stub == null || options.Stub.Length == 0)
            throw new ArgumentException("The installer stub is missing. Run build.cmd first.");

        string tempZip = Path.Combine(Path.GetTempPath(), "fbpack_" + Guid.NewGuid().ToString("N") + ".zip");
        string tempStub = null;
        try
        {
            ZipFile.CreateFromDirectory(options.Folder, tempZip, CompressionLevel.Optimal, false);

            // The icon goes onto a copy of the stub before the files are added.
            // Windows rewrites the whole exe when it changes a resource, which
            // would cut off anything stored after the stub.
            byte[] icon = string.IsNullOrEmpty(options.IconFile) ? null : File.ReadAllBytes(options.IconFile);
            byte[] setupStub = options.Stub;
            if (icon != null)
            {
                tempStub = Path.Combine(Path.GetTempPath(), "fbstub_" + Guid.NewGuid().ToString("N") + ".exe");
                File.WriteAllBytes(tempStub, options.Stub);
                IconTool.Apply(tempStub, icon);
                setupStub = File.ReadAllBytes(tempStub);
            }

            string configText = "name=" + OneLine(options.AppName) + "\n"
                + "version=" + OneLine(string.IsNullOrEmpty(options.Version) ? "1.0" : options.Version) + "\n"
                + "shortcut=" + options.ShortcutFile.Replace('\\', '/') + "\n";
            if (icon != null)
                configText += "icon=" + Convert.ToBase64String(icon) + "\n";
            if (options.Uninstaller != null && options.Uninstaller.Length > 0)
                configText += "helper=" + Convert.ToBase64String(options.Uninstaller) + "\n";
            if (!string.IsNullOrEmpty(options.DisclaimerText))
                configText += "disclaimer=" + Convert.ToBase64String(Encoding.UTF8.GetBytes(options.DisclaimerText)) + "\n";
            if (!string.IsNullOrEmpty(options.DisclaimerImage))
                configText += "image=" + Convert.ToBase64String(File.ReadAllBytes(options.DisclaimerImage)) + "\n";

            byte[] config = Encoding.UTF8.GetBytes(configText);
            byte[] zip = File.ReadAllBytes(tempZip);

            string fullOut = Path.GetFullPath(options.OutputFile);
            string parent = Path.GetDirectoryName(fullOut);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);

            using (FileStream stream = new FileStream(fullOut, FileMode.Create, FileAccess.Write))
            {
                stream.Write(setupStub, 0, setupStub.Length);
                stream.Write(zip, 0, zip.Length);
                stream.Write(config, 0, config.Length);
                stream.Write(BitConverter.GetBytes((long)zip.Length), 0, 8);
                stream.Write(BitConverter.GetBytes((long)config.Length), 0, 8);
                byte[] magic = Encoding.ASCII.GetBytes(Magic);
                stream.Write(magic, 0, magic.Length);
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempZip)) File.Delete(tempZip);
                if (tempStub != null && File.Exists(tempStub)) File.Delete(tempStub);
            }
            catch
            {
            }
        }
    }

    static string OneLine(string text)
    {
        string clean = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        return clean.Length == 0 ? "Application" : clean;
    }
}
