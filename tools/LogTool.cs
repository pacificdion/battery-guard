// Battery Guard - Copyright (C) 2026 Dion Fabian. Free software under the GNU General Public License v3.0; see LICENSE.
// The developer's tool for logs that users choose to send (not shipped).
//
//   LogTool new <folder>                         makes the key pair: logs-private.xml (keep it
//                                                secret, never commit it) and logs-public.xml
//   LogTool open <logs-private.xml> <file> <dir>  checks and decrypts a BatteryGuard-logs file
//
// A logs file can only be read with logs-private.xml. Its format is in LogExport.cs.
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using BatteryGuard;

static class LogTool
{
    static int Main(string[] args)
    {
        try
        {
            if (args.Length == 2 && args[0] == "new") return New(args[1]);
            if (args.Length == 4 && args[0] == "open") return Open(File.ReadAllText(args[1]), File.ReadAllText(args[2]), args[3]);
            Console.Error.WriteLine("Usage: LogTool new <folder> | open <logs-private.xml> <logs file> <output folder>");
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    static int New(string folder)
    {
        string priv = Path.Combine(folder, "logs-private.xml"), pub = Path.Combine(folder, "logs-public.xml");
        if (File.Exists(priv)) throw new Exception(priv + " already exists. Replacing it would make logs already sent unreadable.");
        Directory.CreateDirectory(folder);
        using (var rsa = new RSACryptoServiceProvider(3072))
        {
            rsa.PersistKeyInCsp = false;
            File.WriteAllText(priv, rsa.ToXmlString(true));
            File.WriteAllText(pub, rsa.ToXmlString(false));
        }
        Console.WriteLine("Made " + priv + " (secret) and " + pub + ".");
        return 0;
    }

    static int Open(string privateXml, string armored, string outDir)
    {
        byte[] bundle = LogCrypto.Decrypt(privateXml, armored);
        Directory.CreateDirectory(outDir);
        int files = 0;
        using (var ms = new MemoryStream(bundle))
        {
            string head = ReadLine(ms);
            if (head != "BGLOGS1") throw new Exception("Not a Battery Guard logs bundle.");
            while (true)
            {
                string line = ReadLine(ms);
                if (line == null || line.Length == 0) break;
                string[] p = line.Split('\t');
                string name = Path.GetFileName(p[0]); // never a path from inside the file
                int length = int.Parse(p[1]);
                var data = new byte[length];
                if (ms.Read(data, 0, length) != length) throw new Exception("The bundle is cut short.");
                File.WriteAllBytes(Path.Combine(outDir, name), data);
                files++;
            }
        }
        Console.WriteLine("Checked and decrypted: " + files + " files in " + outDir);
        return 0;
    }

    static string ReadLine(Stream s)
    {
        var sb = new StringBuilder();
        int b;
        while ((b = s.ReadByte()) >= 0 && b != '\n') sb.Append((char)b);
        return b < 0 && sb.Length == 0 ? null : sb.ToString();
    }
}
