using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Spark.Editor.Installer
{
    /// <summary>
    /// 从 GitHub 安装或更新框架及其依赖，并同步本脚本自身。
    /// </summary>
    [InitializeOnLoad]
    internal static class SparkInstaller
    {
        private const string Title = "Spark 框架";
        private const string InstallMenu = "[Spark-Framework]/安装框架";
        private const string UpdateMenu = "[Spark-Framework]/更新框架";
        private const string RepoUrl = "https://github.com/tianyixin/SparkFramework-Unity.git";
        private const string Branch = "main";
        private const string FrameworkDir = "Packages/com.sparkgame.framework";
        private const string VersionFile = FrameworkDir + "/.spark-version";
        private const string NugetDir = "Packages/nuget-packages";
        private const string NugetForUnityName = "com.github-glitchenzo.nugetforunity";
        private const string SelfPath = "Tools/Editor/SparkInstaller.cs";
        private const string TempKey = "Spark.Installer.Temp";
        private const string ForceKey = "Spark.Installer.Force";

        static SparkInstaller()
        {
            if (string.IsNullOrEmpty(SessionState.GetString(TempKey, string.Empty)) == false)
                EditorApplication.delayCall += ApplyPackages;
        }

        [MenuItem(InstallMenu, true)]
        private static bool CanInstall()
        {
            return File.Exists(VersionFile) == false;
        }

        [MenuItem(UpdateMenu, true)]
        private static bool CanUpdate()
        {
            return File.Exists(VersionFile);
        }

        // 优先级远小于框架菜单，使两者之间出现分隔线
        [MenuItem(InstallMenu, false, -10000)]
        [MenuItem(UpdateMenu, false, -9999)]
        private static void Run()
        {
            var temp = Path.GetFullPath(FileUtil.GetUniqueTempPathInProject());
            try
            {
                Git($"clone --depth 1 --filter=blob:none --sparse -b {Branch} {RepoUrl} \"{temp}\"", ".", "正在检测更新…");
                var remote = ReadCommit(temp);
                var local = File.Exists(VersionFile) ? File.ReadAllLines(VersionFile) : null;
                EditorUtility.ClearProgressBar();
                var force = false;
                if (local == null)
                {
                    if (EditorUtility.DisplayDialog(Title, $"将安装框架：\n{Describe(remote)}", "安装", "取消") == false)
                        return;
                }
                else if (local[0] == remote[0])
                {
                    if (EditorUtility.DisplayDialog(Title, $"框架已是最新：\n{Describe(local)}", "强制更新", "确定") == false)
                        return;

                    force = true;
                }
                else if (EditorUtility.DisplayDialog(Title, $"当前：\n{Describe(local)}\n\n最新：\n{Describe(remote)}", "更新", "取消") == false)
                    return;

                SessionState.SetBool(ForceKey, force);
                Git($"sparse-checkout set --no-cone /Assets/SparkFramework/ /{NugetDir}/NuGet.config /{NugetDir}/packages.config /{SelfPath}", temp, "正在下载框架…");
                EditorUtility.DisplayProgressBar(Title, "合并 NuGet 包清单", 0.3f);
                MergeNugetConfig(Path.Combine(temp, NugetDir));
            }
            catch (OperationCanceledException)
            {
                Debug.Log($"{Title}同步已取消");
                return;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            SessionState.SetString(TempKey, temp);
            var url = ReadDependencies(temp).nugetForUnity;
            if (ManifestValue(NugetForUnityName) == url)
            {
                ApplyPackages();
                return;
            }

            var request = Client.Add(url);
            EditorApplication.update += WaitAdd;

            void WaitAdd()
            {
                if (request.IsCompleted == false)
                    return;

                EditorApplication.update -= WaitAdd;
                if (request.Status == StatusCode.Failure)
                {
                    SessionState.EraseString(TempKey);
                    throw new InvalidOperationException($"安装 NuGetForUnity 失败：{request.Error.message}");
                }

                ApplyPackages();
            }
        }

        private static void ApplyPackages()
        {
            if (Type.GetType("NugetForUnity.PackageRestorer, NuGetForUnity") == null)
                return;

            var temp = SessionState.GetString(TempKey, string.Empty);
            var force = SessionState.GetBool(ForceKey, false);
            SessionState.EraseString(TempKey);
            SessionState.EraseBool(ForceKey);
            try
            {
                EditorUtility.DisplayProgressBar(Title, "还原 NuGet 包", 0.4f);
                EditorApplication.ExecuteMenuItem("NuGet/Restore Packages");

                foreach (var dependency in ReadDependencies(temp).upm)
                {
                    if (force == false && InstalledVersion(dependency.name) == dependency.version)
                        continue;

                    var source = Path.Combine(temp, ".deps", dependency.name);
                    var info = $"正在下载 {dependency.name} {dependency.version}…";
                    if (string.IsNullOrEmpty(dependency.url))
                    {
                        Git($"sparse-checkout add /{dependency.path}/", temp, info);
                        source = temp;
                    }
                    else if (string.IsNullOrEmpty(dependency.path))
                    {
                        Git($"clone --depth 1 -b {dependency.tag} {dependency.url} \"{source}\"", ".", info);
                        DeleteDirectory(Path.Combine(source, ".git"));
                    }
                    else
                        CloneSparse(dependency.url, dependency.tag, source, dependency.path, info);

                    Replace(Path.Combine(source, dependency.path), $"Packages/{dependency.name}");
                }

                var commit = ReadCommit(temp);
                EditorUtility.DisplayProgressBar(Title, "更新框架", 0.9f);
                Replace(Path.Combine(temp, "Assets/SparkFramework"), FrameworkDir);
                File.WriteAllLines(VersionFile, commit);
                File.Copy(Path.Combine(temp, SelfPath), SelfFile(), true);
                DeleteDirectory(temp);
                Debug.Log($"{Title}已同步到 {Short(commit[0])}");
            }
            catch (OperationCanceledException)
            {
                Debug.Log($"{Title}同步已取消");
                return;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Client.Resolve();
            AssetDatabase.Refresh();
        }

        private static void MergeNugetConfig(string source)
        {
            Directory.CreateDirectory(NugetDir);
            var packageJson = $"{NugetDir}/package.json";
            if (File.Exists(packageJson) == false)
                File.WriteAllText(packageJson, "{ \"name\": \"nuget-packages\",\"version\": \"1.0.0\",\"displayName\": \"NuGetPackages\", \"description\": \"NuGetPackages\", \"dependencies\": {}}");

            var nugetConfig = $"{NugetDir}/NuGet.config";
            if (File.Exists(nugetConfig) == false)
                File.Copy(Path.Combine(source, "NuGet.config"), nugetConfig);

            var packagesConfig = $"{NugetDir}/packages.config";
            if (File.Exists(packagesConfig) == false)
            {
                File.Copy(Path.Combine(source, "packages.config"), packagesConfig);
                return;
            }

            var target = XDocument.Load(packagesConfig);
            foreach (var package in XDocument.Load(Path.Combine(source, "packages.config")).Root.Elements("package"))
            {
                var id = (string)package.Attribute("id");
                var version = (string)package.Attribute("version");
                var existing = target.Root.Elements("package").FirstOrDefault(e => string.Equals((string)e.Attribute("id"), id, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    target.Root.Add(new XElement(package));
                    continue;
                }

                var current = (string)existing.Attribute("version");
                if (current == version)
                    continue;

                if ((bool?)package.Attribute("manuallyInstalled") == true)
                {
                    Debug.LogWarning($"NuGet 包 {id} 的版本 {current} 与框架要求的 {version} 不一致，已改为 {version}");
                    existing.SetAttributeValue("version", version);
                }
                else if (Version.Parse(version) > Version.Parse(current))
                    existing.SetAttributeValue("version", version);
            }

            target.Save(packagesConfig);
        }

        private static Dependencies ReadDependencies(string temp)
        {
            return JsonUtility.FromJson<Dependencies>(File.ReadAllText(Path.Combine(temp, "Assets/SparkFramework/dependencies.json")));
        }

        private static string[] ReadCommit(string temp)
        {
            var output = Git("log -1 --date=format-local:\"%Y-%m-%d %H:%M\" --format=%H%n%cd%n%s", temp, "读取框架版本");
            return output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static string Describe(string[] commit)
        {
            var time = commit.Length > 1 ? commit[1] : "未知时间";
            var message = commit.Length > 2 ? commit[2] : "未知提交信息";
            return $"{Short(commit[0])}  {time}\n{message}";
        }

        private static string InstalledVersion(string name)
        {
            var path = $"Packages/{name}/package.json";
            return File.Exists(path) ? JsonUtility.FromJson<PackageManifest>(File.ReadAllText(path)).version : string.Empty;
        }

        private static string ManifestValue(string name)
        {
            return Regex.Match(File.ReadAllText("Packages/manifest.json"), $"\"{Regex.Escape(name)}\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value;
        }

        private static void CloneSparse(string url, string branch, string directory, string sparseArguments, string info)
        {
            Git($"clone --depth 1 --filter=blob:none --sparse -b {branch} {url} \"{directory}\"", ".", info);
            Git($"sparse-checkout set {sparseArguments}", directory, info);
        }

        private static string Git(string arguments, string workingDirectory, string info)
        {
            var startInfo = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            startInfo.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";

            using var process = new Process { StartInfo = startInfo };
            var output = new StringBuilder();
            var error = new StringBuilder();
            process.OutputDataReceived += (_, e) => output.AppendLine(e.Data);
            process.ErrorDataReceived += (_, e) => error.AppendLine(e.Data);
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            while (process.WaitForExit(100) == false)
            {
                if (EditorUtility.DisplayCancelableProgressBar(Title, info, 0f))
                {
                    process.Kill();
                    throw new OperationCanceledException("已取消");
                }
            }

            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"git {arguments} 执行失败：{error}");

            return output.ToString();
        }

        private static void Replace(string source, string target)
        {
            FileUtil.DeleteFileOrDirectory(target);
            FileUtil.CopyFileOrDirectory(source, target);
        }

        private static void DeleteDirectory(string directory)
        {
            foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(directory, true);
        }

        private static string SelfFile([CallerFilePath] string path = "")
        {
            return path;
        }

        private static string Short(string hash)
        {
            return hash[..7];
        }

#pragma warning disable CS0649
        /// <summary>
        /// 框架依赖清单。
        /// </summary>
        [Serializable]
        private sealed class Dependencies
        {
            public string nugetForUnity;
            public UpmDependency[] upm;
        }

        /// <summary>
        /// 以 embedded 形式安装的 UPM 依赖；url 为空表示位于框架仓库自身。
        /// </summary>
        [Serializable]
        private sealed class UpmDependency
        {
            public string name;
            public string url;
            public string path;
            public string tag;
            public string version;
        }

        /// <summary>
        /// package.json 中读取的版本信息。
        /// </summary>
        [Serializable]
        private sealed class PackageManifest
        {
            public string version;
        }
#pragma warning restore CS0649
    }
}
