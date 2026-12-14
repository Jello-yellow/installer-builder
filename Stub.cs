using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Installer
{
    const string Magic = "FBINST01";
    const int FooterSize = 24;

    public static string AppName = "Application";
    public static string Version = "1.0";
    public static string ShortcutFile = "";
    public static string SelfPath = "";
    public static string LastUninstaller = "";
    public static string DisclaimerText = "";
    public static byte[] DisclaimerImage;

    static byte[] payloadZip;
    static byte[] iconBytes;
    static byte[] helperBytes;

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        SelfPath = Assembly.GetExecutingAssembly().Location;

        bool silent = false;
        bool noDesktop = false;
        string dirArg = null;
        foreach (string raw in args)
        {
            string a = raw.Trim().Trim('"');
            if (a.Equals("/S", StringComparison.OrdinalIgnoreCase))
                silent = true;
            else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase))
                dirArg = a.Substring(3).Trim('"');
            else if (a.Equals("/NODESKTOP", StringComparison.OrdinalIgnoreCase))
                noDesktop = true;
        }

        string problem;
        if (!LoadPayload(out problem))
        {
            if (silent)
            {
                Console.Error.WriteLine(problem);
                return 2;
            }
            MessageBox.Show(problem, "Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }

        if (silent)
        {
            try
            {
                string dir = string.IsNullOrEmpty(dirArg) ? DefaultInstallDir() : dirArg;
                RunInstall(dir, !noDesktop, null);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        if (DisclaimerText.Length > 0 || DisclaimerImage != null)
        {
            using (DisclaimerForm form = new DisclaimerForm())
            {
                if (form.ShowDialog() != DialogResult.OK)
                    return 1;
            }
        }

        Application.Run(new SetupForm(string.IsNullOrEmpty(dirArg) ? DefaultInstallDir() : dirArg));
        return 0;
    }

    static bool LoadPayload(out string problem)
    {
        problem = null;
        byte[] all;
        try
        {
            all = File.ReadAllBytes(SelfPath);
        }
        catch (Exception ex)
        {
            problem = "Cannot read this installer: " + ex.Message;
            return false;
        }

        // A signature is added after the payload, so the footer is not always
        // at the very end. Search backwards for it.
        int footer = FindFooter(all);
        if (footer < 0)
        {
            problem = "This file is not a valid installer.";
            return false;
        }

        long zipLen = BitConverter.ToInt64(all, footer);
        long cfgLen = BitConverter.ToInt64(all, footer + 8);
        long start = footer - cfgLen - zipLen;

        payloadZip = new byte[zipLen];
        Buffer.BlockCopy(all, (int)start, payloadZip, 0, (int)zipLen);

        string text = Encoding.UTF8.GetString(all, (int)(start + zipLen), (int)cfgLen);
        foreach (string line in text.Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            string key = line.Substring(0, eq).Trim();
            string value = line.Substring(eq + 1).Trim();
            if (key == "name" && value.Length > 0) AppName = value;
            else if (key == "version" && value.Length > 0) Version = value;
            else if (key == "shortcut" && value.Length > 0) ShortcutFile = value.Replace('/', Path.DirectorySeparatorChar);
            else if (key == "icon" && value.Length > 0)
            {
                try { iconBytes = Convert.FromBase64String(value); }
                catch { iconBytes = null; }
            }
            else if (key == "helper" && value.Length > 0)
            {
                try { helperBytes = Convert.FromBase64String(value); }
                catch { helperBytes = null; }
            }
            else if (key == "disclaimer" && value.Length > 0)
            {
                try { DisclaimerText = Encoding.UTF8.GetString(Convert.FromBase64String(value)); }
                catch { DisclaimerText = ""; }
            }
            else if (key == "image" && value.Length > 0)
            {
                try { DisclaimerImage = Convert.FromBase64String(value); }
                catch { DisclaimerImage = null; }
            }
        }

        if (ShortcutFile.Length == 0)
        {
            problem = "This installer has no file for the shortcut.";
            return false;
        }
        return true;
    }

    static int FindFooter(byte[] all)
    {
        byte[] magic = Encoding.ASCII.GetBytes(Magic);
        for (int i = all.Length - FooterSize; i >= 0; i--)
        {
            if (all[i + 16] != magic[0]) continue;

            bool matches = true;
            for (int j = 1; j < magic.Length; j++)
            {
                if (all[i + 16 + j] != magic[j])
                {
                    matches = false;
                    break;
                }
            }
            if (!matches) continue;

            long zipLen = BitConverter.ToInt64(all, i);
            long cfgLen = BitConverter.ToInt64(all, i + 8);
            long start = i - cfgLen - zipLen;
            if (zipLen <= 0 || cfgLen <= 0 || start < 0 || start >= i) continue;
            if (!StartsWithZipSignature(all, (int)start)) continue;
            return i;
        }
        return -1;
    }

    static bool StartsWithZipSignature(byte[] all, int offset)
    {
        if (offset + 4 > all.Length) return false;
        return all[offset] == (byte)'P' && all[offset + 1] == (byte)'K'
            && ((all[offset + 2] == 3 && all[offset + 3] == 4)
                || (all[offset + 2] == 5 && all[offset + 3] == 6));
    }

    public static string DefaultInstallDir()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            SafeName(AppName));
    }

    public static string SafeName(string name)
    {
        string clean = (name ?? "").Trim();
        foreach (char c in Path.GetInvalidFileNameChars())
            clean = clean.Replace(c, ' ');
        clean = clean.Trim();
        if (clean.Length == 0) clean = "Application";
        return clean;
    }

    static string DesktopPath()
    {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(dir))
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
        return dir;
    }

    public static string RunInstall(string targetDir, bool desktopShortcut, Action<int> report)
    {
        Directory.CreateDirectory(targetDir);
        List<string> copied = ExtractArchive(targetDir, report);

        string warning = null;
        string iconPath = null;
        if (iconBytes != null && iconBytes.Length > 0)
        {
            iconPath = SaveIconFile(targetDir);
            if (iconPath == null)
                warning = "The shortcut uses the app icon because the installer icon could not be saved.";
        }

        string target = Path.Combine(targetDir, ShortcutFile);

        string uninstaller = "";
        if (helperBytes != null && helperBytes.Length > 0)
        {
            try
            {
                uninstaller = WriteUninstaller(targetDir, copied, iconPath == null ? null : Path.GetFileName(iconPath));
            }
            catch
            {
                warning = AddWarning(warning, "The uninstall option could not be added.");
            }
        }
        LastUninstaller = uninstaller;

        if (uninstaller.Length > 0)
        {
            try
            {
                RegisterApp(targetDir, uninstaller, iconPath, target);
            }
            catch
            {
                warning = AddWarning(warning, "The app was not added to the Windows apps list.");
            }
        }

        if (!desktopShortcut)
            return warning;

        if (!File.Exists(target))
            return AddWarning(warning, "The shortcut file was not found: " + target);

        try
        {
            CreateShortcut(Path.Combine(DesktopPath(), SafeName(AppName) + ".lnk"), SafeName(AppName), target, iconPath);
        }
        catch (Exception ex)
        {
            return AddWarning(warning, "The files were copied, but the Desktop shortcut was not made: " + ex.Message);
        }
        return warning;
    }

    static string AddWarning(string first, string second)
    {
        return first == null ? second : first + " " + second;
    }

    // The uninstaller is a small program next to the app. Its list file holds
    // the files to delete and the Desktop shortcut name.
    static string WriteUninstaller(string targetDir, List<string> copiedFiles, string iconName)
    {
        string baseName = "Uninstall " + SafeName(AppName);
        string exeName = FreeName(targetDir, baseName, ".exe");
        string listName = Path.ChangeExtension(exeName, ".txt");

        List<string> lines = new List<string>();
        lines.Add("name=" + SafeName(AppName));
        lines.Add("shortcut=" + SafeName(AppName) + ".lnk");
        lines.Add("uninstallkey=" + AppsKeyName());
        foreach (string relative in copiedFiles)
            lines.Add("file=" + relative);
        if (!string.IsNullOrEmpty(iconName))
            lines.Add("file=" + iconName);
        lines.Add("file=" + listName);

        File.WriteAllBytes(Path.Combine(targetDir, exeName), helperBytes);
        File.WriteAllLines(Path.Combine(targetDir, listName), lines.ToArray(), Encoding.UTF8);
        return exeName;
    }

    static string AppsKeyName()
    {
        return "FB_" + SafeName(AppName);
    }

    // Adds the app to Windows Settings > Apps > Installed apps.
    static void RegisterApp(string targetDir, string uninstallerName, string iconPath, string shortcutTarget)
    {
        string uninstallerPath = Path.Combine(targetDir, uninstallerName);
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
            "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\" + AppsKeyName()))
        {
            key.SetValue("DisplayName", SafeName(AppName));
            key.SetValue("DisplayVersion", Version);
            key.SetValue("InstallLocation", targetDir);
            key.SetValue("DisplayIcon", !string.IsNullOrEmpty(iconPath)
                ? iconPath + ",0"
                : (shortcutTarget.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? shortcutTarget + ",0" : uninstallerPath));
            key.SetValue("UninstallString", "\"" + uninstallerPath + "\"");
            key.SetValue("QuietUninstallString", "\"" + uninstallerPath + "\" /S");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static string FreeName(string dir, string baseName, string extension)
    {
        string name = baseName + extension;
        for (int number = 2; File.Exists(Path.Combine(dir, name)); number++)
            name = baseName + " (" + number + ")" + extension;
        return name;
    }

    // Writes the icon next to the app without touching a file that came with
    // the app. A name already used by an app file gets a number. A file this
    // installer wrote before is reused, so installing again adds nothing.
    static string SaveIconFile(string targetDir)
    {
        string baseName = Path.Combine(targetDir, SafeName(AppName));
        string path = baseName + ".ico";
        for (int number = 2; File.Exists(path); number++)
        {
            if (SameFile(path, iconBytes)) return path;
            if (number > 50) return null;
            path = baseName + " (" + number + ").ico";
        }

        try
        {
            File.WriteAllBytes(path, iconBytes);
            File.SetAttributes(path, FileAttributes.Hidden);
            return path;
        }
        catch
        {
            return null;
        }
    }

    static bool SameFile(string path, byte[] data)
    {
        try
        {
            if (new FileInfo(path).Length != data.Length) return false;
            byte[] existing = File.ReadAllBytes(path);
            for (int i = 0; i < data.Length; i++)
            {
                if (existing[i] != data[i]) return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    static List<string> ExtractArchive(string targetDir, Action<int> report)
    {
        List<string> copied = new List<string>();
        using (ZipArchive zip = new ZipArchive(new MemoryStream(payloadZip), ZipArchiveMode.Read))
        {
            string root = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            int total = Math.Max(1, zip.Entries.Count);
            int done = 0;
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                string dest = Path.GetFullPath(Path.Combine(targetDir, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                done++;
                if (!dest.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    if (report != null) report(done * 100 / total);
                    continue;
                }
                if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\"))
                {
                    Directory.CreateDirectory(dest);
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    try
                    {
                        entry.ExtractToFile(dest, true);
                        copied.Add(entry.FullName.Replace('\\', '/'));
                    }
                    catch (Exception ex)
                    {
                        throw new IOException("Cannot write " + dest + ": " + ex.Message, ex);
                    }
                }
                if (report != null) report(done * 100 / total);
            }
        }
        return copied;
    }

    static void CreateShortcut(string lnkPath, string title, string targetPath, string iconPath)
    {
        string icon = iconPath;
        if (icon == null && targetPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            icon = targetPath;

        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null)
            throw new Exception("Windows Script Host is not available on this computer.");

        object shell = Activator.CreateInstance(shellType);
        object shortcut = null;
        try
        {
            shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type link = shortcut.GetType();
            link.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
            link.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(targetPath) });
            link.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { title });
            if (!string.IsNullOrEmpty(icon))
            {
                // A bad icon must not stop the shortcut from being made.
                try
                {
                    link.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { icon + ",0" });
                }
                catch
                {
                }
            }
            link.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, new object[0]);
        }
        finally
        {
            if (shortcut != null) Marshal.ReleaseComObject(shortcut);
            if (shell != null) Marshal.ReleaseComObject(shell);
        }
    }
}

