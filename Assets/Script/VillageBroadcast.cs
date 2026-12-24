using System.Collections.Generic;

// 마을 방송 (K-1). 아침에 전봇대 확성기에서 이장님 목소리로: "아아, 마을 주민 여러분께 알려드립니다~"
// 장날, 날씨, 계절이 바뀐 것, 새로 열린 길, 새로 이사 온 사람 소식. 할 말이 없는 날은 방송도 없습니다.
// 유니티에 의존하지 않는 규칙만 담았습니다 (화면: BroadcastBanner).
public class MorningNews
{
    public int day;
    public Season before, after;
    public bool raining, snowing;
    public bool forestOpened, lakeOpened, hillOpened;
    public bool mejuSeason;        // 겨울인데 아직 장을 안 담갔음 (K-2)
    public bool lidsOpen;          // 장독 뚜껑이 열려 있음
    public string helpWanted;      // 일손이 필요한 품앗이 자리 (Neighbors.HelpWanted)
    public bool secondWinter;      // F-4b: 계절이 되돌아간 게 아니라 다음 겨울이 온 것
    public string rite;            // 절기 의식 소식 (K-4, Rites.Broadcast)
}

public static class VillageBroadcast
{
    public static string Speaker => Loc.T("Village Head Park", "박 이장님");

