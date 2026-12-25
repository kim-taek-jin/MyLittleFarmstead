using System.IO;
using UnityEngine;

// 회사 이름이 바뀌어도 하던 저장을 잃지 않게 (F-5a)
public static class SaveMove
{
    // 저장 폴더 이름에는 회사 이름이 들어가서, 이름을 바꾸면 예전 저장이 안 보임. 처음 켤 때 한 번만 옮겨 옴.
    // 제작자 이름을 정해 회사 이름을 또 바꾸면, 그때까지 쓰던 이름을 여기에 덧붙이기 (새것이 앞)
    static readonly string[] OldCompanies = { "DefaultCompany" };
    const string MovedMark = "save_moved.txt";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AdoptOldSaves()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer) return;
        try
        {
            string here = Application.persistentDataPath;                                   // .../회사 이름/게임 이름
            string root = Path.GetDirectoryName(Path.GetDirectoryName(here));
            foreach (string company in OldCompanies)
                if (Adopt(Path.Combine(root, company, Application.productName), here)) { Debug.Log("[SaveSystem] Copied the save from the old folder: " + company); break; }
        }
        catch (System.Exception e) { Debug.LogWarning("[SaveSystem] Could not copy the old save: " + e.Message); }
    }

    // 예전 폴더의 저장을 새 폴더로 복사 (예전 것은 그대로 둠). 이미 옮겼거나 새 폴더에 저장이 있으면 아무것도 안 함
    public static bool Adopt(string from, string to)
    {
        if (Path.GetFullPath(from) == Path.GetFullPath(to) || !Directory.Exists(from)) return false;
        string mark = Path.Combine(to, MovedMark);
        if (File.Exists(mark)) return false;
        Directory.CreateDirectory(to);
        bool any = false, seen = false;
        foreach (string name in new[] { "save.json", "save_demo.json" })
        {
            seen |= File.Exists(Path.Combine(from, name)) || File.Exists(Path.Combine(from, name + ".bak"));
            if (File.Exists(Path.Combine(to, name)) || File.Exists(Path.Combine(to, name + ".bak"))) continue;
            foreach (string file in new[] { name, name + ".bak" })
            {
                string old = Path.Combine(from, file);
                if (File.Exists(old)) { File.Copy(old, Path.Combine(to, file)); any = true; }
            }
        }
        if (seen) File.WriteAllText(mark, "Old saves checked: " + from);   // 새로 시작해서 저장을 지워도 예전 것이 되살아나지 않게
        return any;
    }
}
