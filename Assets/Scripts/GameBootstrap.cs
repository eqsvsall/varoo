using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frenix
{
    /// <summary>
    /// Satu-satunya komponen di scene. Merakit seluruh game lewat kode: lingkungan, dunia, air,
    /// perahu, kamera, HUD. Material diambil dari Resources/Generated (dibuat FrenixBuild).
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        struct Tod
        {
            public float elev, azim, intensity, exposure, sunSize, atmosphere, light;
            public Color sun, horizon, zenith, fog, ambSky, ambEq, ambGround;
        }

        static readonly Tod[] Presets =
        {
            // Siang
            new Tod { elev = 52, azim = 140, intensity = 1.55f, exposure = 1.25f, sunSize = 0.04f, atmosphere = 1.0f, light = 1f,
                sun = new Color(1f, 0.95f, 0.86f), horizon = new Color(0.50f, 0.64f, 0.76f), zenith = new Color(0.10f, 0.26f, 0.55f),
                fog = new Color(0.60f, 0.71f, 0.80f),
                ambSky = new Color(0.42f, 0.58f, 0.80f), ambEq = new Color(0.45f, 0.50f, 0.52f), ambGround = new Color(0.20f, 0.19f, 0.16f) },
            // Sore
            new Tod { elev = 9, azim = 140, intensity = 1.35f, exposure = 1.1f, sunSize = 0.06f, atmosphere = 1.6f, light = 0.6f,
                sun = new Color(1f, 0.58f, 0.30f), horizon = new Color(0.90f, 0.50f, 0.30f), zenith = new Color(0.14f, 0.22f, 0.42f),
                fog = new Color(0.78f, 0.52f, 0.38f),
                ambSky = new Color(0.30f, 0.35f, 0.55f), ambEq = new Color(0.55f, 0.35f, 0.28f), ambGround = new Color(0.15f, 0.10f, 0.08f) },
            // Malam
            new Tod { elev = 32, azim = 140, intensity = 0.28f, exposure = 0.25f, sunSize = 0.0f, atmosphere = 0.4f, light = 0.12f,
                sun = new Color(0.40f, 0.50f, 0.78f), horizon = new Color(0.04f, 0.06f, 0.12f), zenith = new Color(0.005f, 0.012f, 0.04f),
                fog = new Color(0.03f, 0.05f, 0.09f),
                ambSky = new Color(0.05f, 0.07f, 0.14f), ambEq = new Color(0.04f, 0.05f, 0.09f), ambGround = new Color(0.02f, 0.02f, 0.03f) },
        };

        Light sun;
        Material skyMat;
        Camera cam;
        CameraRig rig;
        BoatController boat;
        GameHud hud;
        UpdateChecker updater;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
        }

        IEnumerator Start()
        {
            WaterWaves.Scale = new[] { 0.45f, 1f, 1.7f }[Prefs.Waves];
            Physics.gravity = new Vector3(0, -9.81f, 0);

            CreateCamera();
            CreateEnvironment();
            ApplyTimeOfDay();
            ApplyQuality();
            ApplyVolume();

            updater = gameObject.AddComponent<UpdateChecker>();
            hud = gameObject.AddComponent<GameHud>();
            hud.Build(this, updater, rig);
            hud.SetLoading("Memuat danau...");
            yield return null;

            WaterSurface.Create(Res("Water"), cam.transform);

            yield return StartCoroutine(WorldGen.BuildAsync(Res("Terrain"), transform, p => hud.SetLoading("Memuat danau...  " + Mathf.RoundToInt(p * 100f) + "%")));

            SpawnBoat(Prefs.Boat, new Vector3(0f, 0.6f, 0f), 0f);
            rig.Snap();
            // layar pembuka minimal tampil 2.5 detik supaya nama developer sempat terbaca
            while (Time.realtimeSinceStartup < 2.5f) yield return null;
            hud.SetLoading(null);
            hud.Toast("Selamat datang di " + GameConfig.GameName);
        }

        static Material Res(string n)
        {
            var m = Resources.Load<Material>("Generated/" + n);
            if (m == null) Debug.LogError("Material tidak ditemukan: Generated/" + n + " (jalankan menu Frenix > Generate Assets)");
            return m;
        }

        // ---------------------------------------------------------------- setup

        void CreateCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 9000f;
            cam.fieldOfView = 58f;
            cam.allowHDR = true;
            go.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = true;
            rig = go.AddComponent<CameraRig>();
            go.transform.position = new Vector3(0, 4, -12);
        }

        void CreateEnvironment()
        {
            var lg = new GameObject("Sun");
            sun = lg.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.95f;
            RenderSettings.sun = sun;

            skyMat = new Material(Res("Sky"));
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00032f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            var vgo = new GameObject("PostFX");
            var vol = vgo.AddComponent<Volume>();
            vol.isGlobal = true;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.65f);
            var tone = prof.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var adj = prof.Add<ColorAdjustments>(true);
            adj.contrast.Override(8f);
            adj.saturation.Override(6f);
            var vig = prof.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.55f);
            vol.sharedProfile = prof;
        }

        // ---------------------------------------------------------------- pengaturan

        public void ApplyTimeOfDay()
        {
            var p = Presets[Mathf.Clamp(Prefs.TimeOfDay, 0, Presets.Length - 1)];
            sun.transform.rotation = Quaternion.Euler(p.elev, p.azim, 0f);
            sun.color = p.sun;
            sun.intensity = p.intensity;

            RenderSettings.ambientSkyColor = p.ambSky;
            RenderSettings.ambientEquatorColor = p.ambEq;
            RenderSettings.ambientGroundColor = p.ambGround;
            RenderSettings.fogColor = p.fog;

            skyMat.SetFloat("_Exposure", p.exposure);
            skyMat.SetFloat("_SunSize", p.sunSize);
            skyMat.SetFloat("_AtmosphereThickness", p.atmosphere);

            Vector3 toSun = -sun.transform.forward;
            Shader.SetGlobalVector("_FrenixSunDir", new Vector4(toSun.x, toSun.y, toSun.z, 0));
            Shader.SetGlobalVector("_FrenixSunColor", new Vector4(p.sun.linear.r * p.intensity * 0.7f, p.sun.linear.g * p.intensity * 0.7f, p.sun.linear.b * p.intensity * 0.7f, 1));
            Shader.SetGlobalVector("_FrenixSkyHorizon", p.horizon);
            Shader.SetGlobalVector("_FrenixSkyZenith", p.zenith);
            Shader.SetGlobalFloat("_FrenixLight", p.light);
            DynamicGI.UpdateEnvironment();
        }

        public void ApplyQuality()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            int q = Mathf.Clamp(Prefs.Quality, 0, 2);
            urp.renderScale = new[] { 0.70f, 0.85f, 1.0f }[q];
            urp.msaaSampleCount = new[] { 1, 2, 4 }[q];
            urp.shadowDistance = new[] { 60f, 110f, 170f }[q];
        }

        public void ApplyWaves() { WaterWaves.Scale = new[] { 0.45f, 1f, 1.7f }[Prefs.Waves]; }

        public void ApplyVolume() { AudioListener.volume = new[] { 0f, 0.5f, 1f }[Prefs.Volume]; }

        public void SetBoat(int index)
        {
            Vector3 pos = new Vector3(0f, 0.6f, 0f);
            float yaw = 0f;
            if (boat != null)
            {
                pos = boat.transform.position + Vector3.up * 0.3f;
                yaw = boat.transform.eulerAngles.y;
                boat.gameObject.SetActive(false);
                Destroy(boat.gameObject);
                boat = null;
            }
            SpawnBoat(index, pos, yaw);
            hud.Toast(BoatSpec.ByIndex(index).name);
        }

        void SpawnBoat(int index, Vector3 pos, float yaw)
        {
            boat = BoatBuilder.Build(BoatSpec.ByIndex(index), pos, yaw);
            EngineAudio.Attach(boat);
            rig.target = boat.transform;
            hud.Bind(boat);
        }
    }
}
