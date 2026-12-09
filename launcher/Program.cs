// Mesen 简体中文版 - 单文件启动器
// 行为规格见仓库根目录 SPEC.md 第 6 节。
// 编译：dotnet publish Launcher.csproj -c Release -r win-x64
//   （需 NativeAOT：MSVC + Windows SDK，并设置 LIB/INCLUDE 环境变量）
// 前置：把程序目录打包为 mesen-archive.7z，7-Zip 官方的 7zr.exe
//       （https://www.7-zip.org/a/7zr.exe）放入本目录作为嵌入资源。

using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Program
{
    private static string ExtractResource(string name, string targetPath)
    {
        var asm = Assembly.GetExecutingAssembly();
        using var src = asm.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"resource missing: {name}");
        using var dst = File.Create(targetPath);
        src.CopyTo(dst);
        return targetPath;
    }

    private static void ExtractArchive(string sevenZrPath, string archivePath, string targetDir)
    {
        var psi = new ProcessStartInfo
        {
            FileName = sevenZrPath,
            Arguments = $"x -y -o\"{targetDir}\" \"{archivePath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var p = Process.Start(psi)!;
        p.WaitForExit();
        if (p.ExitCode != 0)
            throw new InvalidOperationException($"extract failed, exit={p.ExitCode}");
    }

    private static int Main()
    {
        try
        {
            string exeDir = AppContext.BaseDirectory;
            string mesenDir = Path.Combine(exeDir, "Mesen");
            string mesenExe = Path.Combine(mesenDir, "Mesen.exe");

            // 1) 首次运行：解压内嵌归档；后续运行：已存在则跳过
            if (!File.Exists(mesenExe))
            {
                string sevenZrPath = Path.Combine(exeDir, "7zr.tmp");
                string archivePath = Path.Combine(exeDir, "mesen.tmp");
                ExtractResource("embedded.7zr.exe", sevenZrPath);
                ExtractResource("embedded.mesen.7z", archivePath);
                try
                {
                    ExtractArchive(sevenZrPath, archivePath, mesenDir);
                }
                finally
                {
                    try { File.Delete(sevenZrPath); } catch { }
                    try { File.Delete(archivePath); } catch { }
                }
            }

            if (!File.Exists(mesenExe))
                return 1;

            // 2) 把核心库复制到 Documents\Mesen2（2.1.1 从这里加载部分原生依赖）
            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string dataDir = Path.Combine(docs, "Mesen2");
                Directory.CreateDirectory(dataDir);
                foreach (string f in new[] { "MesenCore.dll", "MesenNesDB.txt", "libSkiaSharp.dll", "libHarfBuzzSharp.dll" })
                {
                    string s = Path.Combine(mesenDir, f);
                    if (File.Exists(s))
                        File.Copy(s, Path.Combine(dataDir, f), overwrite: true);
                }
            }
            catch { }

            // 3) 启动模拟器（工作目录 = 程序目录，保证便携模式定位 settings.json）
            var start = new ProcessStartInfo
            {
                FileName = mesenExe,
                WorkingDirectory = mesenDir,
                UseShellExecute = true,
            };
            Process.Start(start);
            return 0;
        }
        catch (Exception ex)
        {
            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                File.WriteAllText(Path.Combine(docs, "MesenLauncher_error.txt"), ex.ToString());
            }
            catch { }
            return 2;
        }
    }
}
