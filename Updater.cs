// WinCleaner - Updater.cs: checks GitHub releases and replaces the .exe with the chosen version.
//
// Copyright (c) 2026 Nickollasgarroio - https://github.com/Nickollasgarroio
// Support the project: https://buymeacoffee.com/nickollasgarroio
//
// License: WinCleaner Non-Commercial License (see the LICENSE file).
// - Free to use, modify, fork and share, for non-commercial purposes only.
// - Selling it, or using it in a paid product or service, requires written permission.
// - Keep this notice and the LICENSE file in every copy and fork.
// - Keep, visible in the app, the GitHub link above and the Buy Me a Coffee icon with its link.
// - Modified versions must say they were changed.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace WinCleaner
{
    class Release
    {
        public Version Version;
        public string Url, Sha256;
        public string Name { get { return "v" + Version; } }
    }

    static class Updater
    {
        const string Repo = "Nickollasgarroio/WinCleaner", AssetName = "WinCleaner.exe";
        // Last version without the updater. It and older ones are not offered: there would be no way back from inside the app.
        static readonly Version LastWithoutUpdater = new Version(1, 1, 0);

        public static readonly Version Current = Short(Assembly.GetExecutingAssembly().GetName().Version);
        static string Exe { get { return Application.ExecutablePath; } }

        static Version Short(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }

        // WebClient has no timeout setting of its own.
        class Client : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var r = base.GetWebRequest(address);
                r.Timeout = 30000;
                var http = r as HttpWebRequest;
                if (http != null) { http.UserAgent = "WinCleaner"; http.ReadWriteTimeout = 30000; } // GitHub requires a user agent
                return r;
            }
        }

        static byte[] Get(string url)
        {
            // Built without a target framework attribute, .NET would default to TLS 1.0, which GitHub refuses.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var c = new Client()) return c.DownloadData(url);
        }

        // Stable releases that can be installed from the app, newest first.
        public static List<Release> Fetch()
        {
            string json = Encoding.UTF8.GetString(Get("https://api.github.com/repos/" + Repo + "/releases?per_page=100"));
            var list = new List<Release>();
            var parser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            foreach (Dictionary<string, object> r in (IEnumerable)parser.DeserializeObject(json))
            {
                if (true.Equals(r["draft"]) || true.Equals(r["prerelease"])) continue;
                var m = Regex.Match((string)r["tag_name"], @"^v?(\d{1,5}\.\d{1,5}\.\d{1,5})$");
                if (!m.Success) continue;
                var version = new Version(m.Groups[1].Value);
                if (version <= LastWithoutUpdater) continue;
                foreach (Dictionary<string, object> a in (IEnumerable)r["assets"])
                {
                    object digest;
                    a.TryGetValue("digest", out digest);
                    string url = (string)a["browser_download_url"], hash = digest as string ?? "";
                    if ((string)a["name"] != AssetName || !hash.StartsWith("sha256:") ||
                        !url.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.OrdinalIgnoreCase)) continue;
                    list.Add(new Release { Version = version, Url = url, Sha256 = hash.Substring(7) });
                }
            }
            return list.OrderByDescending(x => x.Version).ToList();
        }

        // Downloads and checks the release, swaps the .exe and starts it. On failure the current .exe is put back.
        public static void Install(Release r, string args)
        {
            string fresh = Exe + ".new", old = Exe + ".old";
            byte[] data = Get(r.Url);
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
            if (!hash.Equals(r.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(L.T("The downloaded file failed the integrity check."));
            try
            {
                File.WriteAllBytes(fresh, data);
                // A release built without raising its version number would be offered again forever.
                if (Short(AssemblyName.GetAssemblyName(fresh).Version) != r.Version)
                    throw new InvalidDataException(L.T("The downloaded file does not match the release version."));
                File.Delete(old);
                File.Move(Exe, old); // Windows allows renaming a running .exe, but not overwriting it
                try
                {
                    File.Move(fresh, Exe);
                    Process.Start(new ProcessStartInfo(Exe, args) { UseShellExecute = true });
                }
                catch
                {
                    File.Delete(Exe);
                    File.Move(old, Exe);
                    throw;
                }
            }
            finally { try { File.Delete(fresh); } catch { } }
        }

        // Deletes the previous .exe after an update; it stays locked until the old process exits.
        public static void CleanUp()
        {
            for (int i = 0; i < 20 && File.Exists(Exe + ".old"); i++)
            {
                try { File.Delete(Exe + ".old"); } catch { }
                Thread.Sleep(500);
            }
        }
    }
}