class SetupForm : Form
{
    TextBox txtDir;
    CheckBox chkShortcut;
    Button btnBrowse;
    Button btnInstall;
    Button btnCancel;
    Button btnStart;
    ProgressBar bar;
    Label lblStatus;
    bool busy;
    string installedDir;

    public SetupForm(string startDir)
    {
        Text = Installer.AppName + " Setup";
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(520, 312);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);

        Label lblInfo = new Label();
        lblInfo.SetBounds(16, 16, 488, 42);
        lblInfo.Text = "This will install " + Installer.AppName + " " + Installer.Version
            + " on this computer, then add a shortcut to the Desktop.";

        Label lblFolder = new Label();
        lblFolder.SetBounds(16, 66, 200, 18);
        lblFolder.Text = "Install folder:";

        txtDir = new TextBox();
        txtDir.SetBounds(16, 86, 388, 24);
        txtDir.Text = startDir;

        btnBrowse = new Button();
        btnBrowse.SetBounds(412, 85, 92, 26);
        btnBrowse.Text = "Browse...";
        btnBrowse.Click += OnBrowse;

        chkShortcut = new CheckBox();
        chkShortcut.SetBounds(16, 124, 488, 24);
        chkShortcut.Text = "Create a shortcut to " + Installer.ShortcutFile + " on the Desktop";
        chkShortcut.Checked = true;

