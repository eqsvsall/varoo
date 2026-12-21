using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Frenix
{
    /// <summary>
    /// Cek rilis terbaru di GitHub Releases. Kalau ada versi lebih baru, tombol di pengaturan
    /// membuka unduhan APK. APK baru ditandatangani kunci yang sama dan versionCode lebih
    /// besar, jadi Android memasangnya sebagai pembaruan tanpa perlu menghapus yang lama.
    /// </summary>
    public class UpdateChecker : MonoBehaviour
    {
        [Serializable] class Asset { public string name; public string browser_download_url; }
        [Serializable] class Release { public string tag_name; public string html_url; public Asset[] assets; }

        public string Status = "Ketuk untuk memeriksa pembaruan";
        public string LatestTag = "";
        public string ApkUrl = "";
        public string PageUrl = "";
        public bool Checking;
        public bool UpdateAvailable;

        public void Check()
        {
            if (!Checking) StartCoroutine(Run());
        }

        public void OpenDownload()
        {
            string url = !string.IsNullOrEmpty(ApkUrl) ? ApkUrl : PageUrl;
            if (!string.IsNullOrEmpty(url)) Application.OpenURL(url);
        }

        IEnumerator Run()
        {
            Checking = true;
            UpdateAvailable = false;
            Status = "Memeriksa pembaruan...";
            string url = "https://api.github.com/repos/" + GameConfig.Repo + "/releases/latest";
            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                req.timeout = 12;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Status = req.responseCode == 404 ? "Belum ada rilis di GitHub" : "Gagal memeriksa. Cek koneksi internet.";
                }
                else
                {
                    Release rel = null;
                    try { rel = JsonUtility.FromJson<Release>(req.downloadHandler.text); } catch (Exception) { }
                    if (rel == null || string.IsNullOrEmpty(rel.tag_name))
                    {
                        Status = "Data rilis tidak terbaca";
                    }
                    else
                    {
                        LatestTag = rel.tag_name;
                        PageUrl = rel.html_url;
                        ApkUrl = "";
                        if (rel.assets != null)
                            foreach (var a in rel.assets)
                                if (a.name != null && a.name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) { ApkUrl = a.browser_download_url; break; }

                        Version remote, local;
                        bool okR = Version.TryParse(rel.tag_name.TrimStart('v', 'V'), out remote);
                        bool okL = Version.TryParse(Application.version, out local);
                        if (okR && okL && remote > local)
                        {
                            UpdateAvailable = true;
                            Status = "Versi baru tersedia: " + rel.tag_name;
                        }
                        else
                        {
                            Status = "Kamu sudah memakai versi terbaru";
                        }
                    }
                }
            }
            Checking = false;
        }
    }
}
