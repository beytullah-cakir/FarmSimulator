using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>Apply CrazyGames hosting requirements to every WebGL build.</summary>
public sealed class CrazyGamesBuildSettings : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL) return;
        if ((report.summary.options & BuildOptions.Development) != 0)
            throw new BuildFailedException("CrazyGames için Development Build seçeneğini kapatın; sıkıştırılmış bir WebGL build gereklidir.");

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
    }
}
