using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

[assembly: AssemblyTitle("BIOS Menu Studio Single-File Launcher")]
[assembly: AssemblyProduct("BIOS Menu Studio")]
[assembly: AssemblyVersion("1.13.0.0")]
[assembly: AssemblyFileVersion("1.13.0.0")]
[assembly: AssemblyInformationalVersion("1.13.0-portable-single-file-win11")]

namespace BIOSMenuStudio.Launcher
{
    internal static class Program
    {
        private const string Product = "BIOS Menu Studio";
        private const string Version = "1.13.0";
        private const string PayloadResource = "BIOSMenuStudioPayload.zip";
        private const string PayloadHashResource = "BIOSMenuStudioPayload.sha256";
        private const string InnerExeHashResource = "BIOSMenuStudioInnerExe.sha256";
        private const int Windows11Build = 22000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct RtlOsVersionInfo
        {
            public uint dwOSVersionInfoSize;
            public uint dwMajorVersion;
            public uint dwMinorVersion;
            public uint dwBuildNumber;
            public uint dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
        }

        [DllImport("ntdll.dll")]
        private static extern int RtlGetVersion(ref RtlOsVersionInfo versionInfo);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        private static int WindowsBuild()
        {
            try
            {
                var info = new RtlOsVersionInfo();
                info.dwOSVersionInfoSize = (uint)Marshal.SizeOf(typeof(RtlOsVersionInfo));
                info.szCSDVersion = "";
                if (RtlGetVersion(ref info) == 0 && info.dwBuildNumber > 0) return (int)info.dwBuildNumber;
            }
            catch { }
            return Environment.OSVersion.Version.Build;
        }

        private static void ShowMessage(string text, string caption, uint icon)
        {
            MessageBoxW(IntPtr.Zero, text, caption, icon);
        }

        private static string ReadResourceText(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (stream == null) throw new InvalidOperationException("Embedded resource missing: " + name);
                using (var reader = new StreamReader(stream, Encoding.ASCII))
                    return reader.ReadToEnd().Trim().ToLowerInvariant();
            }
        }

