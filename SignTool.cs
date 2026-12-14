using System;
using System.Diagnostics;
using System.IO;
using System.Text;

// Signs a built setup with a .pfx certificate, using the signing support that
// comes with Windows PowerShell. No extra tool needs to be installed.
static class SignTool
{
    public static void Sign(string exePath, string pfxPath, string password)
    {
        if (!File.Exists(pfxPath))
            throw new FileNotFoundException("The certificate file was not found: " + pfxPath);

        string script = Path.Combine(Path.GetTempPath(), "fbsign_" + Guid.NewGuid().ToString("N") + ".ps1");
        try
        {
            File.WriteAllText(script, Script(Encode(pfxPath), Encode(password), Encode(exePath)),
                new UTF8Encoding(false));

            string output;
            if (Run(script, out output) != 0)
                throw new Exception("The installer could not be signed. " + LastLines(output));
        }
        finally
        {
            try
            {
                if (File.Exists(script)) File.Delete(script);
            }
            catch
            {
            }
        }
    }

    // The paths and the password travel as base64, so no character in them can
    // break the PowerShell script.
    static string Script(string pfx, string password, string exe)
    {
        return string.Join("\r\n", new string[]
        {
            "$ErrorActionPreference = 'Stop'",
            "$pfx = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + pfx + "'))",
            "$pw = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + password + "'))",
            "$exe = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + exe + "'))",
            "try {",
            "  try { $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($pfx, $pw) }",
            "  catch { [Console]::Error.WriteLine('The certificate could not be opened. Check the password.'); exit 1 }",
            "  try {",
            "    Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com' | Out-Null",
            "  } catch {",
            "    Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256 | Out-Null",
            "  }",
            "  $check = Get-AuthenticodeSignature -FilePath $exe",
            "  if ($check.SignerCertificate -eq $null) { throw 'Windows did not add a signature.' }",
            "} catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }",
            "exit 0",
            ""
        });
    }

    static string Encode(string text)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(text ?? ""));
    }

    static int Run(string scriptPath, out string output)
    {
        ProcessStartInfo info = new ProcessStartInfo("powershell.exe",
            "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + scriptPath + "\"");
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;

        using (Process process = Process.Start(info))
        {
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();
            output = (stderr + "\n" + stdout).Trim();
            return process.ExitCode;
        }
    }

    static string LastLines(string text)
    {
        string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return "";
        StringBuilder builder = new StringBuilder();
        for (int i = Math.Max(0, lines.Length - 3); i < lines.Length; i++)
            builder.AppendLine(lines[i]);
        return builder.ToString().Trim();
    }
}
