using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴: 내 작은 농장 > 빌드 (F-5d). 결과는 프로젝트 폴더의 Builds/ (저장소에는 안 올라감). 순서는 Docs/RELEASE_STEPS.md
//  체험판은 DEMO_BUILD를 이 빌드에만 붙이므로 프로젝트 설정은 바뀌지 않음
static class BuildMenu
{
    const string Exe = "MyLittleFarmstead", ReadMe = "Docs/playtest/READ_ME_FIRST.txt";

    [MenuItem("내 작은 농장/빌드/1 점검용 맥 (개발 키 켜짐)")] static void MacDev() => Build(BuildTarget.StandaloneOSX, false, true);
    [MenuItem("내 작은 농장/빌드/2 맥 체험판")] static void MacDemo() => Build(BuildTarget.StandaloneOSX, true, false);
    [MenuItem("내 작은 농장/빌드/3 윈도우 체험판")] static void WinDemo() => Build(BuildTarget.StandaloneWindows64, true, false);
    [MenuItem("내 작은 농장/빌드/4 맥 정식판")] static void MacFull() => Build(BuildTarget.StandaloneOSX, false, false);
    [MenuItem("내 작은 농장/빌드/5 윈도우 정식판")] static void WinFull() => Build(BuildTarget.StandaloneWindows64, false, false);

    static void Build(BuildTarget target, bool demo, bool dev)
    {
        const string title = "빌드";
        bool mac = target == BuildTarget.StandaloneOSX;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { EditorUtility.DisplayDialog(title, "▶를 끄고, 오른쪽 아래의 동그라미가 멈춘 뒤에 다시 눌러 주세요.", "알겠어요"); return; }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
        {
            EditorUtility.DisplayDialog(title, (mac ? "맥" : "윈도우") + "용 빌드 도구가 아직 없어요.\n\nUnity Hub > Installs > 6000.0.56f1의 톱니바퀴 > Add modules에서 "
                + (mac ? "Mac Build Support" : "Windows Build Support (Mono)") + "를 설치하고 Unity를 다시 열어 주세요.", "알겠어요");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string name = $"{Exe}-{DemoConfig.Version}-{(mac ? "mac" : "windows")}{(demo ? "-demo" : "")}{(dev ? "-dev" : "")}";
        string builds = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
        string folder = Path.Combine(builds, name), zip = folder + ".zip";
        if (Directory.Exists(folder)) Directory.Delete(folder, true);      // 이 메뉴가 전에 만든 같은 이름의 것만
        if (File.Exists(zip)) File.Delete(zip);
        Directory.CreateDirectory(folder);

        var scenes = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = Path.Combine(folder, Exe + (mac ? ".app" : ".exe")),
            target = target,
            targetGroup = BuildTargetGroup.Standalone,
            options = dev ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = demo ? new[] { "DEMO_BUILD" } : new string[0],
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog(title, "빌드하지 못했어요. Console 창의 빨간 줄을 복사해서 보내 주세요.", "알겠어요");
            return;
        }

        foreach (string d in Directory.GetDirectories(folder, "*DoNotShip")) Directory.Delete(d, true);    // 유니티가 옆에 두는 개발용 정보
        string note = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ReadMe);
        if (!dev && File.Exists(note)) File.Copy(note, Path.Combine(folder, "READ_ME_FIRST.txt"), true);
        bool zipped = !dev && Zip(folder, zip, mac);
        string message = name + "\n\n" + (dev ? "두 번 눌러 열어 보세요." : zipped ? "친구에게는 zip 파일을 보내면 돼요." : "zip은 만들지 못했어요. 폴더를 통째로 압축해 주세요.");
        if (mac && !Universal(folder)) message += "\n\n이 맥 빌드는 인텔이나 애플 칩 가운데 한쪽에서만 돌아요. File > Build Profiles > macOS의 Architecture를 'Intel 64-bit + Apple silicon'으로 바꾸고 다시 해 주세요.";
        EditorUtility.RevealInFinder(zipped ? zip : folder);
        EditorUtility.DisplayDialog(title, message, "알겠어요");
    }

    // 맥의 ditto: 앱의 실행 권한과 서명이 그대로 남음
    static bool Zip(string folder, string zip, bool mac)
    {
        if (!File.Exists("/usr/bin/ditto")) return false;
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo("/usr/bin/ditto", $"-c -k {(mac ? "--sequesterRsrc" : "--norsrc")} --keepParent \"{folder}\" \"{zip}\"") { UseShellExecute = false };
            using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(start)) { p.WaitForExit(); return p.ExitCode == 0 && File.Exists(zip); }
        }
        catch (System.Exception e) { Debug.LogWarning("zip을 만들지 못함: " + e.Message); return false; }
    }

    // 실행 파일의 첫 네 글자가 CA FE BA BE면 인텔과 애플 칩 둘 다 들어 있음
    static bool Universal(string folder)
    {
        string dir = Path.Combine(folder, Exe + ".app", "Contents", "MacOS");
        string[] files = Directory.Exists(dir) ? Directory.GetFiles(dir) : new string[0];
        if (files.Length == 0) return false;
        using (FileStream f = File.OpenRead(files[0])) return f.ReadByte() == 0xCA && f.ReadByte() == 0xFE && f.ReadByte() == 0xBA && f.ReadByte() == 0xBE;
    }
}
