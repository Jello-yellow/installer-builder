using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

// Puts the pictures from an .ico file into a built .exe, so the setup file
// shows that icon in Explorer and on its own window.
static class IconTool
{
    const int RT_ICON = 3;
    const int RT_GROUP_ICON = 14;
    const ushort LangNeutral = 0;

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr BeginUpdateResource(string fileName, bool deleteExisting);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool UpdateResource(IntPtr update, IntPtr type, IntPtr name, ushort language, byte[] data, uint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool EndUpdateResource(IntPtr update, bool discard);

    public static void Apply(string exePath, byte[] file)
    {
        if (file == null || file.Length < 6 || file[0] != 0 || file[1] != 0 || file[2] != 1 || file[3] != 0)
            throw new InvalidDataException("The icon file is not a valid .ico file.");

        int count = BitConverter.ToUInt16(file, 4);
        if (count == 0)
            throw new InvalidDataException("The icon file has no pictures in it.");

        List<byte[]> images = new List<byte[]>();
        byte[] group;

        using (MemoryStream stream = new MemoryStream())
        {
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)count);

                for (int i = 0; i < count; i++)
                {
                    int at = 6 + i * 16;
                    if (at + 16 > file.Length)
                        throw new InvalidDataException("The icon file is damaged.");

                    byte width = file[at];
                    byte height = file[at + 1];
                    byte colors = file[at + 2];
                    byte reserved = file[at + 3];
                    ushort planes = BitConverter.ToUInt16(file, at + 4);
                    ushort bits = BitConverter.ToUInt16(file, at + 6);
                    int size = BitConverter.ToInt32(file, at + 8);
                    int offset = BitConverter.ToInt32(file, at + 12);

                    if (size <= 0 || offset < 0 || (long)offset + size > file.Length)
                        throw new InvalidDataException("The icon file is damaged.");

                    byte[] image = new byte[size];
                    Buffer.BlockCopy(file, offset, image, 0, size);
                    images.Add(image);

                    writer.Write(width);
                    writer.Write(height);
                    writer.Write(colors);
                    writer.Write(reserved);
                    writer.Write(planes);
                    writer.Write(bits);
                    writer.Write(size);
                    writer.Write((ushort)(i + 1));
                }
            }
            group = stream.ToArray();
        }

        IntPtr update = BeginUpdateResource(exePath, false);
        if (update == IntPtr.Zero)
            throw new IOException("Cannot open the installer file to set its icon (error "
                + Marshal.GetLastWin32Error() + ").");

        bool done = false;
        try
        {
            for (int i = 0; i < images.Count; i++)
            {
                if (!UpdateResource(update, (IntPtr)RT_ICON, (IntPtr)(i + 1), LangNeutral,
                        images[i], (uint)images[i].Length))
                    throw new IOException("Cannot write the icon pictures into the installer (error "
                        + Marshal.GetLastWin32Error() + ").");
            }
            if (!UpdateResource(update, (IntPtr)RT_GROUP_ICON, (IntPtr)1, LangNeutral,
                    group, (uint)group.Length))
                throw new IOException("Cannot write the icon into the installer (error "
                    + Marshal.GetLastWin32Error() + ").");
            done = true;
        }
        finally
        {
            EndUpdateResource(update, !done);
        }
    }
}
