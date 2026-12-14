using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

static class BuilderProgram
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new BuilderForm());
    }
}

class BuilderForm : Form
{
    TextBox txtFolder;
    ComboBox cboFile;
    TextBox txtName;
    TextBox txtVersion;
    TextBox txtOutput;
    TextBox txtIcon;
    TextBox txtDisclaimer;
    TextBox txtImage;
    TextBox txtPfx;
    TextBox txtPassword;
    Button btnFolder;
    Button btnOutput;
    Button btnIcon;
    Button btnDisclaimer;
    Button btnImage;
    Button btnPfx;
    Button btnBuild;
    Label lblStatus;
    string loadedFolder;

    public BuilderForm()
    {
        Text = "Installer Builder";
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(640, 672);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);

        Label lblFolder = new Label();
        lblFolder.SetBounds(16, 14, 500, 18);
        lblFolder.Text = "1. Folder to install (all files and subfolders):";

        txtFolder = new TextBox();
        txtFolder.SetBounds(16, 36, 500, 24);

        btnFolder = new Button();
        btnFolder.SetBounds(524, 35, 100, 26);
        btnFolder.Text = "Browse...";
        btnFolder.Click += OnPickFolder;

        Label lblFile = new Label();
        lblFile.SetBounds(16, 74, 600, 18);
        lblFile.Text = "2. File the Desktop shortcut opens:";

        cboFile = new ComboBox();
        cboFile.SetBounds(16, 96, 608, 24);
        cboFile.DropDownStyle = ComboBoxStyle.DropDownList;

        Label lblName = new Label();
        lblName.SetBounds(16, 134, 380, 18);
        lblName.Text = "3. Application name:";

        txtName = new TextBox();
        txtName.SetBounds(16, 156, 380, 24);

        Label lblVersion = new Label();
        lblVersion.SetBounds(408, 158, 58, 18);
        lblVersion.Text = "Version:";

        txtVersion = new TextBox();
        txtVersion.SetBounds(470, 156, 154, 24);
        txtVersion.Text = "1.0";

        Label lblOut = new Label();
        lblOut.SetBounds(16, 194, 600, 18);
        lblOut.Text = "4. Save the installer as:";

        txtOutput = new TextBox();
        txtOutput.SetBounds(16, 216, 500, 24);

        btnOutput = new Button();
        btnOutput.SetBounds(524, 215, 100, 26);
        btnOutput.Text = "Browse...";
        btnOutput.Click += OnPickOutput;

        Label lblIcon = new Label();
        lblIcon.SetBounds(16, 254, 600, 18);
        lblIcon.Text = "5. Icon for the installer (.ico file, optional):";

        txtIcon = new TextBox();
        txtIcon.SetBounds(16, 276, 500, 24);

        btnIcon = new Button();
        btnIcon.SetBounds(524, 275, 100, 26);
        btnIcon.Text = "Browse...";
        btnIcon.Click += OnPickIcon;

        Label lblDisclaimer = new Label();
        lblDisclaimer.SetBounds(16, 314, 600, 18);
        lblDisclaimer.Text = "6. Disclaimer text (type it here, or load a .txt file):";

        txtDisclaimer = new TextBox();
        txtDisclaimer.SetBounds(16, 336, 500, 72);
        txtDisclaimer.Multiline = true;
        txtDisclaimer.ScrollBars = ScrollBars.Vertical;
        txtDisclaimer.WordWrap = true;

        btnDisclaimer = new Button();
        btnDisclaimer.SetBounds(524, 335, 100, 26);
        btnDisclaimer.Text = "Load file...";
        btnDisclaimer.Click += OnPickDisclaimer;

        Label lblImage = new Label();
        lblImage.SetBounds(16, 416, 600, 18);
        lblImage.Text = "7. Disclaimer picture (.png, .jpg, .bmp, .gif, optional):";

        txtImage = new TextBox();
        txtImage.SetBounds(16, 438, 500, 24);

        btnImage = new Button();
        btnImage.SetBounds(524, 437, 100, 26);
        btnImage.Text = "Browse...";
        btnImage.Click += OnPickImage;

        Label lblSign = new Label();
        lblSign.SetBounds(16, 476, 600, 18);
        lblSign.Text = "8. Sign the installer (.pfx certificate, optional):";

        txtPfx = new TextBox();
        txtPfx.SetBounds(16, 498, 500, 24);

        btnPfx = new Button();
        btnPfx.SetBounds(524, 497, 100, 26);
        btnPfx.Text = "Browse...";
        btnPfx.Click += OnPickPfx;

        Label lblPassword = new Label();
        lblPassword.SetBounds(16, 532, 90, 18);
        lblPassword.Text = "Password:";

        txtPassword = new TextBox();
        txtPassword.SetBounds(110, 530, 406, 24);
        txtPassword.UseSystemPasswordChar = true;

