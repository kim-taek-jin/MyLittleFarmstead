using System;

// 장날 흥정의 규칙과 할아버지의 말. Unity 없이 도는 계산만 (로직 테스트).
//  - 덤 +10%에서 시작, 네 마디까지. 조르기 / 맛보기 / 돌아서는 척 / 그 값에 하기
//  - 할아버지 기분은 숫자로 보여 주지 않고 얼굴과 말로만. 장날마다 사정이 달라서, 첫마디를 잘 들으면 길이 보임
//  - 운(주사위)은 없음: 같은 사정에 같은 말이면 늘 같은 결과
public enum HaggleDay { Tired, Hungry, Cheerful, Stubborn }
public enum HaggleMove { Ask, Taste, Walk, Deal }
public enum HaggleFace { Calm, Glad, Cross }

public class HaggleTalk
{
    public const int Turns = 4, StartOffer = 10, MaxOffer = 50, MaxMood = 4;
    const int AskUp = 10, WalkUp = 20, TreatUp = 5;

    // 장날이 돌아오는 차례 (첫 장날은 허리 아픈 날)
    static readonly HaggleDay[] order = { HaggleDay.Tired, HaggleDay.Hungry, HaggleDay.Cheerful, HaggleDay.Stubborn, HaggleDay.Hungry, HaggleDay.Tired, HaggleDay.Stubborn, HaggleDay.Cheerful };
    public static HaggleDay DayFor(int day) => order[Math.Max(0, day) / MarketState.MarketCycle % order.Length];

    public readonly HaggleDay Day;
    public int Offer { get; private set; } = StartOffer;      // 덤 (%)
    public int Mood { get; private set; }
    public int Left { get; private set; } = Turns;            // 남은 마디
    public bool Over { get; private set; }
    public bool Agreed { get; private set; }
    public bool Tasted { get; private set; }
    public bool Walked { get; private set; }
    public string Line { get; private set; }                  // 할아버지가 방금 한 말
    public float Bonus => Agreed ? Offer / 100f : 0f;

    public HaggleFace Face => Over ? (Agreed ? HaggleFace.Glad : HaggleFace.Cross)
                            : Mood >= 3 ? HaggleFace.Glad : Mood <= 0 ? HaggleFace.Cross : HaggleFace.Calm;

    public HaggleTalk(HaggleDay day)
    {
        Day = day;
        Mood = day == HaggleDay.Cheerful ? 3 : 2;
        Line = Opening(day);
    }

    public bool Can(HaggleMove move) => !Over && (move != HaggleMove.Taste || !Tasted);

