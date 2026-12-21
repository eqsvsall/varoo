using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Build otomatis Frenix Boat. Dipanggil oleh GitHub Actions (game-ci) lewat
/// -executeMethod FrenixBuild.BuildAndroid. Semua aset (URP, material, ikon, scene) dibuat
/// dari kode di sini, jadi repo cukup berisi skrip dan shader.
/// Di Unity Editor: menu Frenix > Generate Assets untuk membuat aset yang sama.
/// </summary>
public static class FrenixBuild
{
    const string Gen = "Assets/Resources/Generated";
    const string Settings = "Assets/Settings";
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string PackageId = "com.frenix.boat";

    [Serializable]
    class Signing { public string keystore; public string storePass; public string alias; public string keyPass; }

    // ------------------------------------------------------------------ entry points

    [MenuItem("Frenix/Generate Assets")]
    public static void GenerateAssets()
    {
        Directory.CreateDirectory(Gen);
        Directory.CreateDirectory(Settings);
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();

        CreateUrp();
        CreateMaterials();
        CreateIcon();
        CreateScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Frenix] Aset dibuat.");
    }

    public static void BuildAndroid()
    {
        int code = 0;
        try
        {
            string version = Arg("frenixVersion") ?? "1.0.0";
            int vcode = int.TryParse(Arg("frenixCode"), out var c) ? c : 1;
            string outArg = Arg("customBuildPath") ?? "Builds/Android/FrenixBoat.apk";
            // game-ci memberi path FILE (.../Android.apk); kalau folder, taruh FrenixBoat.apk di dalamnya.
            string apk = outArg.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)
                ? outArg : Path.Combine(outArg, "FrenixBoat.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(apk));

            GenerateAssets();
            ConfigurePlayer(version, vcode);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError("[Frenix] Build gagal: " + report.summary.result + " errors=" + report.summary.totalErrors);
                code = 1;
            }
            else
            {
                Debug.Log("[Frenix] Build OK: " + apk + " (" + report.summary.totalSize + " bytes) v" + version + " code " + vcode);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            code = 1;
        }
        EditorApplication.Exit(code);
    }

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == "-" + name) return a[i + 1];
        return null;
    }

    // ------------------------------------------------------------------ player settings

    static void ConfigurePlayer(string version, int versionCode)
    {
        PlayerSettings.companyName = "Frenix";
        PlayerSettings.productName = Frenix.GameConfig.GameName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = versionCode;

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.Android.forceInternetPermission = true;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });

        // Splash bawaan Unity ("Made with Unity") tetap tampil: wajib di lisensi Personal.
        // Layar "FRENIX BOAT / by eqsvsall" menyusul di dalam game (GameHud.BuildSplash).
        try
        {
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = true;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.02f, 0.06f, 0.09f);
        }
        catch (Exception e) { Debug.LogWarning("[Frenix] Splash: " + e.Message); }

        // Kunci tanda tangan yang SAMA di setiap build = update menimpa APK lama tanpa uninstall.
        string cfg = Path.Combine(Directory.GetCurrentDirectory(), "signing", "signing.json");
        if (File.Exists(cfg))
        {
            var s = JsonUtility.FromJson<Signing>(File.ReadAllText(cfg));
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = s.keystore;
            PlayerSettings.Android.keystorePass = s.storePass;
            PlayerSettings.Android.keyaliasName = s.alias;
            PlayerSettings.Android.keyaliasPass = s.keyPass;
            Debug.Log("[Frenix] Memakai keystore rilis.");
        }
        else
        {
            if (Arg("frenixRequireSigning") != null)
                throw new Exception("signing/signing.json tidak ada. Update tanpa uninstall butuh keystore tetap (lihat docs/SETUP.md).");
            Debug.LogWarning("[Frenix] Tanpa keystore: APK memakai kunci debug dan TIDAK bisa menimpa build lain yang kuncinya berbeda.");
        }
    }

    // ------------------------------------------------------------------ URP

    static void SetProp(SerializedObject so, string name, Action<SerializedProperty> set)
    {
        var p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("[Frenix] properti URP tidak ada: " + name); return; }
        set(p);
    }

    static void CreateUrp()
    {
        string rdPath = Settings + "/FrenixRenderer.asset";
        string urpPath = Settings + "/FrenixURP.asset";
        AssetDatabase.DeleteAsset(rdPath);
        AssetDatabase.DeleteAsset(urpPath);

        var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rd, rdPath);
        try
        {
            var mi = typeof(UniversalRendererData).GetMethod("ReloadAllNullProperties",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi != null) mi.Invoke(rd, null);
        }
        catch (Exception e) { Debug.LogWarning("[Frenix] ReloadAllNullProperties: " + e.Message); }
        if (rd.postProcessData == null)
        {
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        }
        EditorUtility.SetDirty(rd);

        var urp = UniversalRenderPipelineAsset.Create(rd);
        AssetDatabase.CreateAsset(urp, urpPath);

        var so = new SerializedObject(urp);
        SetProp(so, "m_SupportsHDR", p => p.boolValue = true);
        SetProp(so, "m_MSAA", p => p.intValue = 4);
        SetProp(so, "m_RenderScale", p => p.floatValue = 1f);
        SetProp(so, "m_RequireDepthTexture", p => p.boolValue = true);
        SetProp(so, "m_RequireOpaqueTexture", p => p.boolValue = true);
        SetProp(so, "m_ShadowDistance", p => p.floatValue = 150f);
        SetProp(so, "m_ShadowCascadeCount", p => p.intValue = 3);
        SetProp(so, "m_MainLightShadowmapResolution", p => p.intValue = 2048);
        SetProp(so, "m_SoftShadowsSupported", p => p.boolValue = true);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);
        AssetDatabase.SaveAssets();

        GraphicsSettings.defaultRenderPipeline = urp;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = urp;
        }
        QualitySettings.SetQualityLevel(current, false);
    }

    // ------------------------------------------------------------------ materials

    static Shader Need(string name)
    {
        var s = Shader.Find(name);
        if (s == null) throw new Exception("Shader tidak ditemukan: " + name);
        return s;
    }

    static Material NewMat(string name, Shader sh)
    {
        string path = Gen + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        var m = new Material(sh);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void Lit(Material m, Color c, float smooth, float metal, bool doubleSided)
    {
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (doubleSided) m.SetFloat("_Cull", 0f);
    }

    static void CreateMaterials()
    {
        var lit = Need("Universal Render Pipeline/Lit");

        var m = NewMat("HullWhite", lit); Lit(m, new Color(0.93f, 0.95f, 0.97f), 0.88f, 0.0f, true); EditorUtility.SetDirty(m);
        m = NewMat("HullBlue", lit); Lit(m, new Color(0.04f, 0.13f, 0.30f), 0.82f, 0.0f, true); EditorUtility.SetDirty(m);
        m = NewMat("Deck", lit); Lit(m, new Color(0.07f, 0.075f, 0.085f), 0.35f, 0.0f, true); EditorUtility.SetDirty(m);
        m = NewMat("Metal", lit); Lit(m, new Color(0.60f, 0.62f, 0.66f), 0.65f, 0.9f, true); EditorUtility.SetDirty(m);

        m = NewMat("Glass", lit);
        Lit(m, new Color(0.45f, 0.66f, 0.76f, 0.28f), 0.97f, 0.0f, true);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(m);

        m = NewMat("Terrain", Need("Frenix/VertexLit")); EditorUtility.SetDirty(m);
        m = NewMat("Water", Need("Frenix/Water")); EditorUtility.SetDirty(m);
        m = NewMat("Particle", Need("Frenix/Particle")); EditorUtility.SetDirty(m);
        m = NewMat("Sky", Need("Skybox/Procedural"));
        m.SetFloat("_SunSize", 0.04f);
        m.SetFloat("_AtmosphereThickness", 1f);
        m.SetFloat("_Exposure", 1.25f);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ icon

    static bool InPoly(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }

    static void CreateIcon()
    {
        try
        {
            const int n = 512;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var hull = new[] { new Vector2(0.14f, 0.50f), new Vector2(0.82f, 0.50f), new Vector2(0.92f, 0.56f), new Vector2(0.74f, 0.36f), new Vector2(0.20f, 0.36f) };
            var stripe = new[] { new Vector2(0.17f, 0.46f), new Vector2(0.85f, 0.46f), new Vector2(0.87f, 0.48f), new Vector2(0.16f, 0.48f) };
            var glass = new[] { new Vector2(0.46f, 0.50f), new Vector2(0.62f, 0.50f), new Vector2(0.56f, 0.64f), new Vector2(0.44f, 0.64f) };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                Color c = Color.Lerp(new Color(0.02f, 0.07f, 0.12f), new Color(0.05f, 0.30f, 0.36f), v);
                float wave = 0.5f + 0.5f * Mathf.Sin(u * 28f + v * 6f);
                if (v < 0.34f) c = Color.Lerp(c, new Color(0.10f, 0.48f, 0.52f), 0.18f * wave * (0.34f - v) * 4f);
                float wake = Mathf.Exp(-Mathf.Pow((v - 0.34f) * 9f, 2f)) * Mathf.Clamp01((0.20f - u) * 6f + 0.6f) * (u < 0.22f ? 1f : 0f);
                c = Color.Lerp(c, Color.white, wake * 0.55f);
                var p = new Vector2(u, v);
                if (InPoly(hull, p)) c = new Color(0.95f, 0.97f, 0.98f);
                if (InPoly(stripe, p)) c = new Color(0.10f, 0.72f, 0.66f);
                if (InPoly(glass, p)) c = new Color(0.45f, 0.70f, 0.82f);
                px[y * n + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            string path = "Assets/Settings/FrenixIcon.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Frenix] Ikon dilewati: " + e.Message);
        }
    }

    // ------------------------------------------------------------------ scene

    static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Bootstrap");
        go.AddComponent<Frenix.GameBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
