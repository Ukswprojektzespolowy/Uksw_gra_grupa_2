using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>Zarządza procesem <c>CVModule.exe</c> oraz dwukierunkową komunikacją UDP na loopbacku.</summary>
public class PoseClient : MonoBehaviour
{
    public bool logPositions = true;
    [Header("Fallback Port")]
    public int defaultPort = 6769;

    public string latestPosition { get; private set; } = "none";

    private Process _cvProcess;
    private IntPtr _cvJobHandle = IntPtr.Zero;

    private int _pyCommandPort;
    private int _unityListenPort;

    private UdpClient _receiver;
    private UdpClient _sender;
    private IPEndPoint _pyEndPoint;
    private IPEndPoint _remoteAnyEndPoint;

    private bool _isCleanedUp;

/// <summary>Wczytuje konfigurację portów oraz inicjalizuje gniazda UDP do odbioru i wysyłki danych.</summary>
    private void Awake()
    {
        _isCleanedUp = false;

        if (_receiver != null)
            return;

        string configPath = Path.Combine(Application.dataPath, "MediaPipe", "config");
        _pyCommandPort = ReadConfigPort(configPath, defaultPort);
        _unityListenPort = _pyCommandPort + 1;

        _remoteAnyEndPoint = new IPEndPoint(IPAddress.Loopback, 0);

        Socket recvSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        recvSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        recvSocket.Bind(new IPEndPoint(IPAddress.Loopback, _unityListenPort));
        recvSocket.Blocking = false;

        _receiver = new UdpClient();
        _receiver.Client = recvSocket;

        _sender = new UdpClient();
        _pyEndPoint = new IPEndPoint(IPAddress.Loopback, _pyCommandPort);
    }

/// <summary>Uruchamia proces <c>CVModule.exe</c>, przekierowuje logi i wiąże go z Job Object.</summary>
    private void Start()
    {
        string exePath = Path.GetFullPath(Path.Combine(Application.dataPath, "MediaPipe", "CVModule.exe"));
        string workingDir = Path.GetDirectoryName(exePath);

        if (!File.Exists(exePath))
        {
            Debug.LogError($"[PoseClient] CVModule.exe not found at: {exePath}");
            return;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = "--run",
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
                Debug.Log($"[CVModule] {args.Data}");
        };

        _cvProcess.ErrorDataReceived += (_, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
                Debug.LogWarning($"[CVModule STDERR] {args.Data}");
        };

        _cvProcess.Exited += (_, __) =>
        {
            try
            {
                Debug.Log($"[CVModule] Exited with code {_cvProcess?.ExitCode}");
            }
            catch
            {
                Debug.Log("[CVModule] Exited.");
            }
        };

        _cvProcess.Start();
        _cvProcess.BeginOutputReadLine();
        _cvProcess.BeginErrorReadLine();

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        _cvJobHandle = AttachKillOnCloseJob(_cvProcess);
#endif
    }

/// <summary>Odbiera oczekujące pakiety UDP z pozycjami i aktualizuje <see cref="latestPosition"/>.</summary>
    private void Update()
    {
        while (_receiver != null && _receiver.Available > 0)
        {
            try
            {
                byte[] bytes = _receiver.Receive(ref _remoteAnyEndPoint);
                string newPosition = Encoding.UTF8.GetString(bytes).Trim();
                bool shouldLog = latestPosition != newPosition;
                latestPosition = newPosition;
                if (logPositions && shouldLog)
                {
                    Debug.Log("New Position: " + latestPosition);
                }
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock)
            {
                break;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Unity Loopback] Receive error: {ex.Message}");
                break;
            }
        }
    }

/// <summary>Wysyła do modułu CV nazwę pliku zbioru pozycji do załadowania.</summary>
    public void SendPositionFile(string positionFileName)
    {
        if (string.IsNullOrWhiteSpace(positionFileName) || _sender == null)
            return;

        byte[] data = Encoding.UTF8.GetBytes(positionFileName.Trim());
        _sender.Send(data, data.Length, _pyEndPoint);
    }

/// <summary>Odczytuje numer portu z pliku konfiguracyjnego lub zwraca wartość domyślną.</summary>
    private static int ReadConfigPort(string path, int fallback)
    {
        if (!File.Exists(path))
            return fallback;

        foreach (string rawLine in File.ReadAllLines(path))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                continue;

            if (line.StartsWith("port:", StringComparison.OrdinalIgnoreCase))
            {
                string valuePart = line.Substring("port:".Length).Trim();
                if (int.TryParse(valuePart, out int parsedPort))
                    return parsedPort;
            }
        }

        return fallback;
    }

/// <summary>Zatrzymuje proces <c>CVModule.exe</c>, zwalnia uchwyt Job Object i zamyka gniazda UDP.</summary>
    private void Cleanup()
    {
        if (_isCleanedUp)
            return;

        _isCleanedUp = true;

        if (_cvProcess != null)
        {
            try
            {
                if (!_cvProcess.HasExited)
                {
                    _cvProcess.Kill();
                    _cvProcess.WaitForExit(1000);
                }
            }
            catch { }
            finally
            {
                try { _cvProcess.Dispose(); } catch { }
                _cvProcess = null;
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (_cvJobHandle != IntPtr.Zero)
        {
            try { CloseHandle(_cvJobHandle); } catch { }
            _cvJobHandle = IntPtr.Zero;
        }
#endif

        try { _receiver?.Close(); } catch { }
        try { _receiver?.Dispose(); } catch { }
        _receiver = null;

        try { _sender?.Close(); } catch { }
        try { _sender?.Dispose(); } catch { }
        _sender = null;
    }

    private void OnDisable() => Cleanup();
    private void OnDestroy() => Cleanup();
    private void OnApplicationQuit() => Cleanup();

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const int JobObjectExtendedLimitInformation = 9;
    private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x00002000;

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryLimit;
        public UIntPtr PeakJobMemoryLimit;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(
        IntPtr hJob,
        int JobObjectInfoClass,
        IntPtr lpJobObjectInfo,
        uint cbJobObjectInfoLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

/// <summary>Przypisuje proces <c>CVModule.exe</c> do obiektu Job Object zamykającego go przy wyjściu.</summary>
    private static IntPtr AttachKillOnCloseJob(Process proc)
    {
        if (proc == null || proc.HasExited)
            return IntPtr.Zero;

        IntPtr job = CreateJobObject(IntPtr.Zero, null);
        if (job == IntPtr.Zero)
            return IntPtr.Zero;

        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            BasicLimitInformation = new JOBOBJECT_BASIC_LIMIT_INFORMATION
            {
                LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            }
        };

        int size = Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(info, ptr, false);
            if (!SetInformationJobObject(job, JobObjectExtendedLimitInformation, ptr, (uint)size))
            {
                CloseHandle(job);
                return IntPtr.Zero;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }

        if (!AssignProcessToJobObject(job, proc.Handle))
        {
            CloseHandle(job);
            return IntPtr.Zero;
        }

        return job;
    }
#endif
}