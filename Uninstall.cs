using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

// Copied into the install folder by the setup. It reads the list file with the
// same name, removes those files and the Desktop shortcut, then deletes itself.
static class UninstallProgram
{
    [STAThread]
    static int Main(string[] args)
    {
        bool silent = false;
        foreach (string raw in args)
        {
            if (raw.Trim().Trim('"').Equals("/S", StringComparison.OrdinalIgnoreCase))
                silent = true;
        }

        string self = Application.ExecutablePath;
        string folder = Path.GetDirectoryName(self);
        string listPath = Path.ChangeExtension(self, ".txt");

        string appName = "Application";
        string shortcutName = "";
        string appsKey = "";
        List<string> files = new List<string>();

        try
        {
            foreach (string line in File.ReadAllLines(listPath, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (key == "name" && value.Length > 0) appName = value;
                else if (key == "shortcut" && value.Length > 0) shortcutName = value;
                else if (key == "uninstallkey" && value.Length > 0) appsKey = value;
                else if (key == "file" && value.Length > 0) files.Add(value);
            }
        }
        catch (Exception ex)
        {
            if (silent)
            {
                Console.Error.WriteLine(ex.Message);
                return 2;
            }
            MessageBox.Show("Cannot read the uninstall list: " + ex.Message,
                appName + " Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }

        if (!silent)
        {
            DialogResult answer = MessageBox.Show(
                "Remove " + appName + " and its Desktop shortcut?",
                appName + " Uninstall",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return 1;
        }

        List<string> failed = new List<string>();

        if (shortcutName.Length > 0)
        {
            try
            {
                string lnk = Path.Combine(DesktopPath(), shortcutName);
                if (File.Exists(lnk)) File.Delete(lnk);
            }
            catch
            {
                failed.Add(shortcutName);
            }
        }

        string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        foreach (string relative in files)
        {
            string full = Path.GetFullPath(Path.Combine(folder, relative));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                if (File.Exists(full)) File.Delete(full);
            }
            catch
            {
                failed.Add(relative);
            }
        }

        RemoveEmptyFolders(folder);

        // The apps list entry stays if a file is left behind, so it can be tried again.
        if (failed.Count == 0) RemoveAppsEntry(appsKey);

        if (failed.Count > 0)
        {
            string text = "Some files could not be removed. Close the program and run this again."
                + Environment.NewLine + string.Join(Environment.NewLine, failed.ToArray());
            if (silent) Console.Error.WriteLine(text);
            else MessageBox.Show(text, appName + " Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else if (!silent)
        {
            MessageBox.Show("Removed " + appName + " and its Desktop shortcut.",
                appName + " Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        StartSelfDelete(self, folder);
        return failed.Count > 0 ? 1 : 0;
    }

    static void RemoveAppsEntry(string keyName)
    {
        if (keyName.Length == 0) return;
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(
                "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\" + keyName, false);
        }
        catch
        {
        }
    }

    static string DesktopPath()
    {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(dir))
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
        return dir;
    }

    static void RemoveEmptyFolders(string root)
    {
        try
        {
            string[] folders = Directory.GetDirectories(root, "*", SearchOption.AllDirectories);
            Array.Sort(folders, delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
            foreach (string folder in folders)
            {
                try
                {
                    if (Directory.GetFileSystemEntries(folder).Length == 0)
                        Directory.Delete(folder);
                }
                catch
                {
                }
            }
        }
        catch
        {
        }
    }

    // Windows will not delete the running program. A short wait lets this
    // program exit, then cmd removes it and the folder if the folder is empty.
    static void StartSelfDelete(string self, string folder)
    {
        try
        {
            string command = "/c ping -n 2 127.0.0.1 >nul & del /f /q \"" + self + "\" & rmdir \"" + folder + "\"";
            Process.Start(new ProcessStartInfo("cmd.exe", command)
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        catch
        {
        }
    }
}
