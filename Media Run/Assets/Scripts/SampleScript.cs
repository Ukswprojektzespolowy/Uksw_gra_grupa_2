using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class SampleScript : MonoBehaviour
{
    private Process _cvProcess;

    void Start()
    {
        string exePath = Path.GetFullPath(Path.Combine(Application.dataPath, "MediaPipe/CVModule.exe"));
        string workingDir = Path.GetDirectoryName(exePath);

        if (!File.Exists(exePath))
        {
            Debug.LogError($"CVModule.exe not found at: {exePath}");
            return;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = "--run-sample",
            WorkingDirectory = workingDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        }; 

        _cvProcess = new Process { StartInfo = startInfo, EnableRaisingEvents = true };

        _cvProcess.OutputDataReceived += (_, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
            {
                Debug.Log($"[CVModule] {args.Data}");
            }
        };

        _cvProcess.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
            {
                Debug.LogWarning($"[CVModule STDERR] {args.Data}");
            }
        };

        _cvProcess.Exited += (_, __) =>
        {
            Debug.Log($"[CVModule] Exited with code {_cvProcess.ExitCode}");
        };

        _cvProcess.Start();
        _cvProcess.BeginOutputReadLine();
        _cvProcess.BeginErrorReadLine();

        Debug.Log("It works!");
    }

    void OnApplicationQuit()
    {
        StopCvProcess();
    }

    void OnDestroy()
    {
        StopCvProcess();
    }

    private void StopCvProcess()
    {
        if (_cvProcess == null) return;

        try
        {
            if (!_cvProcess.HasExited)
            {
                _cvProcess.Kill();
                _cvProcess.WaitForExit(1000);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Error stopping CVModule process: {ex.Message}");
        }
        finally
        {
            _cvProcess.Dispose();
            _cvProcess = null;
        }
    }
}