    public static List<string> Lines(MorningNews n)
    {
        var body = new List<string>();
        if (n.day == 2)
            body.Add(Loc.T("Someone has moved into the old empty house down the lane. Do say hello, everyone.",
                           "이번에 아랫길 빈집에 새로 이사 온 분이 계십니다. 다들 반갑게 맞아 주시고요."));
        if (n.after > n.before)
            body.Add(n.after == Season.Spring ? Loc.T("The air has softened a lot. Looks like spring is on its way.", "날이 많이 풀렸습니다. 봄이 오나 봅니다.")
                   : n.after == Season.Summer ? Loc.T("It's getting properly warm. Drink plenty of water, everyone.", "날이 제법 덥습니다. 물들 많이 드시고요.")
                   : Loc.T("The mornings are crisp now. Autumn has come.", "아침저녁으로 선선합니다. 가을이 왔습니다."));
        else if (n.after < n.before && !n.secondWinter)
            body.Add(Loc.T("A cold snap has come back. Dress warmly and don't push yourselves.", "꽃샘추위가 왔습니다. 따뜻하게 입으시고, 무리들 하지 마십시오."));
        if (n.forestOpened) body.Add(Loc.T("I hear the path up the back hill is open again.", "뒷산 올라가는 길이 다시 열렸다고 합니다."));
        if (n.lakeOpened) body.Add(Loc.T("The reeds by the reservoir have cleared. You can walk down there now.", "저수지 쪽 갈대가 걷혔답니다. 이제 내려가 보셔도 됩니다."));
        if (n.hillOpened) body.Add(Loc.T("The lane up to Sunset Hill is open.", "노을 언덕 올라가는 길이 열렸습니다."));
        if (MarketState.IsMarketDay(n.day))
            body.Add(Loc.T("Today is market day. The stalls are up in the lane, so drop by.", "오늘은 오일장 서는 날입니다. 장터에 한번들 들러 보세요."));
        else if (MarketState.DaysUntilMarket(n.day) == 1)
            body.Add(Loc.T("Tomorrow is market day. Get your things ready to sell.", "내일은 장날입니다. 내다 팔 것들 미리 챙겨 두시고요."));
        if (!string.IsNullOrEmpty(n.rite)) body.Add(n.rite);
        if (n.snowing) body.Add(Loc.T("Snow tonight made the roads slippery. Careful out there, especially our elders.", "눈이 와서 길이 미끄럽습니다. 어르신들 특히 조심하십시오."));
        else if (n.raining) body.Add(Loc.T("It's raining, so keep your sauce jar lids closed.", "비가 오니 장독 뚜껑들 꼭 덮어 두시고요."));
        if ((n.raining || n.snowing) && n.lidsOpen)
            body.Add(Loc.T("And whoever left their jar lids open, close them quick!", "장독 뚜껑 열어 둔 집은 얼른 가서 덮으시고요!"));
        if (n.mejuSeason && n.day >= 3 && n.day % 4 == 3)
            body.Add(Loc.T("Winter is meju season. Soybeans and salt are at the corner store in the market lane.", "겨울은 메주 쑤는 철입니다. 메주콩이랑 소금은 장터 행복슈퍼에 있습니다."));

        if (!string.IsNullOrEmpty(n.helpWanted) && n.day % 2 == 0)
        {
            switch (n.helpWanted)
            {
                case "steamer": body.Add(Loc.T("Grandma Boksun at the mill could use a hand with her rice-cake steamer.", "방앗간 복순 할매가 떡 시루 올릴 일손이 필요하답니다.")); break;
                case "forge": body.Add(Loc.T("Dongsu's forge needs someone to work the bellows. Lend him a hand, eh?", "동수네 대장간에 풀무질할 사람이 없답니다. 좀 거들어 주쇼.")); break;
                case "sled": body.Add(Loc.T("Little Mina's looking for someone to push her sled on the stream.", "미나가 개울에서 썰매 밀어 줄 사람을 찾는답니다.")); break;
                case "briquettes": body.Add(Loc.T("The village hall needs its coal briquettes carried in. ...Yes, it's me asking.", "마을회관 연탄 들일 일손 좀 부탁합니다. ...네, 저요.")); break;
                case "sluice": body.Add(Loc.T("The sluice wheel at the reservoir is rusted shut. Dongsu says it takes two.", "저수지 수문이 녹슬어 안 돌아간답니다. 동수 말이, 둘은 붙어야 한답니다.")); break;
                case "freezer": body.Add(Loc.T("Myeongsuk at Happy Mart is looking for someone handy with a rag.", "행복슈퍼에서 걸레질 거들어 줄 사람을 찾는답니다.")); break;
                case "weeds": body.Add(Loc.T("The road to the old branch school is all weeds. I'd be glad of a second sickle.", "분교 가는 길에 풀이 우거졌습니다. 낫 하나 더 있으면 좋겠습니다.")); break;
                // F-3b: 가을
                case "orchard": body.Add(Loc.T("Boksun is off up Sunset Hill to look for a bench. Somebody walk with her, the hill is steep.", "복순 할매가 노을 언덕에 걸상 찾으러 가신답니다. 길이 가파르니 누가 같이 좀 올라가 주십시오.")); break;
                case "millwheel": body.Add(Loc.T("There may be a loud noise from the mill today. Don't be alarmed. Be glad.", "오늘 방앗간에서 큰 소리가 날 수 있습니다. 놀라지 마시고, 반가워해 주십시오.")); break;
                case "forge_autumn": body.Add(Loc.T("Dongsu's daughter is home for the weekend. He'd like someone at the bellows. He won't say why.", "동수네 딸이 주말이라 내려왔답니다. 풀무 봐 줄 사람을 찾는데, 왜 찾는지는 말을 안 합니다.")); break;
                case "sprout": body.Add(Loc.T("Mina is collecting fallen leaves for a blanket. For a tree. She'll explain.", "미나가 낙엽을 모으고 있습니다. 이불 만든답니다. 나무 이불이요. 자세한 건 미나한테 물어보십시오.")); break;
                case "sendoff": body.Add(Loc.T("Mina's parents take the bus back today. It'd be nice to have more hands waving.", "미나 엄마 아빠가 오늘 버스로 올라갑니다. 손 흔들어 줄 사람이 많으면 좋겠습니다.")); break;
                case "closed": body.Add(Loc.T("Myeongsuk at Happy Mart wants an opinion on her handwriting. Be kind.", "행복슈퍼에서 글씨 좀 봐 달랍니다. 좋게 말해 주십시오.")); break;
                case "schoolbell": body.Add(Loc.T("I need one more pair of arms by the school turn. It's a heavy one.", "분교 길목에 팔 힘 좋은 사람 하나 필요합니다. 좀 무거운 겁니다.")); break;
                case "postbike_autumn": body.Add(Loc.T("Our mail carrier is writing a book of addresses. If yours is hard to find, stop by the red motorbike.", "집배원이 주소 수첩을 새로 만든답니다. 집 찾기 어려운 분들은 빨간 오토바이로 가 보십시오.")); break;
                case "postbike": body.Add(Loc.T("Our new mail carrier can't make sense of the addresses. If you see a red motorbike, do help.", "새 집배원이 주소를 못 찾아 애를 먹고 있답니다. 빨간 오토바이 보시면 좀 도와주십시오.")); break;
            }
        }

        // 할 말이 없는 날에도 가끔 (사흘에 한 번) 안부 한 마디
        if (body.Count == 0 && n.day > 2 && n.day % 3 == 0)
            body.Add(Loc.T("Nothing special today. Just make sure you all eat well.", "오늘은 별일 없습니다. 다들 밥 잘 챙겨 드시고요."));
        if (body.Count == 0) return body;

        var lines = new List<string> { Loc.T("Ahem, ahem. Attention, everyone in the village.", "아아, 아아. 마을 주민 여러분께 알려드립니다.") };
        lines.AddRange(body);
        lines.Add(Loc.T("That's all from your village head.", "이상, 이장이었습니다."));
        return lines;
    }
}