        bar = new ProgressBar();
        bar.SetBounds(16, 158, 488, 16);
        bar.Visible = false;

        lblStatus = new Label();
        lblStatus.SetBounds(16, 176, 488, 72);

        btnStart = new Button();
        btnStart.SetBounds(130, 264, 90, 32);
        btnStart.Text = "Start";
        btnStart.Visible = false;
        btnStart.Click += OnStart;

        btnInstall = new Button();
        btnInstall.SetBounds(226, 264, 88, 32);
        btnInstall.Text = "Install";
        btnInstall.Click += OnInstall;

        btnCancel = new Button();
        btnCancel.SetBounds(322, 264, 88, 32);
        btnCancel.Text = "Cancel";
        btnCancel.Click += OnCancel;

        Controls.Add(lblInfo);
        Controls.Add(lblFolder);
        Controls.Add(txtDir);
        Controls.Add(btnBrowse);
        Controls.Add(chkShortcut);
        Controls.Add(bar);
        Controls.Add(lblStatus);
        Controls.Add(btnStart);
        Controls.Add(btnInstall);
        Controls.Add(btnCancel);

        FormClosing += OnFormClosing;
    }

    void OnBrowse(object sender, EventArgs e)
    {
        using (FolderBrowserDialog dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Choose the folder to install into";
            dlg.SelectedPath = txtDir.Text;
            if (dlg.ShowDialog(this) == DialogResult.OK)
                txtDir.Text = dlg.SelectedPath;
        }
    }

    void OnInstall(object sender, EventArgs e)
    {
        string dir = txtDir.Text.Trim();
        if (dir.Length == 0)
        {
            MessageBox.Show(this, "Choose an install folder first.", "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            dir = Path.GetFullPath(dir);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "That folder is not valid: " + ex.Message, "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        busy = true;
        SetBusy(true);
        lblStatus.Text = "Installing...";
        bool desktop = chkShortcut.Checked;

        ThreadPool.QueueUserWorkItem(delegate
        {
            string warning = null;
            Exception error = null;
            try
            {
                warning = Installer.RunInstall(dir, desktop, OnProgress);
            }
            catch (Exception ex)
            {
                error = ex;
            }
            InvokeOnUi(delegate { Done(dir, warning, error); });
        });
    }

    void OnProgress(int percent)
    {
        InvokeOnUi(delegate { bar.Value = Math.Max(0, Math.Min(100, percent)); });
    }

    void Done(string dir, string warning, Exception error)
    {
        busy = false;
        SetBusy(false);
        btnInstall.Visible = false;
        btnCancel.Text = "Close";

        if (error != null)
        {
            lblStatus.Text = "Install failed: " + error.Message;
            btnInstall.Visible = true;
            btnInstall.Text = "Try again";
            return;
        }

        installedDir = dir;
        string hint = Installer.LastUninstaller.Length > 0
            ? Environment.NewLine + "To remove it, run " + Installer.LastUninstaller + " in that folder."
            : "";
        lblStatus.Text = "Installed to:" + Environment.NewLine + dir + hint
            + (warning != null ? Environment.NewLine + warning : "");
        btnStart.Visible = true;

        string target = Path.Combine(dir, Installer.ShortcutFile);
        bool canStart = File.Exists(target) && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
        btnStart.Enabled = true;
        if (!canStart) btnStart.Text = "Open folder";
    }

    void OnStart(object sender, EventArgs e)
    {
        string target = Path.Combine(installedDir, Installer.ShortcutFile);
        try
        {
            if (!File.Exists(target) || !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                Process.Start("explorer.exe", "/select,\"" + target + "\"");
            else
                Process.Start(new ProcessStartInfo(target) { WorkingDirectory = installedDir, UseShellExecute = true });
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Cannot start the program: " + ex.Message, "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void OnCancel(object sender, EventArgs e)
    {
        if (busy) return;
        Close();
    }

    void OnFormClosing(object sender, FormClosingEventArgs e)
    {
        if (busy) e.Cancel = true;
    }

    void SetBusy(bool value)
    {
        txtDir.Enabled = !value;
        btnBrowse.Enabled = !value;
        chkShortcut.Enabled = !value;
        btnInstall.Enabled = !value;
        bar.Visible = value;
        bar.Value = 0;
        UseWaitCursor = value;
    }

    void InvokeOnUi(MethodInvoker action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            BeginInvoke(action);
        }
        catch (InvalidOperationException)
        {
        }
    }
}

class DisclaimerForm : Form
{
    CheckBox chkRead;
    Button btnContinue;

    public DisclaimerForm()
    {
        Text = Installer.AppName + " Setup";
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(560, 440);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);

        Label heading = new Label();
        heading.SetBounds(16, 14, 528, 20);
        heading.Text = "Please read this before you install " + Installer.AppName + ".";

        bool hasText = Installer.DisclaimerText.Length > 0;
        bool hasImage = Installer.DisclaimerImage != null;

        if (hasImage && hasText)
        {
            Controls.Add(MakePicture(16, 42, 528, 140));
            Controls.Add(MakeText(16, 190, 528, 152));
        }
        else if (hasImage)
        {
            Controls.Add(MakePicture(16, 42, 528, 300));
        }
        else if (hasText)
        {
            Controls.Add(MakeText(16, 42, 528, 300));
        }

        chkRead = new CheckBox();
        chkRead.SetBounds(16, 352, 528, 24);
        chkRead.Text = "I have read this disclaimer.";
        chkRead.CheckedChanged += OnChecked;

        btnContinue = new Button();
        btnContinue.SetBounds(330, 388, 100, 32);
        btnContinue.Text = "Continue";
        btnContinue.Enabled = false;
        btnContinue.Click += OnContinue;

        Button btnCancel = new Button();
        btnCancel.SetBounds(440, 388, 100, 32);
        btnCancel.Text = "Cancel";
        btnCancel.DialogResult = DialogResult.Cancel;

        Controls.Add(heading);
        Controls.Add(chkRead);
        Controls.Add(btnContinue);
        Controls.Add(btnCancel);

        AcceptButton = btnContinue;
        CancelButton = btnCancel;
        ActiveControl = chkRead;
    }

    static TextBox MakeText(int x, int y, int width, int height)
    {
        TextBox box = new TextBox();
        box.SetBounds(x, y, width, height);
        box.Multiline = true;
        box.ReadOnly = true;
        box.WordWrap = true;
        box.ScrollBars = ScrollBars.Vertical;
        box.BackColor = Color.White;
        box.TabStop = false;
        box.Text = Installer.DisclaimerText;
        box.SelectionStart = 0;
        box.SelectionLength = 0;
        return box;
    }

    static PictureBox MakePicture(int x, int y, int width, int height)
    {
        PictureBox picture = new PictureBox();
        picture.SetBounds(x, y, width, height);
        picture.BorderStyle = BorderStyle.FixedSingle;
        picture.SizeMode = PictureBoxSizeMode.Zoom;
        try
        {
            using (MemoryStream stream = new MemoryStream(Installer.DisclaimerImage))
            using (Image image = Image.FromStream(stream))
            {
                picture.Image = new Bitmap(image);
            }
        }
        catch
        {
            picture.Visible = false;
        }
        return picture;
    }

    void OnChecked(object sender, EventArgs e)
    {
        btnContinue.Enabled = chkRead.Checked;
    }

    void OnContinue(object sender, EventArgs e)
    {
        DialogResult = DialogResult.OK;
    }
}
