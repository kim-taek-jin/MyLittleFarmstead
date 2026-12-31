using System.Text;

// 친구 테스트용 플레이 기록 (글만 만듦. 파일에 쓰는 일은 PlayLogWriter). 유니티에 의존하지 않음 (테스트됨).
//  적는 것: 날마다 걸린 시간, 처음 해낸 일과 그때까지 걸린 시간, 그만둔 날과 자리. 이름이나 컴퓨터 정보는 적지 않음
public class PlayLog
{
    public const string FileName = "moonhouse_playlog.txt";
    public const float AwayAfter = 60f;                       // 이만큼 아무것도 안 누르면 자리를 비운 것으로 셈

    readonly StringBuilder done = new StringBuilder();
    float played, away, today, idle;
    int day;
    bool on;
    string here = "";

    public bool On => on;

    // old: 전에 적어 둔 파일 (없으면 빈 글)
    public PlayLog(string old)
    {
        if (string.IsNullOrWhiteSpace(old))
            done.Append(Loc.T("Moonhouse play record. It stays on this computer. Nothing is sent anywhere. You can delete it any time.",
                              "달집 플레이 기록. 이 컴퓨터에만 있고 어디로도 보내지 않아요. 언제든 지워도 돼요.")).Append('\n');
        else done.Append(old.TrimEnd()).Append('\n');
    }

    // 놀기 시작 (처음부터 또는 이어하기)
    public void Begin(int startDay, bool fresh, string version)
    {
        if (on) End();
        on = true;
        day = startDay;
        played = away = today = idle = 0f;
        here = "";
        done.Append('\n').Append(fresh ? Loc.T($"== New game (v{version})", $"== 처음부터 (v{version})")
                                       : Loc.T($"== Continued from day {day} (v{version})", $"== {day}일째에서 이어하기 (v{version})")).Append('\n');
    }

    // touched: 방금 무엇이든 누르거나 움직였는지
    public void Tick(float seconds, bool touched, int nowDay, int hour, string place)
    {
        if (!on) return;
        if (nowDay != day)
        {
            done.Append(Loc.T($"Day {day}: {Time(today)}", $"{day}일째: {Time(today)}")).Append('\n');
            day = nowDay;
            today = 0f;
        }
        idle = touched ? 0f : idle + seconds;
        if (idle > AwayAfter) away += seconds;
        else { played += seconds; today += seconds; }
        here = Loc.T($"day {day}, {hour % 24}:00, {place}", $"{day}일째 {hour % 24}시, {place}");
    }

    // 처음 해낸 일
    public void Mark(string what) { if (on) done.Append(Loc.T($"  {what} (after {Time(played)}, day {day})", $"  {what} ({Time(played)} 만에, {day}일째)")).Append('\n'); }

    // 타이틀로 돌아가거나 끌 때
    public void End()
    {
        if (!on) return;
        done.Append(Tail());
        on = false;
    }

    // 파일에 쓸 글. 갑자기 꺼져도 마지막 자리가 남게, 노는 동안에도 끝줄까지 붙여서 줌
    public string Text => on ? done + Tail() : done.ToString();

    string Tail()
    {
        string s = Loc.T($"Stopped at {here}. Played {Time(played)}", $"그만둔 곳: {here}. 이번에 {Time(played)}");
        if (away >= 60f) s += Loc.T($", away {Time(away)}", $", 자리 비움 {Time(away)}");
        return s + "\n";
    }

    public static string Time(float seconds)
    {
        int s = (int)seconds;
        return s >= 3600 ? Loc.T($"{s / 3600}h {s / 60 % 60}m", $"{s / 3600}시간 {s / 60 % 60}분") : s >= 60 ? Loc.T($"{s / 60}m {s % 60}s", $"{s / 60}분 {s % 60}초") : Loc.T($"{s}s", $"{s}초");
    }
}