        lblStatus = new Label();
        lblStatus.SetBounds(16, 560, 608, 52);
        lblStatus.Text = "Choose a folder to start.";

        Label lblHint = new Label();
        lblHint.SetBounds(16, 624, 460, 20);
        lblHint.Text = "The setup copies the folder, then adds the shortcut.";
        lblHint.ForeColor = Color.Gray;

        btnBuild = new Button();
        btnBuild.SetBounds(492, 616, 132, 36);
        btnBuild.Text = "Build installer";
        btnBuild.Click += OnBuild;

        Controls.Add(lblFolder);
        Controls.Add(txtFolder);
        Controls.Add(btnFolder);
        Controls.Add(lblFile);
        Controls.Add(cboFile);
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblVersion);
        Controls.Add(txtVersion);
        Controls.Add(lblOut);
        Controls.Add(txtOutput);
        Controls.Add(btnOutput);
        Controls.Add(lblIcon);
        Controls.Add(txtIcon);
        Controls.Add(btnIcon);
        Controls.Add(lblDisclaimer);
        Controls.Add(txtDisclaimer);
        Controls.Add(btnDisclaimer);
        Controls.Add(lblImage);
        Controls.Add(txtImage);
        Controls.Add(btnImage);
        Controls.Add(lblSign);
        Controls.Add(txtPfx);
        Controls.Add(btnPfx);
        Controls.Add(lblPassword);
        Controls.Add(txtPassword);
        Controls.Add(lblStatus);
        Controls.Add(lblHint);
        Controls.Add(btnBuild);
    }

    void OnPickFolder(object sender, EventArgs e)
    {
        using (FolderBrowserDialog dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Choose the folder to put in the installer";
            if (Directory.Exists(txtFolder.Text)) dlg.SelectedPath = txtFolder.Text;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            txtFolder.Text = dlg.SelectedPath;
            LoadFolder(dlg.SelectedPath);
        }
    }

    // Fills the file list for a folder, whether it was picked or typed in.
    void LoadFolder(string folder)
    {
        LoadFiles(folder);
        loadedFolder = folder;
        if (txtName.Text.Trim().Length == 0)
            txtName.Text = Path.GetFileName(folder.TrimEnd('\\', '/'));
        if (txtOutput.Text.Trim().Length == 0)
            txtOutput.Text = Path.Combine(DesktopPath(), SafeName(txtName.Text) + " Setup.exe");
        lblStatus.Text = cboFile.Items.Count + " file(s) found.";
    }

    void LoadFiles(string folder)
    {
        cboFile.Items.Clear();
        try
        {
            List<string> relative = new List<string>();
            string prefix = folder.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                relative.Add(file.Substring(prefix.Length));
                if (relative.Count >= 2000) break;
            }
            relative.Sort(delegate(string a, string b)
            {
                bool exeA = a.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
                bool exeB = b.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
                if (exeA != exeB) return exeA ? -1 : 1;
                return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });
            foreach (string item in relative) cboFile.Items.Add(item);
            if (cboFile.Items.Count > 0) cboFile.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Cannot read that folder: " + ex.Message;
        }
    }

    void OnPickOutput(object sender, EventArgs e)
    {
        using (SaveFileDialog dlg = new SaveFileDialog())
        {
            dlg.Title = "Save the installer";
            dlg.Filter = "Program (*.exe)|*.exe";
            dlg.OverwritePrompt = true;
            dlg.FileName = SafeName(txtName.Text) + " Setup.exe";
            string current = txtOutput.Text.Trim();
            try
            {
                if (current.Length > 0)
                {
                    dlg.InitialDirectory = Path.GetDirectoryName(Path.GetFullPath(current));
                    dlg.FileName = Path.GetFileName(current);
                }
                else
                {
                    dlg.InitialDirectory = DesktopPath();
                }
            }
            catch
            {
            }
            if (dlg.ShowDialog(this) == DialogResult.OK)
                txtOutput.Text = dlg.FileName;
        }
    }

    void OnPickIcon(object sender, EventArgs e)
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Choose the icon for the installer";
            dlg.Filter = "Icon (*.ico)|*.ico";
            dlg.CheckFileExists = true;
            if (dlg.ShowDialog(this) == DialogResult.OK)
                txtIcon.Text = dlg.FileName;
        }
    }

    void OnPickPfx(object sender, EventArgs e)
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Choose the certificate for signing";
            dlg.Filter = "Certificate (*.pfx)|*.pfx|All files (*.*)|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK)
                txtPfx.Text = dlg.FileName;
        }
    }

    void OnPickDisclaimer(object sender, EventArgs e)
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Load the disclaimer text";
            dlg.Filter = "Text (*.txt)|*.txt|All files (*.*)|*.*";
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                txtDisclaimer.Text = File.ReadAllText(dlg.FileName);
            }
            catch (Exception ex)
            {
                Warn("Cannot read that file: " + ex.Message);
            }
        }
    }

    void OnPickImage(object sender, EventArgs e)
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Choose the disclaimer picture";
            dlg.Filter = "Picture (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";
            if (dlg.ShowDialog(this) == DialogResult.OK)
                txtImage.Text = dlg.FileName;
        }
    }

    void OnBuild(object sender, EventArgs e)
    {
        string folder = txtFolder.Text.Trim();
        if (!Directory.Exists(folder))
        {
            Warn("Choose a folder that exists.");
            return;
        }
        if (folder != loadedFolder)
        {
            LoadFolder(folder);
            Refresh();
        }

        string shortcut = cboFile.SelectedItem as string;
        string name = txtName.Text.Trim();
        string version = txtVersion.Text.Replace("\r", " ").Replace("\n", " ").Trim();
        if (version.Length == 0) version = "1.0";
        string output = txtOutput.Text.Trim();

        if (shortcut == null)
        {
            Warn("Choose the file that the Desktop shortcut must open.");
            return;
        }
        if (name.Length == 0)
        {
            Warn("Type an application name.");
            return;
        }
        if (output.Length == 0)
        {
            Warn("Choose where to save the installer.");
            return;
        }
        if (!output.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) output += ".exe";

        string icon = txtIcon.Text.Trim();
        if (icon.Length > 0 && !File.Exists(icon))
        {
            Warn("The icon file was not found:" + Environment.NewLine + icon);
            return;
        }

        string disclaimerText = txtDisclaimer.Text.Trim().Length > 0 ? txtDisclaimer.Text : null;

        string pfx = txtPfx.Text.Trim();
        if (pfx.Length > 0 && !File.Exists(pfx))
        {
            Warn("The certificate file was not found:" + Environment.NewLine + pfx);
            return;
        }

        string imageFile = txtImage.Text.Trim();
        if (imageFile.Length > 0)
        {
            if (!File.Exists(imageFile))
            {
                Warn("The disclaimer picture was not found:" + Environment.NewLine + imageFile);
                return;
            }
            try
            {
                using (FileStream check = File.OpenRead(imageFile))
                using (Image picture = Image.FromStream(check))
                {
                }
            }
            catch
            {
                Warn("That file is not a picture the setup can show. Use a .png, .jpg, .bmp or .gif file.");
                return;
            }
        }

        byte[] stub;
        byte[] uninstallStub;
        try
        {
            stub = ReadResource("StubPayload");
            uninstallStub = ReadResource("UninstallStub");
        }
        catch (Exception ex)
        {
            Warn("Cannot read the installer parts: " + ex.Message + Environment.NewLine + "Run build.cmd first.");
            return;
        }

        UseWaitCursor = true;
        btnBuild.Enabled = false;
        lblStatus.Text = "Building the installer...";
        Refresh();

        try
        {
            SetupOptions options = new SetupOptions();
            options.Folder = folder;
            options.ShortcutFile = shortcut;
            options.AppName = name;
            options.Version = version;
            options.OutputFile = output;
            options.IconFile = icon;
            options.DisclaimerText = disclaimerText;
            options.DisclaimerImage = imageFile;
            options.Stub = stub;
            options.Uninstaller = uninstallStub;
            PackageBuilder.Create(options);

            if (pfx.Length > 0)
            {
                lblStatus.Text = "Signing the installer...";
                Refresh();
                try
                {
                    SignTool.Sign(Path.GetFullPath(output), pfx, txtPassword.Text);
                }
                catch
                {
                    try { File.Delete(output); } catch { }
                    throw;
                }
            }

            lblStatus.Text = "Installer saved:" + Environment.NewLine + Path.GetFullPath(output);
            string ready = pfx.Length > 0 ? "The installer is ready and signed." : "The installer is ready.";
            if (MessageBox.Show(this, ready + Environment.NewLine + Environment.NewLine
                + Path.GetFullPath(output) + Environment.NewLine + Environment.NewLine
                + "Open the folder that holds it?", "Installer Builder",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                Process.Start("explorer.exe", "/select,\"" + Path.GetFullPath(output) + "\"");
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Build failed: " + ex.Message;
            MessageBox.Show(this, ex.Message, "Installer Builder", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
            btnBuild.Enabled = true;
        }
    }

    static byte[] ReadResource(string name)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (stream == null) throw new Exception("the " + name + " part is missing");
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }
    }

    static string DesktopPath()
    {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(dir))
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
        return dir;
    }

    static string SafeName(string name)
    {
        string clean = (name ?? "").Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) clean = clean.Replace(c, ' ');
        clean = clean.Trim();
        return clean.Length == 0 ? "Application" : clean;
    }

    void Warn(string message)
    {
        MessageBox.Show(this, message, "Installer Builder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
