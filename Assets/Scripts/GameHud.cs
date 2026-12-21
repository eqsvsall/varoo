using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Frenix
{
    /// <summary>HUD sentuh: setir 360°, tuas gas, speedometer, indikator tiap mesin, dan panel pengaturan.</summary>
    public class GameHud : MonoBehaviour
    {
        class Row { public Text valueText; public Func<string> value; }

        GameBootstrap game;
        BoatController boat;
        CameraRig rig;
        UpdateChecker updater;

        Transform canvasRoot;
        SteeringWheelUI wheel;
        ThrottleLeverUI lever;
        Text speedText, toastText, loadingText, aboutVersion, updateStatus, updateButtonText;
        RectTransform enginePanel;
        readonly List<Text> engineLabels = new List<Text>();
        readonly List<RectTransform> engineBars = new List<RectTransform>();
        readonly List<Text> engineSpeeds = new List<Text>();
        GameObject settings, splash;
        readonly List<Row> rows = new List<Row>();
        float toastUntil, refreshAt;

        static readonly Color Ink = new Color(0.04f, 0.09f, 0.12f, 0.78f);
        static readonly Color Accent = new Color(0.20f, 0.78f, 0.72f, 1f);
        static readonly Color Warm = new Color(1f, 0.74f, 0.20f, 1f);
        static readonly Color Soft = new Color(1f, 1f, 1f, 0.92f);

        public void Build(GameBootstrap g, UpdateChecker up, CameraRig cameraRig)
        {
            game = g; updater = up; rig = cameraRig;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var cgo = new GameObject("HUD");
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            canvasRoot = cgo.transform;

            BuildWheel();
            BuildLever();
            BuildReadouts();
            BuildButtons();
            BuildSettings();

            BuildSplash();
        }

        // Layar pembuka: nama game + "by <developer>" di bawahnya, tampil selama dunia dimuat.
        void BuildSplash()
        {
            var bg = UIKit.MakeImage("Splash", canvasRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), new Color(0.02f, 0.06f, 0.09f, 1f));
            splash = bg.gameObject;
            UIKit.MakeImage("Accent", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(260, 6), Accent).raycastTarget = false;
            UIKit.Label("SplashTitle", bg.transform, GameConfig.GameName.ToUpper(), 120, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(1600, 160));
            UIKit.Label("SplashBy", bg.transform, "by " + GameConfig.Developer, 54, TextAnchor.MiddleCenter, Accent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(1200, 80));
            loadingText = UIKit.Label("Loading", bg.transform, "Memuat danau...", 36, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(1200, 60));
        }

        /// <summary>Teks status saat memuat; null/kosong menutup layar pembuka.</summary>
        public void SetLoading(string text)
        {
            if (splash == null) return;
            bool on = !string.IsNullOrEmpty(text);
            splash.SetActive(on);
            if (on) loadingText.text = text;
        }

        public void Bind(BoatController b)
        {
            boat = b;
            RebuildEngineRows();
        }

        public void Toast(string text)
        {
            toastText.text = text;
            toastUntil = Time.unscaledTime + 2.2f;
        }

        // ---------------------------------------------------------------- bagian HUD

        void BuildWheel()
        {
            var hit = UIKit.MakeImage("WheelHit", canvasRoot, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(330, 330), new Vector2(520, 520), new Color(0, 0, 0, 0));
            wheel = hit.gameObject.AddComponent<SteeringWheelUI>();
            var vis = UIKit.MakeImage("WheelVisual", hit.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(470, 470), Color.white, UIKit.MakeWheelSprite(384));
            vis.raycastTarget = false;
            wheel.visual = vis.rectTransform;
            var hint = UIKit.Label("WheelHint", hit.transform, "PUTAR 360°", 26, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, 8), new Vector2(400, 40));
        }

        void BuildLever()
        {
            var track = UIKit.MakeImage("Lever", canvasRoot, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-190, 360), new Vector2(140, 620), new Color(0.02f, 0.06f, 0.09f, 0.55f));
            lever = track.gameObject.AddComponent<ThrottleLeverUI>();
            UIKit.MakeImage("Rail", track.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 540), new Color(1, 1, 1, 0.25f)).raycastTarget = false;
            UIKit.MakeImage("NeutralTick", track.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 4), new Color(1, 1, 1, 0.6f)).raycastTarget = false;
            UIKit.Label("Fwd", track.transform, "MAJU", 28, TextAnchor.MiddleCenter, Accent, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(200, 36));
            UIKit.Label("Rev", track.transform, "MUNDUR", 26, TextAnchor.MiddleCenter, Warm, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(220, 36));
            var handle = UIKit.MakeImage("Handle", track.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 92), new Color(0.95f, 0.45f, 0.12f, 1f));
            handle.raycastTarget = false;
            UIKit.MakeImage("Grip", handle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 8), new Color(0, 0, 0, 0.45f)).raycastTarget = false;
            lever.handle = handle.rectTransform;
        }

        void BuildReadouts()
        {
            speedText = UIKit.Label("Speed", canvasRoot, "0", 150, TextAnchor.LowerCenter, Soft,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(500, 170));
            UIKit.Label("SpeedUnit", canvasRoot, "KM/J", 36, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.65f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(300, 40));

            UIKit.Label("Title", canvasRoot, GameConfig.GameName + "  v" + GameConfig.Version, 34, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.85f),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -28), new Vector2(700, 44));
            enginePanel = UIKit.Rect("Engines", canvasRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -90), new Vector2(720, 220));

            toastText = UIKit.Label("Toast", canvasRoot, "", 40, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(1200, 60));
        }

        void RebuildEngineRows()
        {
            foreach (Transform c in enginePanel) Destroy(c.gameObject);
            engineLabels.Clear(); engineBars.Clear(); engineSpeeds.Clear();
            for (int i = 0; i < boat.engines.Count; i++)
            {
                float y = -i * 62f;
                var lbl = UIKit.Label("L" + i, enginePanel, boat.engines[i].spec.label, 30, TextAnchor.MiddleLeft, Soft,
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(190, 48));
                UIKit.MakeImage("BarBg" + i, enginePanel, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(200, y - 24), new Vector2(300, 22), new Color(1, 1, 1, 0.20f));
                var fill = UIKit.MakeImage("Bar" + i, enginePanel, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(200, y - 24), new Vector2(10, 22), Accent);
                var spd = UIKit.Label("S" + i, enginePanel, "0", 30, TextAnchor.MiddleLeft, Soft,
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(520, y), new Vector2(200, 48));
                engineLabels.Add(lbl); engineBars.Add(fill.rectTransform); engineSpeeds.Add(spd);
            }
        }

        void BuildButtons()
        {
            Text t;
            UIKit.MakeButton("MenuBtn", canvasRoot, "MENU", 34, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(200, 84),
                Ink, Soft, () => ToggleSettings(true), out t);
            UIKit.MakeButton("CamBtn", canvasRoot, "KAMERA", 34, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -128), new Vector2(200, 84),
                Ink, Soft, () => { rig.NextMode(); Toast(CameraRig.ModeNames[rig.mode]); }, out t);
            UIKit.MakeButton("NeutralBtn", canvasRoot, "NETRAL", 30, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 60), new Vector2(180, 70),
                Ink, Soft, () => lever.Neutral(), out t);
        }

        // ---------------------------------------------------------------- pengaturan

        void AddRow(Transform parent, string label, float y, Func<string> value, UnityEngine.Events.UnityAction click)
        {
            UIKit.Label("Lbl_" + label, parent, label, 38, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.8f),
                new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, y), new Vector2(420, 60));
            Text vt;
            UIKit.MakeButton("Btn_" + label, parent, value(), 36, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-60, y), new Vector2(560, 76),
                new Color(0.12f, 0.30f, 0.34f, 1f), Color.white, click, out vt);
            rows.Add(new Row { valueText = vt, value = value });
        }

        void BuildSettings()
        {
            settings = new GameObject("Settings", typeof(RectTransform));
            var sr = (RectTransform)settings.transform;
            sr.SetParent(canvasRoot, false);
            sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            var dim = settings.AddComponent<Image>();
            dim.color = new Color(0, 0.02f, 0.04f, 0.72f);

            var panel = UIKit.MakeImage("Panel", settings.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 940), new Color(0.05f, 0.11f, 0.14f, 0.98f));
            UIKit.Label("Title", panel.transform, "Pengaturan", 54, TextAnchor.MiddleLeft, Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -40), new Vector2(700, 80));
            Text t;
            UIKit.MakeButton("Close", panel.transform, "TUTUP", 34, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -42), new Vector2(200, 76),
                new Color(0.55f, 0.18f, 0.16f, 1f), Color.white, () => ToggleSettings(false), out t);

            rows.Clear();
            float y = -170f;
            AddRow(panel.transform, "Grafis", y, () => new[] { "Rendah", "Sedang", "Tinggi" }[Prefs.Quality], () => { Prefs.Quality = (Prefs.Quality + 1) % 3; game.ApplyQuality(); Refresh(); });
            y -= 96f;
            AddRow(panel.transform, "Waktu", y, () => new[] { "Siang", "Sore", "Malam" }[Prefs.TimeOfDay], () => { Prefs.TimeOfDay = (Prefs.TimeOfDay + 1) % 3; game.ApplyTimeOfDay(); Refresh(); });
            y -= 96f;
            AddRow(panel.transform, "Gelombang", y, () => new[] { "Tenang", "Sedang", "Berombak" }[Prefs.Waves], () => { Prefs.Waves = (Prefs.Waves + 1) % 3; game.ApplyWaves(); Refresh(); });
            y -= 96f;
            AddRow(panel.transform, "Perahu", y, () => BoatSpec.ByIndex(Prefs.Boat).name, () => { Prefs.Boat = (Prefs.Boat + 1) % 2; game.SetBoat(Prefs.Boat); Refresh(); });
            y -= 96f;
            AddRow(panel.transform, "Suara", y, () => new[] { "Mati", "Sedang", "Penuh" }[Prefs.Volume], () => { Prefs.Volume = (Prefs.Volume + 1) % 3; game.ApplyVolume(); Refresh(); });

            UIKit.MakeImage("Sep", panel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -690), new Vector2(1120, 3), new Color(1, 1, 1, 0.18f));
            UIKit.Label("AboutName", panel.transform, GameConfig.GameName, 46, TextAnchor.MiddleLeft, Color.white,
                new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, -740), new Vector2(600, 60));
            aboutVersion = UIKit.Label("AboutVersion", panel.transform, "Versi " + GameConfig.Version, 34, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.75f),
                new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, -792), new Vector2(600, 50));
            UIKit.Label("AboutDev", panel.transform, "Developed by " + GameConfig.Developer, 34, TextAnchor.MiddleLeft, Accent,
                new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(60, -842), new Vector2(700, 50));

            updateStatus = UIKit.Label("UpdateStatus", panel.transform, updater.Status, 30, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.75f),
                new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-60, -752), new Vector2(560, 44));
            UIKit.MakeButton("UpdateBtn", panel.transform, "Periksa pembaruan", 34, new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-60, -826), new Vector2(560, 80),
                new Color(0.10f, 0.52f, 0.46f, 1f), Color.white, OnUpdateClicked, out updateButtonText);

            settings.SetActive(false);
        }

        void OnUpdateClicked()
        {
            if (updater.UpdateAvailable) updater.OpenDownload();
            else updater.Check();
        }

        public void ToggleSettings(bool open)
        {
            settings.SetActive(open);
            if (open)
            {
                Refresh();
                if (!updater.Checking && string.IsNullOrEmpty(updater.LatestTag)) updater.Check();
            }
            else
            {
                Prefs.Save();
            }
        }

        void Refresh()
        {
            foreach (var r in rows) r.valueText.text = r.value();
            updateStatus.text = updater.Status;
            updateButtonText.text = updater.Checking ? "Memeriksa..." : updater.UpdateAvailable ? "Perbarui ke " + updater.LatestTag : "Periksa pembaruan";
        }

        // ---------------------------------------------------------------- per frame

        void Update()
        {
            if (boat == null) return;

            float steer = wheel.Value;
            float throttle = lever.Value;
#if ENABLE_LEGACY_INPUT_MANAGER
            float h = Input.GetAxis("Horizontal"), v = Input.GetAxis("Vertical");
            if (Mathf.Abs(h) > 0.05f) steer = h;
            if (Mathf.Abs(v) > 0.05f) throttle = v;
#endif
            boat.steer = steer;
            boat.throttle = throttle;

            speedText.text = Mathf.RoundToInt(boat.SpeedKmh).ToString();
            for (int i = 0; i < boat.engines.Count && i < engineBars.Count; i++)
            {
                var e = boat.engines[i];
                engineBars[i].sizeDelta = new Vector2(Mathf.Max(8f, 300f * Mathf.Clamp01(e.rpm)), 22f);
                engineSpeeds[i].text = Mathf.RoundToInt(Mathf.Abs(e.speedMS) * 3.6f) + " km/j  (maks " + Mathf.RoundToInt(e.spec.topSpeed * 3.6f) + ")";
            }

            toastText.gameObject.SetActive(Time.unscaledTime < toastUntil);

            if (settings.activeSelf && Time.unscaledTime > refreshAt)
            {
                refreshAt = Time.unscaledTime + 0.25f;
                Refresh();
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settings.activeSelf) ToggleSettings(false); else ToggleSettings(true);
            }
#endif
        }
    }
}
