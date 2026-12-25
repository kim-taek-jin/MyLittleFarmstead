// 긴 목록에서 '지금 고른 줄'과 '맨 위에 보이는 줄' (만들기, 궤짝, 장보기 창). Unity 없이 도는 계산만.
public class ListCursor
{
    public int Count { get; private set; }
    public int Visible { get; }
    public int Index { get; private set; }     // 고른 줄 (목록이 비면 -1)
    public int Top { get; private set; }       // 맨 위에 보이는 줄
    public int MaxTop => Count > Visible ? Count - Visible : 0;
    public bool Scrollable => MaxTop > 0;

    public ListCursor(int visible) { Visible = visible; Index = -1; }

    // 목록이 바뀜: 고른 자리와 보던 자리는 되도록 그대로
    public void SetCount(int count)
    {
        Count = count < 0 ? 0 : count;
        Index = Count == 0 ? -1 : Clamp(Index, 0, Count - 1);
        Top = Clamp(Top, 0, MaxTop);
    }

    public void Reset() { Top = 0; Index = Count == 0 ? -1 : 0; }

    // 방향키: 한 줄 위아래. 끝에서는 멈추고, 고른 줄이 늘 보이게
    public void Move(int delta)
    {
        if (Count == 0) return;
        Select(Index + delta);
        if (Index < Top) Top = Index;
        else if (Index >= Top + Visible) Top = Index - Visible + 1;
    }

    // 마우스로 가리키거나 누름: 화면은 움직이지 않음
    public void Select(int index) { if (Count > 0) Index = Clamp(index, 0, Count - 1); }

    // 휠: 화면만 움직임
    public void Scroll(int delta) { Top = Clamp(Top + delta, 0, MaxTop); }

    static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
}