        private static string Sha256Hex(Stream stream)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(stream);
                var text = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) text.Append(b.ToString("x2"));
                return text.ToString();
            }
        }

        private static string Sha256File(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                return Sha256Hex(fs);
        }

        private static void VerifyPayloadHash(Stream payload, string expected)
        {
            string actual = Sha256Hex(payload);
            payload.Position = 0;
            if (!String.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Embedded payload SHA-256 mismatch.");
        }

        private static bool CacheIsReady(string runtimeDir, string expectedPayloadHash, string expectedInnerExeHash)
        {
            try
            {
                string marker = Path.Combine(runtimeDir, ".payload.sha256");
                string exe = Path.Combine(runtimeDir, "BIOSMenuStudio.exe");
                return File.Exists(exe) && File.Exists(marker)
                    && String.Equals(File.ReadAllText(marker).Trim(), expectedPayloadHash, StringComparison.OrdinalIgnoreCase)
                    && String.Equals(Sha256File(exe), expectedInnerExeHash, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        /// <summary>Verify the embedded payload and extract it to the portable adjacent data folder. Returns 0 on success.</summary>
        private static int ExtractPayload(string runtimeDir, bool showErrors)
        {
            string tempDir = null;
            try
            {
                string expectedPayload = ReadResourceText(PayloadHashResource);
                string expectedInnerExe = ReadResourceText(InnerExeHashResource);
                using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResource))
                {
                    if (payload == null) throw new InvalidOperationException("Embedded runtime payload missing.");
                    VerifyPayloadHash(payload, expectedPayload);
                    if (CacheIsReady(runtimeDir, expectedPayload, expectedInnerExe)) return 0;

                    Directory.CreateDirectory(Path.GetDirectoryName(runtimeDir));
                    tempDir = runtimeDir + ".extracting-" + Process.GetCurrentProcess().Id;
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                    Directory.CreateDirectory(tempDir);
                    string rootWithSeparator = Path.GetFullPath(tempDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    using (var archive = new ZipArchive(payload, ZipArchiveMode.Read, false))
                    {
                        foreach (ZipArchiveEntry entry in archive.Entries)
                        {
                            string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                            string destination = Path.GetFullPath(Path.Combine(tempDir, relative));
                            if (!destination.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException("Unsafe payload entry: " + entry.FullName);
                            if (entry.Name.Length == 0)
                            {
                                Directory.CreateDirectory(destination);
                                continue;
                            }
                            Directory.CreateDirectory(Path.GetDirectoryName(destination));
                            entry.ExtractToFile(destination, true);
                        }
                    }
                    string innerExe = Path.Combine(tempDir, "BIOSMenuStudio.exe");
                    if (!File.Exists(innerExe) || !String.Equals(Sha256File(innerExe), expectedInnerExe, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Extracted application failed its SHA-256 verification.");
                    File.WriteAllText(Path.Combine(tempDir, ".payload.sha256"), expectedPayload, Encoding.ASCII);
                    if (Directory.Exists(runtimeDir)) Directory.Delete(runtimeDir, true);
                    Directory.Move(tempDir, runtimeDir);
                    tempDir = null;
                    return 0;
                }
            }
            catch (Exception ex)
            {
#if LAUNCHER_TEST
                try
                {
                    string testLog = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "launcher-test-error.log");
                    File.AppendAllText(testLog, DateTimeOffset.Now.ToString("O") + " runtimeDir=" + runtimeDir + "\r\n" + ex + "\r\n\r\n");
                }
                catch { }
#endif
                if (showErrors) ShowMessage("无法在单文件旁边准备便携数据目录。\n请将 BIOSMenuStudio.exe 放到可写文件夹（例如 D:\\Tools\\BIOSMenuStudio）后重试；本程序不会把运行时或数据写到系统盘。\n\n" + ex.Message, Product + " · 启动失败", 0x10);
                return 2;
            }
            finally
            {
                if (tempDir != null && Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, true); } catch { }
                }
            }
        }

        private static string DataDirectory()
        {
            return Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "BIOSMenuStudio_Data");
        }

        private static string RuntimeDirectory()
        {
            return Path.Combine(DataDirectory(), "Runtime", "v" + Version);
        }

        /// <summary>
        /// Portable single EXE: the first run prepares only BIOSMenuStudio_Data next to the EXE,
        /// then requests one UAC to start the WinUI app with its --workspace inside that same data folder.
        /// Nothing is extracted or cached in Program Files, LocalAppData or another system-drive location.
        /// </summary>
        private static int LaunchPortable()
        {
            string runtimeDir = RuntimeDirectory();
            int prepared = ExtractPayload(runtimeDir, true);
            if (prepared != 0) return prepared;
            string exe = Path.Combine(runtimeDir, "BIOSMenuStudio.exe");
            string workspaceDir = Path.Combine(DataDirectory(), "Workspace");
            try
            {
                Directory.CreateDirectory(workspaceDir);
                var start = new ProcessStartInfo(exe)
                {
                    UseShellExecute = true, Verb = "runas", WorkingDirectory = runtimeDir,
                    Arguments = "--workspace \"" + workspaceDir + "\""
                };
                Process.Start(start);
                return 0;
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return 0; // user cancelled UAC: do nothing
                ShowMessage("需要管理员权限才能启动 BIOS Menu Studio。\n\n" + ex.Message, Product + " · 需要管理员权限", 0x10);
                return 3;
            }
            catch (Exception ex)
            {
                ShowMessage("无法启动 BIOS Menu Studio：\n\n" + ex.Message, Product + " · 启动失败", 0x10);
                return 4;
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            int build = WindowsBuild();
#if LAUNCHER_TEST
            string simulated = Environment.GetEnvironmentVariable("BIOSMENU_LAUNCHER_TEST_WIN10_BUILD");
            if (!String.IsNullOrEmpty(simulated)) build = Int32.Parse(simulated);
#endif
            if (build < Windows11Build)
            {
                // Windows 10: show the environment notice only. Never extract the payload, request UAC, or start the app.
                string text = "检测到当前系统为 Windows 10。\r\n\r\n"
                    + "此单文件版需要 Windows 11 及对应的 .NET 运行环境（.NET 8 Desktop Runtime / Windows App Runtime）。\r\n"
                    + "请补充对应环境后再运行。\r\n\r\n本次仅显示此提示，不会启动程序。";
#if LAUNCHER_TEST
                if (args.Length > 0 && args[0] == "--test-prompt-only") return 86;
#endif
                ShowMessage(text, Product + " · 需要补充 .NET 环境", 0x40);
                return 86;
            }
#if LAUNCHER_TEST
            if (args.Length >= 2 && args[0] == "--test-extract") return ExtractPayload(args[1], false);
            if (args.Length >= 1 && args[0] == "--test-prepare-adjacent")
            {
                Directory.CreateDirectory(Path.Combine(DataDirectory(), "Workspace"));
                return ExtractPayload(RuntimeDirectory(), false);
            }
#endif
            // Windows 11: prepare the local portable cache as the current user (no UAC needed for
            // extraction), then show one UAC to start the inner requireAdministrator WinUI process.
            return LaunchPortable();
        }
    }
}
