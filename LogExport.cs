// Battery Guard - Copyright (C) 2026 Dion Fabian. Free software under the GNU General Public License v3.0; see LICENSE.
// "Send logs to the developer": entirely voluntary. Nothing is ever sent by Battery Guard itself;
// the user makes one file, can see what goes in it, and attaches it to a GitHub issue.
//
// The file is encrypted so that only the developer can read it, even on a public issue:
//   - a fresh random AES-256 key and HMAC-SHA256 key for each file, wrapped with the developer's
//     RSA-3072 public key (OAEP); the private key never leaves the developer's PC;
//   - the logs (gzip) are encrypted with AES-256-CBC, then authenticated (encrypt-then-MAC).
// Windows user names in the logs are replaced with "user 1", "user 2"...
//
//   -----BEGIN BATTERY GUARD LOGS-----
//   base64 of: "BGL1" · 2-byte length + RSA-wrapped keys · 16-byte IV · ciphertext · 32-byte HMAC
//   -----END BATTERY GUARD LOGS-----
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace BatteryGuard
{
    static class LogCrypto
    {
        // The developer's public key: it can lock a logs file, never open one.
        public const string PublicKeyXml = "<RSAKeyValue><Modulus>v8PYf0xQuyJYyIvwO9VhLbnRA4I6KYRnsECZqKkZADN18xW0xIIyK/aJWURGr/a30oSSsHsmgaFkGdbkOC2FLUA6jOkmu1z3Tbs9jfBW8mfoD9yeIGk3Ve0MB5z+b0LGeLzHd9VFkpW07WIzbrUQVYJsFiYc5NLKKXsTL/1hRjVvMJLi8Jx1bjvooxwBxwJywaRBndkEmRou+awCfxpaf+4Zsln/Der10euvWoXl2bHjNEp4BhfiY+XUMw7l8VRPgz2xo79upk8w9/mQSDh1MwkKQokJdBJwTXb0VDKOk9HgFpQeDdamK8OKrGV+2opnZwZH7QVSxxP2PRp97sbbKDkc/Ez27nyVts3+2eLWjQ3MYJp1aUzGO9dgi6Pua/mG/LwFQuwlEDK91J7stOD/jE9U0HA3Uu32paMFgrus3rlvwBwo0BLkgsY4p8y6kXS4rJq+VLl05vDvZHEL4UDpa6mrR1V2A3pVZlkaecHl0iQzKChOImWvRUaY2/eZTrNR</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

        const string Begin = "-----BEGIN BATTERY GUARD LOGS-----", End = "-----END BATTERY GUARD LOGS-----";

        public static string Encrypt(byte[] plain, string publicXml)
        {
            byte[] keys = new byte[64], iv = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(keys);
                rng.GetBytes(iv);
            }
            byte[] aesKey = Slice(keys, 0, 32), macKey = Slice(keys, 32, 32), wrapped, cipher;
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(publicXml);
                wrapped = rsa.Encrypt(keys, true); // OAEP
            }
            using (var aes = new AesCryptoServiceProvider { Key = aesKey, IV = iv, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
            using (ICryptoTransform enc = aes.CreateEncryptor())
                cipher = enc.TransformFinalBlock(plain, 0, plain.Length);
            byte[] mac;
            using (var h = new HMACSHA256(macKey)) mac = h.ComputeHash(Concat(iv, cipher));
            Array.Clear(keys, 0, keys.Length);
            Array.Clear(aesKey, 0, aesKey.Length);
            Array.Clear(macKey, 0, macKey.Length);
            var all = Concat(Encoding.ASCII.GetBytes("BGL1"), new[] { (byte)(wrapped.Length >> 8), (byte)wrapped.Length }, wrapped, iv, cipher, mac);
            var sb = new StringBuilder(Begin + "\r\n");
            string b64 = Convert.ToBase64String(all);
            for (int i = 0; i < b64.Length; i += 76) sb.Append(b64, i, Math.Min(76, b64.Length - i)).Append("\r\n");
            return sb.Append(End).Append("\r\n").ToString();
        }

        // For the developer's tool: checks the HMAC first, then decrypts.
        public static byte[] Decrypt(string privateXml, string armored)
        {
            int a = armored.IndexOf(Begin, StringComparison.Ordinal), b = armored.IndexOf(End, StringComparison.Ordinal);
            if (a < 0 || b < a) throw new Exception("No Battery Guard logs in this file.");
            byte[] all = Convert.FromBase64String(Regex.Replace(armored.Substring(a + Begin.Length, b - a - Begin.Length), @"\s", ""));
            if (all.Length < 4 + 2 + 16 + 32 || Encoding.ASCII.GetString(all, 0, 4) != "BGL1") throw new Exception("Unknown logs format.");
            int wl = all[4] << 8 | all[5];
            byte[] wrapped = Slice(all, 6, wl), iv = Slice(all, 6 + wl, 16);
            int cl = all.Length - 6 - wl - 16 - 32;
            byte[] cipher = Slice(all, 6 + wl + 16, cl), mac = Slice(all, all.Length - 32, 32), keys;
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(privateXml);
                keys = rsa.Decrypt(wrapped, true);
            }
            byte[] expected;
            using (var h = new HMACSHA256(Slice(keys, 32, 32))) expected = h.ComputeHash(Concat(iv, cipher));
            int diff = 0;
            for (int i = 0; i < 32; i++) diff |= expected[i] ^ mac[i];
            if (diff != 0) throw new Exception("This file has been changed or damaged: it doesn't pass the check.");
            byte[] gz;
            using (var aes = new AesCryptoServiceProvider { Key = Slice(keys, 0, 32), IV = iv, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
            using (ICryptoTransform dec = aes.CreateDecryptor())
                gz = dec.TransformFinalBlock(cipher, 0, cipher.Length);
            using (var input = new GZipStream(new MemoryStream(gz), CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                input.CopyTo(output);
                return output.ToArray();
            }
        }

        static byte[] Slice(byte[] b, int at, int n)
        {
            var r = new byte[n];
            Array.Copy(b, at, r, 0, n);
            return r;
        }

        static byte[] Concat(params byte[][] parts)
        {
            int n = 0;
            foreach (byte[] p in parts) n += p.Length;
            var r = new byte[n];
            int at = 0;
            foreach (byte[] p in parts) { Array.Copy(p, 0, r, at, p.Length); at += p.Length; }
            return r;
        }
    }

    // What goes in a logs file, with user names replaced.
    static class LogBundle
    {
        public class Item { public string Name; public byte[] Data; }

        public static List<Item> Collect(bool fullHistory)
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var items = new List<Item>();
            foreach (string file in new[] { "log.txt", "setup.log", "settings.ini", "state.ini", "status.ini", "gauge.ini", "battery-log.csv" })
            {
                string path = Path.Combine(Paths.Data, file);
                if (!File.Exists(path)) continue;
                string text;
                try
                {
                    using (var r = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                        text = r.ReadToEnd();
                }
                catch { continue; }
                if (file == "battery-log.csv" && !fullHistory) text = LastLines(text, 9000); // about the last day or two
                items.Add(new Item { Name = file, Data = Encoding.UTF8.GetBytes(Scrub(text, names)) });
            }
            items.Add(new Item { Name = "system.txt", Data = Encoding.UTF8.GetBytes(Scrub(SystemInfo(), names)) });
            return items;
        }

        public static byte[] Pack(List<Item> items)
        {
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionMode.Compress, true))
                {
                    byte[] head = Encoding.ASCII.GetBytes("BGLOGS1\n");
                    gz.Write(head, 0, head.Length);
                    foreach (Item i in items)
                    {
                        byte[] h = Encoding.UTF8.GetBytes(i.Name + "\t" + i.Data.Length + "\n");
                        gz.Write(h, 0, h.Length);
                        gz.Write(i.Data, 0, i.Data.Length);
                    }
                    gz.WriteByte((byte)'\n');
                }
                return ms.ToArray();
            }
        }

        // "Popup shown to Dion" -> "Popup shown to user 1"; a profile path keeps no name either.
        static string Scrub(string text, Dictionary<string, string> names)
        {
            MatchEvaluator who = delegate(Match m)
            {
                string name = m.Groups[2].Value, alias;
                if (!names.TryGetValue(name, out alias)) names[name] = alias = "user " + (names.Count + 1);
                return m.Groups[1].Value + alias;
            };
            text = Regex.Replace(text, @"((?:shown to|changed by|saved by|error \()\s?)([^\s.:,()]+)", who);
            text = Regex.Replace(text, @"([A-Za-z]:\\[Uu]sers\\)([^\\\s""]+)", who); // [Uu]: no build-path text in the program
            // Every account on this PC (whatever wording a log line uses), and this user's name.
            foreach (string name in AccountNames())
            {
                if (name.Length < 2) continue;
                string n = name;
                text = Regex.Replace(text, @"(?<![\w])" + Regex.Escape(n) + @"(?![\w])", delegate(Match m)
                {
                    string alias;
                    if (!names.TryGetValue(n, out alias)) names[n] = alias = "user " + (names.Count + 1);
                    return alias;
                }, RegexOptions.IgnoreCase);
            }
            string pc = Environment.MachineName;
            if (pc.Length > 1) text = Regex.Replace(text, @"\b" + Regex.Escape(pc) + @"\b", "this-pc", RegexOptions.IgnoreCase);
            return text;
        }

        static List<string> AccountNames()
        {
            var list = new List<string> { Environment.UserName };
            try
            {
                string users = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                foreach (string d in Directory.GetDirectories(users))
                {
                    string n = Path.GetFileName(d);
                    if (n != "Public" && n != "Default" && n != "Default User" && n != "All Users" && !list.Contains(n)) list.Add(n);
                }
            }
            catch { }
            return list;
        }

        static string LastLines(string text, int lines)
        {
            int at = text.Length;
            for (int i = 0; i < lines && at > 0; i++) at = text.LastIndexOf('\n', at - 1);
            int header = text.IndexOf('\n');
            return at <= header ? text : text.Substring(0, header + 1) + text.Substring(at + 1);
        }

        static string SystemInfo()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Battery Guard " + Product.Version);
            sb.AppendLine("Windows " + Environment.OSVersion.VersionString + (Environment.Is64BitOperatingSystem ? ", 64-bit" : ", 32-bit"));
            sb.AppendLine(".NET " + Environment.Version);
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
                    if (k != null)
                        sb.AppendLine("Laptop: " + k.GetValue("SystemManufacturer") + " " + k.GetValue("SystemProductName") + ", BIOS " + k.GetValue("BIOSVersion"));
            }
            catch { }
            sb.AppendLine("Made " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC");
            return sb.ToString();
        }
    }

    // The window: what's in it, make the file, then where to send it.
    class LogExportForm : Form
    {
        readonly ToggleSwitch full;
        readonly FlatButton make, cancel, showFile, github;
        readonly Label list, fullLabel;
        string saved;

        public LogExportForm()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Send logs to the developer";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.Pt(9.5f, false);
            Icon = Theme.AppIcon;
            ClientSize = new Size(480, 420);

            Controls.Add(new Label { Text = "Send logs to the developer", Font = Theme.Pt(14, true), Location = new Point(22, 18), AutoSize = true });
            Controls.Add(new Label
            {
                Text = "This makes one file with Battery Guard's logs, encrypted so that only the developer can read it. " +
                       "Nothing is sent by itself: you attach the file to an issue on GitHub. Windows user names and the PC's name are replaced.",
                ForeColor = Theme.Sub, Location = new Point(24, 54), Size = new Size(432, 54),
            });
            list = new Label { ForeColor = Theme.Text, Location = new Point(24, 116), Size = new Size(432, 182), Font = Theme.Pt(9, false) };
            Controls.Add(list);
            full = new ToggleSwitch { Location = new Point(24, 306), Checked = true };
            Controls.Add(full);
            fullLabel = new Label { Text = "Include the whole battery history (bigger, most useful)", Location = new Point(76, 309), AutoSize = true };
            Controls.Add(fullLabel);
            full.CheckedChanged += delegate { Describe(); };

            make = new FlatButton("Make the file", true) { Location = new Point(316, 362), Size = new Size(140, 38) };
            make.Click += delegate { Make(); };
            cancel = new FlatButton("Cancel", false) { Location = new Point(200, 362), Size = new Size(104, 38) };
            cancel.Click += delegate { Close(); };
            showFile = new FlatButton("Show the file", false) { Location = new Point(24, 362), Size = new Size(130, 38), Visible = false };
            showFile.Click += delegate { try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + saved + "\""); } catch { } };
            github = new FlatButton("Open GitHub", true) { Location = new Point(316, 362), Size = new Size(140, 38), Visible = false };
            github.Click += delegate
            {
                try { System.Diagnostics.Process.Start("https://github.com/pacificdion/battery-guard/issues/new?template=send-logs.yml"); } catch { }
            };
            Controls.AddRange(new Control[] { make, cancel, showFile, github });
            ResumeLayout(false);
            Describe();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.DarkTitleBar(this);
        }

        void Describe()
        {
            var sb = new StringBuilder("What goes in it:\n");
            foreach (LogBundle.Item i in LogBundle.Collect(full.Checked))
                sb.AppendFormat("  •  {0}  ({1:0.#} KB)\n", i.Name, i.Data.Length / 1024.0);
            sb.Append("Your battery readings, Battery Guard's own events and settings, and the laptop model. No files of yours, no passwords, nothing from other programs.");
            list.Text = sb.ToString();
        }

        void Make()
        {
            try
            {
                byte[] packed = LogBundle.Pack(LogBundle.Collect(full.Checked));
                string text = LogCrypto.Encrypt(packed, LogCrypto.PublicKeyXml);
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                saved = Path.Combine(desktop, "BatteryGuard-logs-" + DateTime.Now.ToString("yyyy-MM-dd-HHmm") + ".txt");
                File.WriteAllText(saved, text, Encoding.ASCII);
                list.Text = "Saved to your Desktop:\n" + Path.GetFileName(saved) + " (" + (text.Length / 1024) + " KB, encrypted)\n\n" +
                    "Next: click Open GitHub, describe what happened, and drag this file into the box. " +
                    "Only the developer can open it. You'll need a GitHub account (free).";
                make.Visible = full.Visible = fullLabel.Visible = false;
                showFile.Visible = github.Visible = true;
                cancel.Text = "Close";
            }
            catch (Exception ex) { MessageBox.Show(this, "Couldn't make the logs file: " + ex.Message, "Battery Guard"); }
        }
    }
}
