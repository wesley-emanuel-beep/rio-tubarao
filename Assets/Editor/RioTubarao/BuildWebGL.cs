using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RioTubarao.EditorTools
{
    /// <summary>Build WebGL para o itch.io: gzip com fallback, 960x540, sem splash.</summary>
    public static class BuildWebGL
    {
        public const string Out = "Builds/WebGL";

        public static string Build()
        {
            PlayerSettings.companyName = "Rio Tubarao";
            PlayerSettings.productName = "Rio Tubarão";
            PlayerSettings.bundleVersion = "0.1";
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/menu/icone_32.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            Directory.CreateDirectory(Out);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/RioTubarao.unity" },
                locationPathName = Out,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            BuildReport rep = BuildPipeline.BuildPlayer(opts);
            var s = rep.summary;
            return s.result + " " + (s.totalSize / 1024f / 1024f).ToString("0.0") + " MB em " +
                   s.totalTime.TotalSeconds.ToString("0") + " s, erros=" + s.totalErrors;
        }
    }
}
