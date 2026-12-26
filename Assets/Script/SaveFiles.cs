using System;
using System.IO;
using System.Threading;

// 마지막으로 불러온 결과: 저장 없음 / 멀쩡함 / 하나 전 저장으로 열었음 / 둘 다 못 읽음
public enum SaveHealth { None, Good, Backup, Broken }

// 저장 파일을 쓰고 읽는 규칙 (F-5b). Unity 없이 도는 부분이라 로직 테스트가 직접 돌려 봄.
//  - 망가진 파일은 지우거나 덮어쓰지 않고 이름을 바꿔 남김: save.json → save.json.broken-20270115-0930
public static class SaveFiles
{
    public static string Backup(string path) => path + ".bak";
    public static bool Exists(string path) => File.Exists(path) || File.Exists(Backup(path));

    // parse: 못 읽는 글이면 null을 주거나 예외를 던짐
    public static SaveHealth Load<T>(string path, Func<string, T> parse, DateTime now, out T data) where T : class
    {
        data = null;
        if (!Exists(path)) return SaveHealth.None;
        data = Read(path, parse);
        if (data != null) return SaveHealth.Good;
        TrySetAside(path, now);           // 다음 저장이 망가진 파일을 백업 자리에 덮어쓰지 않게 먼저 치움
        data = Read(Backup(path), parse);
        if (data != null) return SaveHealth.Backup;
        TrySetAside(Backup(path), now);
        return SaveHealth.Broken;
    }

    // 임시 파일에 다 쓴 다음, 예전 저장을 .bak으로 남기고 바꿔 넣음 (쓰다가 꺼져도 하나는 남게). 못 쓰면 예외
    // unread = 지금 있는 파일을 읽지 못한 상태: 치우지 못하면 덮어쓰지 않고 실패함
    public static void Write(string path, string text, bool unread, DateTime now)
    {
        if (unread) { SetAside(path, now); SetAside(Backup(path), now); }
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, text);
        if (File.Exists(path)) File.Copy(path, Backup(path), true);
        File.Copy(tmp, path, true);
        File.Delete(tmp);
    }

    static T Read<T>(string path, Func<string, T> parse) where T : class
    {
        for (int i = 0; File.Exists(path); i++)
        {
            try
            {
                string text = File.ReadAllText(path);
                return string.IsNullOrWhiteSpace(text) ? null : parse(text);
            }
            catch (IOException) when (i < 3) { Thread.Sleep(60); }     // 백신이나 동기화가 잠깐 잡고 있을 때
            catch (Exception) { return null; }
        }
        return null;
    }

    static bool TrySetAside(string path, DateTime now)
    {
        try { SetAside(path, now); return true; }
        catch (Exception) { return false; }
    }

    static void SetAside(string path, DateTime now)
    {
        if (!File.Exists(path)) return;
        string name = path + ".broken-" + now.ToString("yyyyMMdd-HHmm", System.Globalization.CultureInfo.InvariantCulture), to = name;
        for (int i = 2; File.Exists(to); i++) to = name + "-" + i;
        File.Move(path, to);
    }
}
