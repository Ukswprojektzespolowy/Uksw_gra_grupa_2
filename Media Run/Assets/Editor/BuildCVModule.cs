#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class CVModulePrebuild : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string pythonDir = Path.GetFullPath(Path.Combine(projectRoot, "../MediaPipe"));
        string distDir = Path.GetFullPath(Path.Combine(Application.dataPath, "MediaPipe"));
        string scriptPath = Path.Combine(pythonDir, "cv_module.py");
        string pyInstallerExe = Path.Combine(pythonDir, ".venv/Scripts/pyinstaller.exe");

        if (!File.Exists(scriptPath))
        {
            throw new BuildFailedException($"Python source not found at: {scriptPath}");
        }

        Directory.CreateDirectory(distDir);

        string fileName = File.Exists(pyInstallerExe) ? pyInstallerExe : "pyinstaller";
        string arguments = $"--noconfirm --onefile --name CVModule --distpath \"{distDir}\" \"{scriptPath}\"";

        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = pythonDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            throw new BuildFailedException("Failed to start PyInstaller process.");
        }

        string stdOut = process.StandardOutput.ReadToEnd();
        string stdErr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (!string.IsNullOrWhiteSpace(stdOut))
        {
            Debug.Log($"[PyInstaller] {stdOut}");
        }

        if (process.ExitCode != 0)
        {
            throw new BuildFailedException($"PyInstaller failed (exit {process.ExitCode}): {stdErr}");
        }
    }
}
#endif