using System.Collections.Generic;

// 설정의 화면 크기 고르기 (F-5b): 0 = 전체 화면, 1부터 = 창 크기. 고른 크기는 Unity가 기억해서 다음에도 그대로 열림.
public static class WindowSize
{
    static readonly (int w, int h)[] Sizes = { (1280, 720), (1600, 900), (1920, 1080), (2560, 1440) };

    // 모니터에 들어가는 크기만 (제목 줄이 있어서 높이는 모니터보다 작아야 함)
    public static List<(int w, int h)> Fits(int screenW, int screenH)
    {
        var list = new List<(int w, int h)>();
        foreach (var s in Sizes) if (s.w <= screenW && s.h < screenH) list.Add(s);
        if (list.Count == 0) list.Add((960, 540));
        return list;
    }

    // 지금 창에 가장 가까운 차례 (창 끝을 끌어 바꾼 크기일 수도 있음)
    public static int Nearest(List<(int w, int h)> list, int w)
    {
        int best = 0;
        for (int i = 1; i < list.Count; i++)
            if (System.Math.Abs(list[i].w - w) < System.Math.Abs(list[best].w - w)) best = i;
        return best + 1;
    }

    public static int Step(int now, int delta, int sizes) => ((now + delta) % (sizes + 1) + sizes + 1) % (sizes + 1);
}