    public void Play(HaggleMove move)
    {
        if (!Can(move)) return;
        switch (move)
        {
            case HaggleMove.Deal:
                End(true, Loc.T("Fair enough.\nWe have a deal.", "그만하면 됐네.\n그 값에 하세."));
                return;

            case HaggleMove.Ask:
                Mood -= Day == HaggleDay.Stubborn ? 2 : 1;
                if (Mood < 0) { End(false, Loc.T("Enough! You'd haggle the shirt off my back.\nNo deal today.", "어허, 그만하게! 아주 거저 달라고 하지.\n오늘은 없던 일로 하세.")); return; }
                Raise(AskUp);
                Line = AskLine();
                break;

            case HaggleMove.Taste:
                Tasted = true;
                Mood = Math.Min(MaxMood, Mood + (Day == HaggleDay.Hungry ? 2 : 1));
                if (Day == HaggleDay.Hungry) Raise(TreatUp);
                Line = Day == HaggleDay.Hungry
                    ? Loc.T("Oh, this is good! I was starving.\nHere, I'll add a little for that.", "아이고, 맛나다! 마침 출출했는데.\n이건 고마워서 조금 더 얹어 줌세.")
                    : Loc.T("You brought this for me? Not bad at all.\nThat puts me in a better mood.", "나 주려고 챙겨 왔나? 맛이 제법이구먼.\n먹고 나니 마음이 좀 풀리네.");
                break;

            case HaggleMove.Walk:
                if (Walked) { End(false, Loc.T("Off you go again?\nI won't call you back twice.", "또 가는가?\n두 번은 안 부르네. 잘 가게.")); return; }
                if (Mood < WalkNeeds) { End(false, Loc.T("Suit yourself.\nSee you next market day.", "그러든지.\n다음 장날에나 보세.")); return; }
                Walked = true;
                if (Day != HaggleDay.Tired) Mood--;
                Raise(WalkUp);
                Line = Day == HaggleDay.Tired
                    ? Loc.T("Wait, wait! I don't want to carry it all home.\nI'll give you a good deal more.", "어이, 잠깐! 이걸 도로 지고 갈 순 없지.\n내 넉넉히 더 쳐줌세.")
                    : Day == HaggleDay.Stubborn
                    ? Loc.T("Hm? You're not going to pester me?\nWell, for someone that polite I'll add more.", "어? 자넨 조르지도 않고 가나?\n그리 점잖으니 내가 더 쳐줘야지.")
                    : Loc.T("Hey now, come back here!\nWe were getting along so well. I'll add more.", "어이, 이 사람! 이리 와 보게.\n얘기 잘 하다 말고. 내 더 쳐줌세.");
                break;
        }
        Left--;
        if (Left <= 0) End(true, Loc.T("That's plenty of talk.\nLet's settle on that.", "이만하면 할 말은 다 했네.\n그 값으로 정하세."));
        else if (Offer >= MaxOffer) End(true, Loc.T("Ha! You drive a fine bargain.\nThat's as high as I go.", "허허, 장사 잘하는구먼!\n더는 못 올리네. 이 값에 하세."));
    }

    // 돌아서는 척이 통하는 기분: 짐이 무거운 날은 웬만하면, 다들 조른 날은 아직 조르지 않았으면, 다른 날은 웃고 있을 때만
    int WalkNeeds => Day == HaggleDay.Tired ? 1 : Day == HaggleDay.Stubborn ? 2 : 3;

    void Raise(int by) { Offer = Math.Min(MaxOffer, Offer + by); }

    void End(bool agreed, string line) { Over = true; Agreed = agreed; Line = line; }

    string AskLine()
    {
        if (Mood >= 3) return Loc.T("Ha ha, why not? Business is good.\nI'll add a bit more.", "허허, 그러지 뭐. 오늘 장사도 잘됐는데.\n조금 더 얹어 줌세.");
        if (Mood == 2) return Loc.T("Hm, all right.\nI can go a little higher.", "음, 그래.\n조금은 더 쳐줄 수 있지.");
        if (Mood == 1) return Loc.T("You don't give up, do you...\nFine, a little more.", "거참, 끈질기구먼...\n알았네, 조금만 더.");
        return Loc.T("That's really as far as I go.\nOne more word and I'm packing up.", "이게 정말 마지막일세.\n한 번만 더 조르면 접고 가네.");
    }

    public static string Opening(HaggleDay day)
    {
        switch (day)
        {
            case HaggleDay.Tired: return Loc.T("Oof, my back. I'd love to go home light today.\nSo, how much will it be?", "아이고 허리야. 오늘은 짐 없이 들어가고 싶네.\n자, 얼마면 되겠나?");
            case HaggleDay.Hungry: return Loc.T("I came out before dawn and skipped breakfast.\nSo, how much will it be?", "새벽부터 나오느라 아침을 걸렀더니...\n자, 얼마면 되겠나?");
            case HaggleDay.Cheerful: return Loc.T("Business is good today! Ha ha.\nGo on, just ask.", "오늘은 개시부터 장사가 잘되네! 허허.\n어디, 편하게 말해 보게.");
            default: return Loc.T("Everyone keeps asking for more today.\nDon't you start pestering me too.", "오늘따라 다들 더 달라고 졸라 대는구먼.\n자네까지 조르진 말게.");
        }
    }
}
