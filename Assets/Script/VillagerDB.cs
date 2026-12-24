using System.Collections.Generic;
using UnityEngine;

// K-3: 이야기 한 장(章). 심부름 대신 "같이 하는 일" 하나 (품앗이, 새참, 마실, 그리고 그 사람만의 일)
public enum ChapterKind { Pumasi, Saecham, Masil, Fish, Letter, Acorn, Release }   // F-1 Acorn: 미나와 뒷산에 도토리 심기, F-2b Release: 저수지에서 같이 놓아주기

public class ChapterDef
{
    public ChapterKind kind;
    public Season season = Season.Winter;   // F-1: 이 장이 열리는 계절 (겨울 장 3개 → 봄 장 → …)
    public int fromDay;                   // F-3b: 그 계절의 며칠째부터 열리는지 (추석이 지난 뒤, 벼를 벤 뒤). 0 = 첫날부터
    public string[] guests = new string[0];   // F-3b: 그 자리에 같이 와 있는 손님 (동수 아저씨 딸, 미나 부모님)
    public string invite;                 // 이 장이 열려 있을 때 낮에 말을 걸면 하는 말
    public string[] scene;                // 장면 대사 (품앗이를 마쳤을 때, 새참을 먹을 때, 마실에서)
    public string hint;                   // 생활 일지·오늘 미리보기: 다음에 할 일
    public string spot;                   // 품앗이 자리: "steamer", "forge", "sled", "briquettes"
    public string[] steps;                // 품앗이: [E] 한 번마다 하는 일 (보통 셋)
    public string needItem;               // 새참: 이 음식이어야 함 (null이면 아무 음식)
    public int gold;
    public ItemStack[] rewardItems = new ItemStack[0];
    public string unlock;                 // 해금 키 (레시피, 가게, 낚시)
    public string unlockText;
    public string favor;                  // 품앗이로 돌려받는 것 (해금 키: favor_jang, favor_hoe, favor_water, favor_hands)
    public string favorText;
    public float heart;
}

// 회색 주민 정의 (한국 시골 사람들). 이야기 한 장을 넘길 때마다 색이 1/3씩 돌아옵니다.
public class VillagerDef
{
    public string id;
    public string name;
    public string scene;
    public Vector2 position;
    public Vector2 eveningPosition;       // 저녁(18~22시)에 앉아 있는 자리 (마실 가는 곳)
    public Season arrives = Season.Winter;   // F-2b: 마을에 오는 계절 (집배원 한결은 여름)
    public string eveningScene;           // F-2b: 저녁 자리가 다른 장면이면 그 이름 (한결: 저수지 = Farm)
    public string eveningPlace;           // "방앗간 평상" 같은 이름 (안내용)
    public string intro;
    public string[] grayIdle;
    public string[] colorIdle;
    public string restored;    // 색을 모두 되찾았을 때 대사
    public string[] seasonLines = new string[4];   // 마음의 계절별 한마디 (겨울, 봄, 여름, 가을)
    public string[] masilLines;           // 이야기를 다 넘긴 뒤에도 저녁 마실에서 하는 말
    public ChapterDef[] chapters;
}

public static class VillagerDB
{
    public static readonly List<VillagerDef> All = new List<VillagerDef>();

    // 해금 키 → 시장에서 새로 파는 아이템
    public static readonly Dictionary<string, ItemForSale> ShopUnlocks = new Dictionary<string, ItemForSale>
    {
        { "shop_sunflower", new ItemForSale { itemName = "Sunflower Seed", price = 60 } },
    };

    static ItemStack[] Items(params object[] pairs)
    {
        var list = new ItemStack[pairs.Length / 2];
        for (int i = 0; i < list.Length; i++) list[i] = new ItemStack((string)pairs[i * 2], (int)pairs[i * 2 + 1]);
        return list;
    }

    // 한국어/영어: 대사는 Loc.T로 지금 언어를 골라 만들고, 언어가 바뀌면 다시 만듭니다.
    static string L(string en, string ko) => Loc.T(en, ko);

    static VillagerDB()
    {
        Build();
        Loc.Changed += () => { All.Clear(); Build(); };
    }

    static void Build()
    {
        // ---------------- Grandma Boksun: the rice mill and rice-cake shop (Market) ----------------
        All.Add(new VillagerDef
        {
            id = "rosa",
            name = L("Grandma Boksun", "복순 할머니"),
            scene = "Market",
            position = new Vector2(-6.0f, 1.0f),
            intro = L("Oh my, a new face! Forgive me, dear... Since my husband passed, the mill has gone quiet and everything faded. Even my rice cakes taste gray.",
                      "아이고, 처음 보는 얼굴이네. 미안해요... 영감 가고 나서 방앗간 소리가 멎더니, 세상이 다 바랬어. 떡 맛까지 잿빛이야."),
            grayIdle = new[] { L("The mill used to rumble from dawn. Now it's just me and the clock.", "새벽부터 방앗간이 쿵쿵 울렸는데. 요즘은 나랑 시계 소리뿐이야."),
                               L("I steam rice cakes out of habit, then don't eat them.", "버릇처럼 떡을 찌고는, 정작 먹지를 않아.") },
            colorIdle = new[] { L("Come by anytime! The rice cakes are still warm.", "아무 때나 와요! 떡이 아직 따끈해."),
                                L("You look thin. Did you eat? Eat, eat!", "얼굴이 반쪽이네. 밥은 먹었어? 먹어, 먹어!"),
                                L("He would have liked you, you know.", "우리 영감이 봤으면 참 좋아했을 텐데.") },
            restored = L("I can see the colors again... Thank you, dear. Truly.", "색이 다시 보여... 고마워요. 정말로."),
            seasonLines = new[]
            {
                L("Winter nights are long when you're alone. Come in, warm your hands.", "혼자 있으면 겨울밤이 길어. 들어와서 손 좀 녹여."),
                L("Spring! Time for mugwort rice cakes. Smell that?", "봄이네! 쑥떡 해 먹을 때야. 냄새 좋지?"),
                L("Too hot to light the steamer at noon. I work at dawn now.", "한낮엔 너무 더워서 시루를 못 올려. 새벽에 일해."),
                L("Autumn was his favorite. New rice, new rice cakes.", "가을을 제일 좋아했지. 햅쌀로 햇떡 찌는 맛에."),
            },
            eveningPosition = new Vector2(-6.7f, 0.75f),
            eveningPlace = L("the bench in front of the mill", "방앗간 앞 평상"),
            masilLines = new[]
            {
                L("Sit, sit. The night's long anyway. ...He used to sit right where you are.", "앉아, 앉아. 어차피 긴 밤인데. ...영감이 딱 자네 자리에 앉았었어."),
                L("Look at the stars. In the city you can't see them, can you?", "별 좀 봐. 도시에선 안 보이지?"),
                L("Did you eat dinner? Don't lie to me.", "저녁은 먹었어? 거짓말하지 말고."),
            },
            chapters = new[]
            {
                new ChapterDef
                {
                    kind = ChapterKind.Pumasi, spot = "steamer",
                    invite = L("Oh, perfect timing. I'm about to set rice cakes in the steamer, but these old arms aren't what they were. Would you lend me a hand?",
                               "아이고 마침 잘 왔네. 시루에 떡 안칠 건데, 이 늙은이 팔이 영 시원찮아. 좀 거들어 줄래?"),
                    hint = L("By day, help steam rice cakes at the mill (the steamer by the door)", "낮에 방앗간 문 옆 떡 시루 거들기"),
                    steps = new[] { L("You stoke the fire under the pot.", "솥 밑에 불을 지펴요."), L("You spread the rice flour in the steamer, layer by layer.", "시루에 쌀가루를 켜켜이 안쳐요."), L("Steam rises. You lift the lid together.", "김이 오르고, 둘이 같이 뚜껑을 열어요.") },
                    scene = new[]
                    {
                        L("Look at you, quick hands. Strange... someone doing what he used to do.", "손이 야무지네. 이상하다... 영감이 하던 걸 누가 해 주니."),
                        L("Here, take some rice cakes. And I'll show you how I fry carrot pancakes.", "자, 떡 가져가. 그리고 내 당근전 부치는 법도 알려 줄게."),
                        L("Pumasi gets paid back in work, you know. When your sauce jars need looking after, I'll come by.", "품앗이는 품으로 갚는 거여. 장독 돌볼 때 내가 가서 봐 줄게."),
                    },
                    rewardItems = Items("Rice Cake", 3), heart = 3f,
                    unlock = "recipe_carrot_cake", unlockText = L("New recipe: Carrot Pancake", "새 요리: 당근전"),
                    favor = "favor_jang", favorText = L("Grandma Boksun will help look after your sauce jars (deeper taste)", "복순 할머니가 장독을 같이 돌봐 줘요 (장맛이 더 깊어짐)"),
                },
                new ChapterDef
                {
                    kind = ChapterKind.Saecham, needItem = "Doenjang Stew",
                    invite = L("These days I can't bring myself to eat alone. If someone brought me a pot of doenjang stew, maybe...",
                               "요즘은 혼자 먹으려니 숟가락이 안 가. 누가 끓여 준 된장찌개라도 있으면 모를까..."),
                    hint = L("Bring her a doenjang stew for a work-break meal (saecham)", "된장찌개를 끓여 새참으로 가져가기"),
                    scene = new[]
                    {
                        L("You made this? With sauce you put down yourself? ...(She takes a spoonful and says nothing for a long while.)",
                          "이걸 자네가? 자네가 담근 장으로? ...(한 숟갈 뜨고는 한참 말이 없어요.)"),
                        L("First time since he passed. Sitting across from someone, eating.", "영감 가고 처음이네. 누구랑 마주 앉아서 밥 먹는 거."),
                        L("It's good. Truly.", "맛있다. 정말로."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    kind = ChapterKind.Masil,
                    invite = L("Come by in the evening, if you like. I sit out on the bench in front of the mill.", "저녁에 놀러 와. 나 방앗간 앞 평상에 나와 앉아 있어."),
                    hint = L("In the evening, visit her on the bench in front of the mill (masil)", "저녁에 방앗간 앞 평상으로 마실 가기"),
                    scene = new[]
                    {
                        L("He never said much. When he opened the mill before dawn, all he'd say was \"It's cold, sleep a bit more.\"",
                          "영감은 말이 없었어. 새벽에 방앗간 문 열면서 \"추운데 더 자\" 그 한 마디가 다였지."),
                        L("I wanted to hear that so badly. Every morning.", "그 말이 그렇게 듣고 싶더라. 아침마다."),
                        L("But since you started coming by... the evenings aren't so long.", "근데 자네가 오니께... 저녁이 덜 길어."),
                    },
                    rewardItems = Items("Carrot Pancake", 2), heart = 6f,
                },
                // ---- 봄 (F-1) ----
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Saecham, needItem = "Spring Greens",
                    invite = L("Spring greens season, and here I am with nothing on the table. He used to dig shepherd's purse on the back hill, and I'd season it...",
                               "봄나물 무쳐 먹을 때가 됐는데. 영감이 뒷산에서 냉이 캐 오면 내가 조물조물 무쳤지..."),
                    hint = L("Dig greens on the back hill, make Spring Greens, bring them as saecham", "뒷산 나물로 봄나물 무침을 만들어 새참으로 가져가기"),
                    scene = new[]
                    {
                        L("(She picks up her chopsticks, puts them down, picks them up again.)", "(할머니가 젓가락을 들었다 놓았다 해요.)"),
                        L("This is it. A little bitter. That's what spring tastes like.", "이 맛이여. 쌉싸름한 게, 봄 맛이지."),
                        L("Maybe I'll climb the back hill myself this year. Slowly.", "올해는 나도 뒷산 한번 올라가 볼까. 천천히."),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Masil,
                    invite = L("Come sit with me on the bench this evening. I've something to tell you about flowers.", "오늘 저녁엔 평상에 와. 꽃 얘기 하나 해 줄게."),
                    hint = L("In the evening, visit her on the bench in front of the mill (masil)", "저녁에 방앗간 앞 평상으로 마실 가기"),
                    scene = new[]
                    {
                        L("Every Samjitnal he'd come down the hill with an armful of azaleas. He'd use a few petals for the pancakes and give me all the rest.",
                          "삼짇날이면 영감이 진달래를 한 아름 꺾어 왔어. 화전에 꽃잎 몇 장 쓰고, 나머지는 다 나 주더라."),
                        L("\"Flowers aren't for eating, they're for looking at,\" he'd say. Silly man.", "\"꽃은 먹는 게 아니라 보는 거여.\" 그러더라고. 싱거운 양반."),
                        L("I didn't look at a single flower last year. This year I did. Thanks to you.", "작년엔 꽃 한 송이 안 봤어. 올해는 봤네. 자네 덕에."),
                    },
                    rewardItems = Items("Rice Flour", 2), heart = 5f,
                },
                // ---- 여름 (F-2b) ----
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Saecham, needItem = "Steamed Corn",
                    invite = L("Corn's in season, isn't it? Summers, he and I steamed a whole pot and called it dinner. A whole pot scares me now. I can't finish one alone.", "옥수수가 한창이지? 여름이면 영감이랑 한 솥 쪄서 저녁 대신 먹었어. 요즘은 한 솥이 겁나. 혼자 다 못 먹으니께."),
                    hint = L("Bring her Steamed Corn for a work-break meal (saecham)", "찐 옥수수를 새참으로 가져가기"),
                    scene = new[]
                    {
                        L("He ate it row by row, neat as a typewriter. I just bit in anywhere. He teased me about it our whole lives.", "영감은 한 줄씩 가지런히 먹었어. 나는 아무 데나 베어 먹고. 그걸로 평생을 놀렸지."),
                        L("(She tries one row, very neatly, all the way to the end.)", "(할머니가 한 줄을 아주 가지런히, 끝까지 먹어 봐요.)"),
                        L("...No. I can't eat like this. Too fussy. (She laughs, and bites in anywhere.)", "...에이, 이렇게는 못 먹겠다. 답답해서. (웃으면서 아무 데나 베어 물어요.)"),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Masil,
                    invite = L("It's too hot to stay in the room at night. I'll be out on the bench. I put out a second fan.", "밤에도 더워서 방에 못 있겠어. 평상에 나와 있을게. 부채 하나 더 갖다 놨어."),
                    hint = L("In the evening, visit her on the bench in front of the mill (masil)", "저녁에 방앗간 앞 평상으로 마실 가기"),
                    scene = new[]
                    {
                        L("To tell you the truth, I thought about putting the mill up for sale. How would I run those machines without him?", "실은 방앗간을 내놓을까 했어. 영감 없이 저 기계를 어떻게 돌리나 싶어서."),
                        L("But when it rains, everybody ducks in here and sits down. They're not even buying rice cakes.", "근데 비만 오면 다들 여기로 들어와 앉아. 떡 사러 오는 것도 아니면서."),
                        L("A village needs one place to come in out of the rain. ...I won't sell. Not this year, anyway.", "비 그을 데가 하나는 있어야지. ...안 내놓을란다. 올해는."),
                    },
                    rewardItems = Items("Rice Cake", 2), heart = 5f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Pumasi, spot = "orchard",
                    invite = L("Been up to Sunset Hill? He and I planted that orchard, one tree a year from the year I married in. He built a bench up there too. Help me look for it, by day? I'll take the hill slowly.", "노을 언덕에 올라가 봤어? 거기 과수원, 내가 시집온 해부터 영감이랑 한 그루씩 심은 거여. 영감이 짜 놓은 걸상도 하나 있을 텐디. 낮에 같이 좀 찾아볼래? 나는 천천히 올라갈게."),
                    hint = L("By day, find the old bench with her in the orchard on Sunset Hill", "낮에 노을 언덕 과수원에서 할머니와 걸상 찾기"),
                    steps = new[] { L("You pull the vines away. There's a wooden bench under there.", "덩굴을 걷어 내요. 밑에서 나무 걸상이 나와요."), L("One leg's gone. She wedges it with a stone, first try.", "다리 하나가 빠졌어요. 할머니가 돌을 괴어요. 한 번에 딱 맞아요."), L("You trim the branch in front. The whole village comes into view.", "앞을 가린 가지를 쳐요. 마을이 한눈에 들어와요.") },
                    scene = new[]
                    {
                        L("He made it exactly wide enough for two. This side's me. That side's him.", "둘이 앉으면 딱 맞게 짰어. 이쪽은 나, 저쪽은 영감."),
                        L("(She sits down on her side. After a while she pats the empty half with her palm.)", "(할머니가 한쪽에 앉아요. 잠시 있다가, 빈 옆자리를 손바닥으로 툭툭 쳐요.)"),
                        L("Sit. He didn't build it to stay empty.", "앉어. 비워 두라고 짠 게 아니여."),
                    },
                    rewardItems = Items("Persimmon", 2), heart = 4f, unlock = "orchard_bench",
                },
                new ChapterDef
                {
                    season = Season.Autumn, fromDay = 13, kind = ChapterKind.Pumasi, spot = "millwheel",
                    invite = L("The new rice is in from the paddy. See that green machine? It pulls rice cake. It hasn't run once since he went. I'm going to try it today. You just stand next to me.", "논에서 햅쌀이 들어왔어. 저 초록 기계 있잖어, 떡 뽑는 기계. 영감 가고는 한 번도 안 돌렸어. 오늘 한번 돌려 볼란다. 옆에만 있어 줘."),
                    hint = L("By day, run the rice-cake machine with her inside the mill", "낮에 방앗간 안에서 떡 뽑는 기계 같이 돌리기"),
                    steps = new[] { L("You pour in the soaked rice. She runs her hand once along the belt.", "불린 햅쌀을 부어요. 할머니가 벨트를 손으로 한 번 쓸어 봐요."), L("The switch goes up. Clunk. Clunk. ...Clunkclunkclunkclunk.", "스위치를 올려요. 덜컹. 덜컹. ...덜컹덜컹덜컹덜컹."), L("Steam, and then a long white rice cake that just keeps coming.", "김이 오르고, 하얀 가래떡이 끝도 없이 나와요.") },
                    scene = new[]
                    {
                        L("(The whole mill shakes. She has to shout over it.) He always cut the first piece and handed it to me! Never said a word! Never said it was hot, either! I burned my mouth EVERY TIME!", "(온 방앗간이 흔들려요. 할머니가 기계보다 크게 말해요.) 영감은 첫 가래를 잘라서 나한테 줬어! 말도 없이! 뜨겁다는 말도 안 해! 그래서 맨날 데었어!"),
                        L("(She cuts the first piece and holds it out to you.)", "(할머니가 첫 가래를 뚝 잘라 내밀어요.)"),
                        L("It's hot. Blow on it first.", "뜨거워. 불어서 먹어."),
                    },
                    rewardItems = Items("Rice Cake", 4), heart = 6f, unlock = "mill_running",
                },
            },
        });

        // ---------------- Mr. Dongsu: the hardware store with a forge out back (Market) ----------------
        All.Add(new VillagerDef
        {
            id = "theo",
            name = L("Mr. Dongsu", "동수 아저씨"),
            scene = "Market",
            position = new Vector2(-1.4f, 1.0f),
            intro = L("Hmph. The forge behind the store's been cold for a year. Nothing worth making anymore.", "흠. 가게 뒤 대장간 화덕이 식은 지 일 년이야. 만들 맛이 안 나."),
            grayIdle = new[] { L("Hmph.", "흠."), L("The hammer's heavier than it used to be.", "망치가 예전보다 무거워.") },
            colorIdle = new[] { L("Fire's roaring today. Feels good.", "오늘은 불이 잘 붙네. 좋다."),
                                L("Bring me good stone and I'll make you good tools.", "좋은 돌 가져오면 좋은 연장 만들어 주지."),
                                L("...Thanks. For before. Don't make it weird.", "...고맙다. 저번 일. 괜히 어색하게 굴지 말고.") },
            restored = L("Listen to that. The forge is singing again.", "들리나. 화덕이 다시 노래한다."),
            seasonLines = new[]
            {
                L("Cold hands, cold forge. Same every winter.", "손도 차고 화덕도 차고. 겨울마다 똑같아."),
                L("Snow's off the roof. Guess I'll fix the gutters.", "지붕 눈 다 녹았네. 홈통이나 고쳐야겠다."),
                L("Too hot at noon. I hammer at dawn now.", "한낮엔 못 해. 새벽에 두드린다."),
                L("Autumn's for sharp sickles. Fields need them before the frost.", "가을엔 낫을 벼려야지. 서리 오기 전에 다들 찾거든."),
            },
            eveningPosition = new Vector2(6.3f, 1.35f),
            eveningPlace = L("the plastic chairs outside the corner store", "행복슈퍼 앞 평상"),
            masilLines = new[]
            {
                L("Sit. ...Want a sip? It's just sikhye. Don't look at me like that.", "앉아. ...한 모금 할래? 식혜야. 그런 눈으로 보지 마."),
                L("Quiet night. I like it.", "조용한 밤이다. 좋네."),
                L("The forge is banked for the night. It'll still be warm in the morning.", "화덕 불은 재워 놨어. 아침까지 따뜻할 거야."),
            },
            chapters = new[]
            {
                new ChapterDef
                {
                    kind = ChapterKind.Pumasi, spot = "forge",
                    invite = L("I'm thinking of lighting the forge again... but there's no one to work the bellows. You know how? Doesn't matter. You just pump.",
                               "화덕에 불 좀 넣어 볼까 하는데... 풀무질할 사람이 없어. 할 줄 알아? 몰라도 돼. 밟기만 하면 돼."),
                    hint = L("By day, work the bellows at the forge by the hardware store", "낮에 철물점 앞 화덕 풀무질 거들기"),
                    steps = new[] { L("You pump the bellows. The coals glow.", "풀무를 밟아요. 숯이 빨갛게 살아나요."), L("Again. Sparks fly up.", "한 번 더. 불똥이 튀어 올라요."), L("The fire roars. Mr. Dongsu picks up his hammer.", "불이 활활. 동수 아저씨가 망치를 들어요.") },
                    scene = new[]
                    {
                        L("...Good fire. First in a year.", "...불 좋다. 일 년 만이야."),
                        L("Pumasi's got to be paid back. Give me your hoe. ...There, sharpened. The ground won't feel so heavy now.", "품앗이니까 갚아야지. 괭이 줘 봐. ...됐다, 벼려 놨다. 이제 땅이 덜 무거울 거야."),
                        L("And I'll show you how to make a copper watering can, while the fire's hot.", "불 뜨거울 때 구리 물뿌리개 만드는 법도 알려 주지."),
                    },
                    heart = 3f,
                    unlock = "recipe_copper_can", unlockText = L("New recipe: Copper Watering Can", "새 제작법: 구리 물뿌리개"),
                    favor = "favor_hoe", favorText = L("Your hoe is sharpened: tilling takes less energy", "괭이를 벼렸어요: 땅을 갈 때 기력이 덜 들어요"),
                },
                new ChapterDef
                {
                    kind = ChapterKind.Masil,
                    invite = L("...If you're not busy tonight, I sit outside the corner store. Not that I'm asking.", "...오늘 저녁에 할 일 없으면, 나 행복슈퍼 앞에 앉아 있어. 오라는 건 아니고."),
                    hint = L("In the evening, sit with him outside the corner store (masil)", "저녁에 행복슈퍼 앞 평상으로 마실 가기"),
                    scene = new[]
                    {
                        L("I've got a daughter. In Seoul. Does design, or something like that.", "딸이 하나 있어. 서울 가서 디자인인가 뭔가 해."),
                        L("We had a big fight. She asked what's the point of being a blacksmith these days. I said things too. Three years, no word.",
                          "대장장이 해서 뭐 하냐고, 한 번 크게 싸웠지. 나도 못된 소리 했고. 그 뒤로 연락이 없어. 삼 년째야."),
                        L("...You came from the city too. Is it a place where you hold on alone?", "...자네도 도시에서 왔지. 거긴, 혼자 버티는 데야?"),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    kind = ChapterKind.Letter,
                    invite = L("I tried to write her a letter. These hands are good with iron, not with words. ...Would you write it for me?",
                               "편지를 써 보려고 했는데. 이 손이 쇠는 잘 다뤄도 글은 영... 자네가 대신 좀 써 줄래?"),
                    hint = L("By day, help him write a letter to his daughter", "낮에 딸에게 보낼 편지 대신 써 드리기"),
                    scene = new[]
                    {
                        L("...So I just post this. That's it?", "...이걸 부치면 되는 거지. 그게 다지?"),
                        L("Thanks. Here, the first decent hoe I've made in a year. It's yours. Don't argue.", "고맙다. 자, 일 년 만에 제대로 만든 괭이다. 자네 거야. 말 말고 받아."),
                    },
                    rewardItems = Items("Fertile Hoe", 1), heart = 6f,
                },
                // ---- 봄 (F-1) ----
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Masil,
                    invite = L("Drop by the forge tonight. I... got something in the post.", "오늘 저녁에 가게 앞으로 와. 뭐가... 우편으로 왔어."),
                    hint = L("In the evening, visit him in front of the store (masil)", "저녁에 철물점 쪽으로 마실 가기"),
                    scene = new[]
                    {
                        L("A reply. From her. I've carried it in my pocket for three days.", "답장이야. 걔한테서. 사흘째 주머니에만 넣고 다녔어."),
                        L("(He hands it to you. It's one line long: \"Dad, me too.\")", "(아저씨가 편지를 내밀어요. 딱 한 줄: \"아빠, 나도.\")"),
                        L("...One line. A whole year, and one line. And it's the best thing anyone's sent me.", "...한 줄. 일 년 만에 한 줄. 근데 그게 내가 받아 본 것 중에 제일 좋다."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Pumasi, spot = "forge",
                    invite = L("Rice-planting's coming and half the village's sickles are blunt. Work the bellows for me again?", "모내기 철인데 동네 낫이 죄다 무뎌. 또 풀무 좀 밟아 줄래?"),
                    hint = L("By day, work the bellows at his forge (in front of the hardware store)", "낮에 철물점 앞 화덕에서 풀무질 거들기"),
                    steps = new[] { L("You pump the bellows. The coals go white.", "풀무를 밟아요. 숯이 하얗게 달아올라요."), L("He hammers a sickle edge. Sparks.", "아저씨가 낫 날을 두드려요. 불티가 튀어요."), L("You dip it together. Steam hisses up.", "같이 물에 담가요. 치익, 김이 올라요.") },
                    scene = new[]
                    {
                        L("Twelve sickles. Every house in the village. You know what they'll say? \"Dongsu's forge is going again.\"", "열두 자루. 마을 집집마다 하나씩. 다들 뭐라는 줄 알아? \"동수네 화덕이 다시 돈다.\""),
                        L("Here. Grocery money from the village. Half's yours.", "자, 동네에서 걷은 품삯. 반은 자네 몫이야."),
                    },
                    gold = 120, heart = 4f,
                },
                // ---- 여름 (F-2b) ----
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Pumasi, spot = "sluice",
                    invite = L("The reservoir's sluice is rusted shut. Water can't leave, so it sits, and it goes cloudy. Come down to the dam by day. One man can't turn that wheel.", "저수지 수문이 녹슬어서 안 돌아가. 물이 못 나가니 고이고, 고이니까 흐려지지. 낮에 둑으로 와. 혼자선 그 바퀴 못 돌려."),
                    hint = L("By day, help him turn the sluice wheel on the reservoir dam", "낮에 저수지 둑에서 수문 바퀴 돌리기 거들기"),
                    steps = new[] { L("You scrape off the rust and he works in the oil.", "녹을 긁어내면 아저씨가 기름을 먹여요."), L("You both hang off the wheel. It doesn't budge.", "둘이 바퀴에 매달려요. 꿈쩍도 안 해요."), L("Screeeech. Half a turn. Somewhere below, water starts to run.", "끼이이익. 반 바퀴. 저 아래에서 물 내려가는 소리가 나요.") },
                    scene = new[]
                    {
                        L("Hear that? The water's moving again.", "들리지. 물이 다시 간다."),
                        L("Nothing wrong with the water. It just had no way out.", "물이 나쁜 게 아니야. 나갈 데가 없었던 거지."),
                        L("...I'm talking about the sluice. Not people. The sluice.", "...수문 얘기다. 사람 얘기 아니고. 수문."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Masil,
                    invite = L("...My daughter phoned. Come by tonight. Not because I need someone to talk to.", "...딸이 전화했어. 저녁에 와. 말할 사람이 없어서 그런 건 아니고."),
                    hint = L("In the evening, sit with him outside the corner store (masil)", "저녁에 행복슈퍼 앞 평상으로 마실 가기"),
                    scene = new[]
                    {
                        L("Three minutes. Two of them were about the weather.", "삼 분 했어. 그중에 이 분은 날씨 얘기."),
                        L("She said she's \"thinking of coming\" for Chuseok. Thinking of. Is that a yes or a no?", "추석에 \"내려갈까 해\" 그러더라고. 간다는 거야, 안 간다는 거야?"),
                        L("...I'll clear out her room. Either way, it needed doing.", "...방은 치워 놔야지. 어느 쪽이든 치울 때 됐어."),
                    },
                    heart = 5f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Saecham,
                    invite = L("I was clearing out my daughter's room. Found a box. ...Let's look at it over some food. It's not a thing to open on an empty stomach.", "딸 방 치우다가 상자가 하나 나왔어. ...뭐 좀 먹으면서 보자. 빈속에 열어 볼 건 아니야."),
                    hint = L("Bring him something to eat (any food)", "동수 아저씨에게 새참 가져다주기 (아무 음식)"),
                    scene = new[]
                    {
                        L("(It's full of sketchbooks. The forge, page after page. Every flame has a little music note on it.)", "(스케치북이 가득해요. 장마다 화덕이에요. 불꽃마다 작은 음표가 달려 있어요.)"),
                        L("She was eight. I didn't know she drew these. I was busy hammering.", "여덟 살 때 거네. 이런 걸 그리는 줄도 몰랐어. 쇠 두드리느라."),
                        L("\"What's design?\" I kept asking. ...This is. It started right here.", "디자인이 뭐냐고 내가 맨날 그랬는데. ...이거네. 여기서 시작한 거였어."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, fromDay = 9, kind = ChapterKind.Pumasi, spot = "forge", guests = new[] { "daughter" },
                    invite = L("...She's here again. Says it's the weekend. Come work the bellows by day. It gets quiet with just the two of us.", "...걔가 또 왔어. 주말이래. 낮에 풀무 좀 봐 줘. 둘만 있으면 조용해서 그래."),
                    hint = L("By day, sit at the forge with Mr. Dongsu and his daughter", "낮에 철물점 앞 화덕에서 동수 아저씨, 따님과 함께 있기"),
                    steps = new[] { L("She gets to the bellows before you do. He pretends not to see.", "딸이 먼저 풀무에 발을 올려요. 아저씨는 못 본 척해요."), L("He lays the iron in. Nobody talks. All three of you look at the fire.", "아저씨가 쇠를 올려요. 아무도 말이 없어요. 셋 다 불만 봐요."), L("Clang. Clang. Clang. Her foot keeps the time.", "땡. 땡. 땡. 딸의 발이 박자를 맞춰요.") },
                    scene = new[]
                    {
                        L("(A long time later, she says it.) \"Dad. It still sings.\"", "(한참 뒤에 딸이 말해요.) \"아빠. 아직 노래하네.\""),
                        L("...Mm. So it does.", "...음. 그러네."),
                        L("(That's all. They sit and watch the fire in exactly the same pose, right down to the hands on their knees.)", "(그게 다예요. 둘이 똑같은 자세로 불을 봐요. 무릎에 얹은 손까지 똑같아요.)"),
                        L("(There's a new sign outside the store. She painted it. He has already wiped it three times.)", "(가게 앞에 새 간판이 섰어요. 딸이 그린 거예요. 아저씨는 벌써 세 번이나 닦았어요.)"),
                    },
                    heart = 6f, unlock = "forge_sign",
                },
            },
        });

        // ---------------- Mina: the neighbour's kid (Farm, by the stream) ----------------
        All.Add(new VillagerDef
        {
            id = "mina",
            name = L("Mina", "미나"),
            scene = "Farm",
            position = new Vector2(5.0f, -2.4f),
            intro = L("...Hi. Grandma says not to talk to strangers. Everything here is boring. Everything's gray.", "...안녕. 할머니가 모르는 사람이랑 말하지 말랬어. 여긴 다 심심해. 다 회색이야."),
            grayIdle = new[] { L("The stream is boring. The fish are boring.", "개울도 심심하고 물고기도 심심해."),
                               L("Grandpa just sleeps all day now.", "할아버지는 요즘 하루 종일 주무셔.") },
            colorIdle = new[] { L("Did you catch anything big? Show me!", "큰 거 잡았어? 보여 줘!"),
                                L("Grandpa smiled today! A real smile!", "할아버지가 오늘 웃었어! 진짜로!"),
                                L("When I grow up I'm gonna have a farm like yours.", "나도 크면 이런 밭 가꿀 거야.") },
            restored = L("Everything looks so bright now! Is this what you see all the time?", "이제 다 반짝반짝해! 어른들은 맨날 이렇게 보여?"),
            seasonLines = new[]
            {
                L("The stream froze! ...It's still boring though.", "개울이 얼었어! ...그래도 심심해."),
                L("Look, the frogs are back! Spring is the best!", "봐, 개구리 돌아왔다! 봄이 최고야!"),
                L("Summer means fishing every day! Grandpa says so!", "여름엔 맨날 낚시야! 할아버지가 그랬어!"),
                L("The leaves are crunchy! Listen! *crunch crunch*", "낙엽이 바삭바삭해! 들어 봐! 바삭바삭"),
            },
            eveningPosition = new Vector2(-2.35f, -1.65f),
            eveningPlace = L("the bench in your yard", "우리 마당 평상"),
            masilLines = new[]
            {
                L("Grandma's snoring already. Hehe.", "할머니 벌써 코 골아. 헤헤."),
                L("Do you think the fish sleep under the ice?", "물고기도 얼음 밑에서 자?"),
                L("When I grow up I'll live in the city. ...Or maybe not.", "나 크면 도시 가서 살 거야. ...아닌가."),
            },
            chapters = new[]
            {
                new ChapterDef
                {
                    kind = ChapterKind.Fish,
                    invite = L("Grandpa's got an old fishing rod. Wanna fish together? Alone is boring. Stand close to the stream and press E. Catch one and show me!",
                               "할아버지 옛날 낚싯대 있는데, 같이 낚시할래? 혼자 하면 심심해. 개울 가까이 서서 E 눌러. 한 마리 잡으면 나 보여 줘!"),
                    hint = L("Catch a fish in the stream with Mina's rod", "미나의 낚싯대로 개울에서 한 마리 낚기"),
                    scene = new[]
                    {
                        L("Woah! You really caught one! Next time I'll catch a bigger one.", "우와! 진짜 잡았다! 다음엔 내가 더 큰 거 잡을 거야."),
                        L("Here, I found these seeds in Grandpa's shed. Plant them in spring!", "자, 할아버지 창고에서 찾은 씨앗. 봄에 심어!"),
                    },
                    rewardItems = Items("Strawberry Seed", 3), heart = 2f,
                    unlock = "fishing", unlockText = L("Fishing! New recipe: Grilled Fish", "낚시를 할 수 있어요! 새 요리: 생선구이"),
                },
                new ChapterDef
                {
                    kind = ChapterKind.Pumasi, spot = "sled",
                    invite = L("The stream froze! Grandpa made me a sled, but there's no one to push me... Push me? Please?",
                               "개울 얼었어! 할아버지가 썰매 만들어 줬는데, 밀어 줄 사람이 없어... 밀어 줄래? 응?"),
                    hint = L("Push Mina's sled on the frozen stream", "얼어붙은 개울에서 미나 썰매 밀어 주기"),
                    steps = new[] { L("You give the sled a push. Mina squeals.", "썰매를 쭉 밀어요. 미나가 꺅 소리를 질러요."), L("Faster! She digs in with her ice picks.", "더 빨리! 미나가 꼬챙이로 얼음을 찍어요."), L("One last long glide down the stream.", "마지막으로 개울 끝까지 쭈욱.") },
                    scene = new[]
                    {
                        L("One more! ...No, you're tired, right? Hehe.", "한 번 더! ...아니다, 힘들지? 헤헤."),
                        L("To say thanks, I'll water your field in the mornings sometimes. Secretly.", "고마우니까 내가 아침에 가끔 밭에 물 줄게. 몰래."),
                    },
                    heart = 3f,
                    favor = "favor_water", favorText = L("Mina will sometimes water your crops in the morning", "미나가 가끔 아침에 밭에 물을 줘요"),
                },
                new ChapterDef
                {
                    kind = ChapterKind.Masil,
                    invite = L("Grandma goes to sleep at nine. ...Can I come sit on your bench in the evening?", "할머니는 아홉 시면 주무셔. ...저녁에 너네 마당 평상에 가 있어도 돼?"),
                    hint = L("In the evening, wait for Mina on the bench in your yard", "저녁에 마당 평상에서 미나 기다리기"),
                    scene = new[]
                    {
                        L("I snuck out. Grandma doesn't know.", "몰래 나왔어. 할머니는 몰라."),
                        L("Mom and Dad work in the city. They said they'd come for New Year. They said that last year too.", "엄마 아빠는 도시에서 일해. 설에 온대. 작년에도 그랬는데 못 왔어."),
                        L("You came from the city too. Why is everyone there so busy?", "너도 도시에서 왔잖아. 도시 사람들은 왜 다 바빠?"),
                        L("...Anyway. Now I've got somewhere to go in the evening.", "...그래도 이제 저녁에 갈 데가 생겼다."),
                    },
                    rewardItems = Items("Sunflower Seed", 5), heart = 6f,
                    unlock = "shop_sunflower", unlockText = L("Sunflower Seeds are now sold at the market", "이제 장터에서 해바라기 씨앗을 팔아요"),
                },
                // ---- 봄 (F-1) ----
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Masil,
                    invite = L("...Can I talk to you tonight? On the bench in your yard.", "...오늘 저녁에 얘기해도 돼? 너네 마당 평상에서."),
                    hint = L("In the evening, sit with Mina on the bench in your yard (masil)", "저녁에 마당 평상에서 미나와 마실"),
                    scene = new[]
                    {
                        L("School starts again. New class. The kids from town call me \"the country girl.\"", "개학이야. 새 반. 읍내 애들이 나보고 \"시골 애\"래."),
                        L("You're from the city. Were city kids nicer?", "언니는 도시 사람이잖아. 도시 애들은 더 착했어?"),
                        L("...Not really? Huh. Okay. Then I'll just be the country girl who knows where the fish are.", "...별로였어? 흠. 그럼 그냥 물고기 어디 있는지 아는 시골 애 할래."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Acorn,
                    invite = L("Grandpa says there used to be a big oak on the back hill, where he played as a kid. It got cut down. Let's plant one! I saved acorns all winter.",
                               "할아버지가 그러는데 뒷산에 큰 참나무가 있었대. 어릴 때 거기서 놀았대. 베어 버렸대. 우리가 심자! 겨울 내내 도토리 모았어."),
                    hint = L("Plant an acorn with Mina in a clearing on the back hill", "뒷산 빈터에 미나와 도토리 심기"),
                    scene = new[]
                    {
                        L("(Mina pats the earth down with both hands, very seriously.)", "(미나가 두 손으로 흙을 아주 진지하게 토닥여요.)"),
                        L("Grandpa will be so old by the time it's big. And I'll be... a grown-up. Weird.", "이게 크면 할아버지는 엄청 늙었겠다. 나는... 어른이고. 이상해."),
                        L("I'm going to tell him tonight. He'll pretend not to cry.", "오늘 밤에 할아버지한테 말할 거야. 안 우는 척하겠지."),
                    },
                    rewardItems = Items("Acorn", 2), heart = 5f,
                },
                // ---- 여름 (F-2b) ----
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Release,
                    invite = L("Grandpa says you used to see the bottom of the reservoir! If lots of fish live there it gets clear again. Let's catch one and let it go together, okay?", "할아버지가 그러는데 옛날엔 저수지 바닥이 다 보였대! 물고기가 많이 살면 다시 맑아진대. 한 마리 잡아서 같이 놓아주자, 응?"),
                    hint = L("Catch a fish, then by day let it go with Mina at the stone steps on the reservoir's west side", "물고기를 낚아, 낮에 저수지 서쪽 돌계단에서 미나와 놓아주기"),
                    scene = new[]
                    {
                        L("Bye! Don't pretend you don't know me next time!", "잘 가! 다음에 나 만나면 모른 척하기 없기!"),
                        L("(Mina squats at the edge and watches until the last ripple is gone.)", "(미나가 물가에 쪼그려 앉아, 물결이 다 없어질 때까지 봐요.)"),
                        L("Letting go is more fun than catching. Weird, right? Don't tell Grandpa.", "잡는 것보다 놓아주는 게 더 재밌어. 이상하지? 할아버지한테는 비밀이야."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Masil,
                    invite = L("Mom and Dad came. And went. ...I'll be on your bench tonight.", "엄마 아빠 왔다 갔어. ...저녁에 평상에 가 있을게."),
                    hint = L("In the evening, sit with Mina on the bench in your yard (masil)", "저녁에 마당 평상에서 미나와 마실"),
                    scene = new[]
                    {
                        L("It was their summer holiday. They stayed two nights. Mom measured how tall I am and marked it on the door.", "여름휴가래. 두 밤 자고 갔어. 엄마가 내 키 재 줬어. 문에다 표시도 하고."),
                        L("I waved until I couldn't see the car. I didn't cry.", "차가 안 보일 때까지 손 흔들었어. 안 울었어."),
                        L("...I cried a little. But I've got someone I can tell now, so it's fine.", "...조금 울었어. 근데 이제 말할 사람 있으니까 괜찮아."),
                    },
                    heart = 5f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Pumasi, spot = "sprout",
                    invite = L("My acorn sprouted! I planted another one in spring, all by myself. It was a secret! But it's getting cold. We have to give it a blanket! It's by the big tree on the back hill!", "내 도토리에서 싹 났어! 봄에 나 혼자 하나 더 심었거든. 비밀이었어! 근데 이제 추워지잖아. 이불 덮어 줘야 돼! 뒷산 큰 나무 옆이야!"),
                    hint = L("By day, tuck in Mina's oak sprout by the big tree on the back hill", "낮에 뒷산 큰 나무 옆에서 미나의 싹에 이불 덮어 주기"),
                    steps = new[] { L("You gather leaves by the armful. Mina only takes the prettiest ones.", "낙엽을 한 아름 모아요. 미나는 제일 예쁜 것만 골라요."), L("You heap them round the sprout, soft and deep. The two leaves stay out.", "싹 둘레에 폭신하게 깔아요. 잎 두 장은 밖으로 빼 줘요."), L("Mina puts her ear to the ground. \"It's asleep.\"", "미나가 땅에 귀를 대요. \"잔대.\"") },
                    scene = new[]
                    {
                        L("Will it be okay by itself all winter? ...It says yes. It says the roots don't take a break.", "겨울 동안 혼자 있어도 괜찮을까? ...괜찮대. 뿌리는 안 쉬고 있대."),
                        L("Mom said something like that. \"Even when you can't see us, we're busy loving you down there.\" I thought she was being weird.", "엄마도 그랬어. 안 보여도 밑에서 다 하고 있는 거라고. 그땐 뭔 소린가 했어."),
                        L("...I get it now. A little.", "...이제 알 것 같아. 조금."),
                    },
                    rewardItems = Items("Acorn", 1), heart = 3f, unlock = "mina_sprout",
                },
                new ChapterDef
                {
                    season = Season.Autumn, fromDay = 9, kind = ChapterKind.Pumasi, spot = "sendoff", guests = new[] { "minamom", "minadad" },
                    invite = L("Mom and Dad came AGAIN! And it's not even a holiday! ...But they're going on the bus today. Will you be at the stop with me?", "엄마 아빠 또 왔다! 명절도 아닌데! ...근데 오늘 버스로 가. 정류장에 같이 있어 줄래?"),
                    hint = L("By day, see Mina's parents off with her at the bus stop", "낮에 버스 정류장에서 미나와 부모님 배웅하기"),
                    steps = new[] { L("You take a bag. It's heavier than when they came, full of persimmons and rice cake.", "가방을 들어 줘요. 감이랑 떡이 가득해서 올 때보다 무거워요."), L("Mina ties her mom's scarf again. A little crooked.", "미나가 엄마 목도리를 다시 매 줘요. 조금 삐뚤어요."), L("The bus pulls in. Mina waves. Then she runs back for one more hug.", "버스가 와요. 미나가 손을 흔들어요. 그러다 뛰어가서 한 번 더 안아요.") },
                    scene = new[]
                    {
                        L("(The bus goes round the bend. This time Mina doesn't hold it in. She cries out loud, for a good long while.)", "(버스가 모퉁이를 돌아요. 미나는 이번엔 참지 않아요. 엉엉, 한참을 울어요.)"),
                        L("...Okay. Done. Last time I pretended I didn't cry. That was way harder.", "...다 울었다. 지난번엔 안 운 척했잖아. 그게 더 힘들었어."),
                        L("They're coming next month too! I drew a circle on the calendar. Then Mom drew one. Then Dad did!", "다음 달에도 온대! 달력에 내가 동그라미 쳤어. 엄마도 하나 쳤어. 아빠도!"),
                    },
                    heart = 6f,
                },
            },
        });

        // ---------------- Village Head Park: the loudspeaker, the village hall (Market) ----------------
        All.Add(new VillagerDef
        {
            id = "mayor",
            name = L("Village Head Park", "박 이장님"),
            scene = "Market",
            position = new Vector2(-3.9f, 0.9f),
            eveningPosition = new Vector2(5.55f, -3.05f),
            eveningPlace = L("the bench outside the village hall", "마을회관 앞 의자"),
            intro = L("Well now, you must be the one who moved into the empty house! I'm Park, the village head. Not many young folks left around here... it's good to see a new face. I make the announcements every morning on that loudspeaker.",
                      "아이고, 빈집에 새로 이사 온 양반이구먼! 나는 이 마을 이장 박가요. 여기 젊은 사람이 별로 없어... 새 얼굴 보니 좋네. 아침마다 저 확성기로 방송하니께, 귀 좀 기울여 줘요잉."),
            grayIdle = new[] { L("Eating well? You look thin. City folks always do.", "밥은 잘 챙겨 먹고? 얼굴이 반쪽이네. 도시 사람들은 다 그래."),
                               L("If you hear the loudspeaker crackle, that's me. Don't laugh at my voice.", "확성기 지지직 하면 나여. 목소리 갖고 웃지 말고.") },
            colorIdle = new[] { L("This village used to be full of children. Now it's quiet... but you're here now.", "이 마을에도 애들이 바글바글했는디. 지금은 조용하지... 그래도 이제 자네가 있으니께."),
                                L("Need a hand with anything? One announcement and the whole village comes running.", "일손 필요하면 말혀. 방송 한 번이면 온 마을이 달려와.") },
            restored = L("Ha! Look at that, the village has color in it again.", "허허! 보소, 마을에 다시 색이 도네."),
            seasonLines = new[]
            {
                L("Winter's when we make meju for the sauces. Grandma Boksun knows how.", "겨울엔 메주를 쑤는 거여. 복순 할매가 잘 알지."),
                L("Spring! Time to open the sauce jars and let the sun in.", "봄이여! 장독 뚜껑 열고 볕 좀 쬐어 줘야지."),
                L("Hot, isn't it? Come sit in the pavilion when it gets too much.", "덥지? 너무 더우면 정자에 와서 앉아 있어."),
                L("Autumn's busy. Kimchi-making day is coming, everyone will need a hand.", "가을은 바빠. 곧 김장날인디, 다들 일손이 필요할 거여."),
            },
            masilLines = new[]
            {
                L("The hall's warm tonight, thanks to you. The old folks are playing hwatu inside.", "자네 덕에 회관이 뜨끈혀. 안에서 어르신들 화투 치시네."),
                L("Count the lit windows with me. ...One more than last year.", "불 켜진 집 같이 세 봐. ...작년보다 하나 늘었어."),
            },
            chapters = new[]
            {
                new ChapterDef
                {
                    kind = ChapterKind.Pumasi, spot = "briquettes",
                    invite = L("The old folks at the village hall need coal briquettes in for the winter, but my back, I tell you...",
                               "마을회관 어르신들 겨울 나시려면 연탄을 들여놔야 하는디, 내 허리가 말이여..."),
                    hint = L("By day, carry coal briquettes into the village hall", "낮에 마을회관 연탄 나르기"),
                    steps = new[] { L("You carry a stack of briquettes inside. Your hands go black.", "연탄을 한 줄 날라요. 손이 새까매져요."), L("Another stack. An old man inside says thank you.", "또 한 줄. 안에 계신 할아버지가 고맙다고 해요."), L("The last one. The hall's stove is lit.", "마지막 줄. 회관 난로에 불이 들어가요.") },
                    scene = new[]
                    {
                        L("Ah, that's a relief. Young hands are something else.", "아이고 시원하다. 젊은 사람 손이 이렇게 좋아."),
                        L("Pumasi gets paid back. When you need hands, one announcement and the whole village will come.", "품앗이는 갚아야제. 나중에 자네 일손 필요하면, 방송 한 번이면 다들 올 거여."),
                    },
                    heart = 3f,
                    favor = "favor_hands", favorText = L("The village head will call the neighbors when you need a hand", "이장님이 일손이 필요할 때 이웃을 불러 줘요"),
                },
                new ChapterDef
                {
                    kind = ChapterKind.Saecham,
                    invite = L("After the broadcast my throat's all scratchy. Came out without breakfast again...", "방송 끝나면 목이 칼칼혀. 아침도 못 먹고 나왔네..."),
                    hint = L("Bring the village head something to eat (any food)", "이장님께 새참 가져다드리기 (아무 음식)"),
                    scene = new[]
                    {
                        L("Well I'll be. When did someone last bring me food?", "아따, 이게 얼마 만에 남이 챙겨 준 밥이여."),
                        L("Being village head, everyone asks me to do something for them. Nobody asks if I've eaten.", "이장 일 하면 다들 나한테 뭐 해 달라고만 하제. 나 밥 먹었냐 묻는 사람은 없어."),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    kind = ChapterKind.Masil,
                    invite = L("I sit out by the village hall of an evening. Come keep an old man company.", "저녁엔 회관 앞에 나와 앉아 있어. 늙은이 말동무나 해 줘."),
                    hint = L("In the evening, visit him outside the village hall (masil)", "저녁에 마을회관 앞으로 마실 가기"),
                    scene = new[]
                    {
                        L("Fifteen years I've been village head. In that time, twelve houses went empty.", "내가 이장 맡은 지 십오 년이여. 그새 빈집이 열두 채가 됐어."),
                        L("The school closed too. Some nights I can't sleep, wondering if the village will just... disappear.", "학교도 닫았고. 이러다 마을이 없어지면 어쩌나, 밤에 잠이 안 와."),
                        L("But you came. A light came on in an empty house... you don't know how good that felt.", "근데 자네가 왔잖여. 빈집에 불이 켜지니께... 그게 그렇게 좋더라고."),
                    },
                    heart = 6f,
                },
                // ---- 봄 (F-1) ----
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Saecham,
                    invite = L("Rice planting's coming and I'm counting hands. Twelve houses empty... I can't even eat for worrying.", "모내기가 코앞인디 일손을 세어 보면... 빈집이 열두 채라. 걱정에 밥이 안 넘어가."),
                    hint = L("Bring the village head something to eat (any food)", "이장님께 새참 가져다드리기 (아무 음식)"),
                    scene = new[]
                    {
                        L("You're a stubborn one, feeding me again. ...It does help.", "또 밥을 챙겨 오네. 고집도 세지. ...그래도 힘이 나."),
                        L("You'll come to the planting? Good. With you that's one more pair of hands than last year.", "모내기 나올 거지? 됐다. 그럼 작년보다 손이 하나 는 거여."),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Masil,
                    invite = L("Sit with me by the hall stove tonight. I'm practicing tomorrow's announcement.", "오늘 저녁엔 회관 난롯가로 와. 내일 방송 연습 좀 하게."),
                    hint = L("In the evening, visit him by the village hall stove (masil)", "저녁에 마을회관 난롯가로 마실 가기"),
                    scene = new[]
                    {
                        L("\"Attention, residents...\" Ha. Fifteen years and I still rehearse.", "\"마을 주민 여러분께 알려 드립니다...\" 허허. 십오 년째 연습혀."),
                        L("The year the school closed I almost quit. Who was I making announcements for?", "학교 닫던 해엔 그만둘라 했어. 누구 들으라고 방송을 하나 싶어서."),
                        L("Now I know: for whoever's listening. Even one person. Even you.", "이제는 알어. 듣는 사람 있으면 하는 거여. 한 사람이라도. 자네라도."),
                    },
                    heart = 5f,
                },
                // ---- 여름 (F-2b) ----
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Pumasi, spot = "weeds",
                    invite = L("The weeds on the old school road are up to my waist. Nobody goes there, but I can't stand to watch a road disappear. Lend me a sickle arm?", "분교 가는 길에 풀이 허리까지 왔어. 갈 사람도 없는디, 길이 없어지는 건 또 못 보겠어. 낫질 좀 거들어 줄 텨?"),
                    hint = L("By day, help him cut the weeds on the old school road (east end of the village)", "낮에 마을 동쪽 끝 분교 길에서 풀베기 거들기"),
                    steps = new[] { L("You cut into the weeds. Grasshoppers go everywhere.", "낫으로 풀을 베어요. 메뚜기가 사방으로 튀어요."), L("He gathers what you cut into neat bundles.", "이장님이 벤 풀을 가지런히 묶어요."), L("The road comes out from under the grass, chalk lines and all.", "풀 밑에서 길이 나와요. 바닥에 그린 금까지 그대로.") },
                    scene = new[]
                    {
                        L("Well, look at that. Hopscotch. Who drew this... My youngest was the last one to graduate, you know.", "허허, 사방치기네. 이걸 누가 그렸더라... 우리 막내가 마지막 졸업생이여."),
                        L("A road disappears when nobody walks it. So come and walk it sometimes. Even with no errand.", "길은 안 다니면 없어져. 그러니께 가끔 와서 걸어 줘. 볼일 없어도."),
                    },
                    heart = 3f, unlock = "school_path",
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Masil,
                    invite = L("Found something in the hall's storeroom. Come by this evening and I'll show you.", "회관 창고에서 뭘 하나 찾았어. 저녁에 와 봐. 보여 줄게."),
                    hint = L("In the evening, visit him inside the village hall (masil)", "저녁에 마을회관으로 마실 가기"),
                    scene = new[]
                    {
                        L("The school bell. I took it down the day they closed. Couldn't let the scrap man have it.", "분교 종이여. 문 닫던 날 내가 떼어다 놨어. 고물상에 못 넘기겠더라고."),
                        L("Ever seen a graduation with one graduate? The whole village came. We clapped so hard the boy cried.", "졸업생이 한 명인 졸업식 본 적 있나? 온 동네가 다 왔어. 박수를 어찌나 쳤는지 애가 울었지."),
                        L("(He rings it, very softly. Every head in the hall turns.)", "(이장님이 종을 아주 살짝 울려요. 회관에 있던 어르신들이 다 돌아봐요.)"),
                    },
                    heart = 5f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Saecham,
                    invite = L("That bell, now. I've been walking round the hall thinking where to hang it, and I've gone and missed my meal. The school's closed, and the hall's too small.", "그 종 말이여. 어디다 걸까 하고 종일 돌아다니다 밥때를 놓쳤네. 학교는 닫았고, 회관은 좁고."),
                    hint = L("Bring him something to eat (any food)", "이장님께 새참 가져다드리기 (아무 음식)"),
                    scene = new[]
                    {
                        L("Here I was thinking about where to hang it. I never once thought about who'd hear it.", "여태 어디 걸지만 생각했네. 누가 들을지는 생각을 안 했어."),
                        L("When that bell rang, folks in the paddies used to straighten their backs. It was the children's bell, but the grown-ups waited for it more.", "옛날엔 저 종이 울리면 논에서들 허리를 폈어. 애들 끝나는 종인디, 어른들이 더 기다렸지."),
                        L("That's it. Out by the fields, where everybody can hear.", "그려. 들 옆에 걸자. 다 들리게."),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Pumasi, spot = "schoolbell",
                    invite = L("I've put up posts by the turn to the old school. Hanging the bell, though, that I can't do alone. Come and hold it for me by day.", "분교 들어가는 길목에 기둥을 세워 놨어. 종 다는 건 혼자 못 혀. 낮에 와서 좀 잡아 줘."),
                    hint = L("By day, help him hang the school bell (east end of the village)", "낮에 마을 동쪽 분교 길목에서 종 다는 것 거들기"),
                    steps = new[] { L("You lift it together. It's much heavier than it looks.", "둘이 종을 들어 올려요. 보기보다 훨씬 무거워요."), L("He hooks it on, ties the rope, and tugs it twice to be sure.", "이장님이 고리를 걸고 줄을 매요. 두 번 당겨 봐요."), L("You rub off the dust. There are small letters: \"Branch School, 1958\".", "먼지를 닦으니 작은 글씨가 나와요. '분교, 1958년'.") },
                    scene = new[]
                    {
                        L("Go on, ring it. You first. ...Harder. It won't break.", "쳐 봐. 자네가 먼저. ...더 세게. 안 깨져."),
                        L("(Daeng... daeng... It carries to the far end of the fields. One by one, people straighten up and look this way. Somebody waves.)", "(댕- 댕- 들판 끝까지 소리가 가요. 허리를 숙이고 있던 사람들이 하나둘 일어나 이쪽을 봐요. 누가 손을 흔들어요.)"),
                        L("The day we took it down, I thought it was the bell for \"it's over\". It wasn't. It was the bell for \"take a rest\".", "떼던 날엔 이게 끝나는 종인 줄 알았어. 아니었네. 쉬라는 종이었어."),
                    },
                    heart = 6f, unlock = "bell_up",
                },
            },
        });

        // ---------------- Mrs. Myeongsuk: Happy Mart, the corner store (Market) (F-1) ----------------
        All.Add(new VillagerDef
        {
            id = "myeong",
            name = L("Mrs. Myeongsuk", "명숙 아주머니"),
            scene = "Market",
            position = new Vector2(7.5f, 3.0f),                // the store counter (InteriorRooms.DayPosition moves her inside)
            eveningPosition = new Vector2(8.7f, 1.15f),         // the blue plastic chair in front of the store
            eveningPlace = L("the plastic chairs in front of Happy Mart", "행복슈퍼 앞 플라스틱 의자"),
            intro = L("Welcome! ...Oh, you're the one in the empty house. I'm Myeongsuk, I run Happy Mart. Need anything, I've probably got it. Except company.",
                      "어서 와요! ...아, 빈집에 온 사람이구나. 행복슈퍼 명숙이에요. 필요한 건 웬만하면 다 있어요. 말동무만 빼고."),
            grayIdle = new[] { L("Same shelves, same faces. Well. Fewer faces.", "늘 그 선반, 늘 그 얼굴. 뭐... 얼굴은 줄었지."),
                               L("My son's in Seoul. University. He's busy.", "우리 아들은 서울 있어요. 대학. 바쁘대.") },
            colorIdle = new[] { L("Ice cream's half price for you. Don't tell the village head.", "아이스크림은 반값이에요. 이장님한텐 비밀."),
                                L("He called yesterday! Talked for twenty minutes. Twenty!", "어제 아들이 전화했어요! 이십 분이나. 이십 분!") },
            restored = L("Ha. The shelves look brighter. Or maybe it's me.", "하. 선반이 환해 보이네. 아니면 내가 환해졌나."),
            seasonLines = new[]
            {
                L("Briquettes and instant noodles, that's winter in this village.", "이 동네 겨울은 연탄이랑 라면이에요."),
                L("Seedlings are in! Peppers this year? Plant them by May.", "모종 들어왔어요! 올해 고추 심어요? 오월 전에 심어야 해."),
                L("Watermelons in the cooler. The kids come for the ice cream.", "수박은 냉장고에. 애들은 아이스크림 사러 오고."),
                L("Kimchi season. Salt's selling like crazy.", "김장철이라 소금이 불티나요."),
            },
            masilLines = new[]
            {
                L("Sit, sit. The store can watch itself for an hour.", "앉아요, 앉아. 가게는 한 시간쯤 혼자 있어도 돼."),
                L("The street light hums. I like that sound.", "가로등이 웅웅거리죠. 난 그 소리가 좋아."),
            },
            chapters = new[]
            {
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Saecham, needItem = "Homemade Barley Tea",
                    invite = L("I sell barley tea all day and never drink any. The bottled stuff... it's not the same as boiled at home.",
                               "하루 종일 보리차를 파는데 정작 난 못 마셔. 병에 든 건... 집에서 끓인 거랑 달라."),
                    hint = L("Boil barley tea at your agungi and bring her a bottle", "아궁이에서 보리차를 끓여 한 병 가져다드리기"),
                    scene = new[]
                    {
                        L("Oh. It's still a little warm. You brought it in this old glass bottle and everything.", "어머. 아직 미지근하네. 옛날 유리병에 담아 오고."),
                        L("My mother kept barley tea in a bottle exactly like this. In the fridge door.", "우리 엄마가 꼭 이런 병에 보리차를 담아 냉장고 문짝에 뒀었어."),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    season = Season.Spring, kind = ChapterKind.Masil,
                    invite = L("Come sit out front tonight, if you're not busy. I close up at eight.", "바쁘지 않으면 오늘 저녁에 가게 앞에 앉아요. 여덟 시에 문 닫아."),
                    hint = L("In the evening, sit with her on the plastic chairs in front of Happy Mart (masil)", "저녁에 행복슈퍼 앞 플라스틱 의자로 마실 가기"),
                    scene = new[]
                    {
                        L("I called my son today. He didn't pick up. He's busy, of course.", "오늘 아들한테 전화했는데 안 받더라. 바쁘겠지, 당연히."),
                        L("You know what? I'm busy too. I just pretend I'm not, so he doesn't feel bad.", "근데 있잖아. 나도 바빠. 그냥 안 바쁜 척하는 거야. 걔 미안해할까 봐."),
                        L("...I'll text him instead. \"Eat well.\" That's what moms say when they mean everything else.", "...문자나 보내야지. \"밥 잘 챙겨 먹어.\" 엄마들은 다른 말 대신 그렇게 해."),
                    },
                    rewardItems = Items("Barley Tea", 3), heart = 5f,
                },
                // ---- 여름 (F-2b) ----
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Pumasi, spot = "freezer",
                    invite = L("See that freezer outside the stationery shop? Its owner asked me to look after it when she went to the hospital. That was two years ago. Help me clean it? Let's see if it runs.", "문구점 앞에 냉동고 있잖아요. 문구점 언니가 병원 가면서 나한테 봐 달라고 했는데, 벌써 이태째 못 봤네. 같이 닦아 볼래요? 한번 돌려 보게."),
                    hint = L("By day, help her clean the old freezer outside the stationery shop", "낮에 문구점 앞 냉동고 닦기 거들기"),
                    steps = new[] { L("You wipe off the dust. The rag goes black.", "먼지를 닦아 내요. 걸레가 새까매져요."), L("You plug it in. ...Nothing.", "코드를 꽂아요. ...조용해요."), L("Mrs. Myeongsuk gives its side a slap. Hmmmmm.", "명숙 아주머니가 옆구리를 탁 쳐요. 우웅.") },
                    scene = new[]
                    {
                        L("It runs! Kids used to come running from everywhere when they heard that sound.", "돌아간다! 옛날엔 이 소리만 나면 온 동네 애들이 뛰어왔는데."),
                        L("I'll fill it with ice pops. So what if Mina's the only kid? One is still \"the kids\".", "하드 채워 놔야지. 애가 미나 하나면 어때. 하나도 애들이지."),
                        L("...I should call her at the hospital. Tell her it's humming.", "...병원에 전화해야겠다. 언니, 이거 돌아간다고."),
                    },
                    heart = 4f, unlock = "freezer_on",
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Masil,
                    invite = L("I'm closing at eight sharp tonight. Come sit out front and fan yourself with me.", "오늘은 여덟 시 땡 하면 닫을 거예요. 앞에 앉아서 부채질이나 해요."),
                    hint = L("In the evening, sit with her on the plastic chairs in front of Happy Mart (masil)", "저녁에 행복슈퍼 앞 플라스틱 의자로 마실 가기"),
                    scene = new[]
                    {
                        L("Twenty-three years without a summer holiday. In case a customer came. Three a day, they come.", "이십삼 년 동안 여름휴가를 안 갔어. 손님 올까 봐. 하루에 세 명 오는데."),
                        L("The sea's two hours by bus. Two hours!", "바다가 버스로 두 시간이야. 두 시간!"),
                        L("One day before autumn I'm putting up a sign: \"Closed today.\" ...I already bought the paper.", "가을 되기 전에 하루 닫을 거야. '오늘 쉽니다' 써 붙이고. ...종이는 벌써 사 놨어."),
                    },
                    rewardItems = Items("Barley Tea", 2), heart = 5f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Pumasi, spot = "closed",
                    invite = L("I bought that paper in summer, and look, summer's gone. Today I'm really writing it. Come out front and watch my lettering. My hand's shaking, would you believe it.", "종이는 여름에 사 놨는데, 여름 다 갔네. 오늘은 진짜 쓸 거예요. 앞에 나와서 글씨 좀 봐 줘요. 손이 떨려서, 참."),
                    hint = L("By day, help her write the \"Closed today\" sign in front of Happy Mart", "낮에 행복슈퍼 앞에서 '오늘 쉽니다' 쓰는 것 거들기"),
                    steps = new[] { L("\"Closed to\"... and the brush stops. \"...But three people do come.\"", "'오늘 쉽'까지 쓰고 붓이 멈춰요. \"...그래도 세 명은 오는데.\""), L("She writes the rest. The letters get bigger as they go.", "'니다'를 마저 써요. 뒤로 갈수록 글자가 커져요."), L("You hold it against the wall and both step back. Crooked. You can read it from the bus stop.", "벽에 대 보고 둘이 멀찍이 물러나요. 삐뚤빼뚤해요. 정류장에서도 보이겠어요.") },
                    scene = new[]
                    {
                        L("There. The first morning nobody needs me, I put this up and get on the first bus.", "됐다. 바쁜 날 피해서, 제일 먼저 비는 날 아침에 붙이고 첫차 탈 거예요."),
                        L("I'm picking up the stationery lady at the hospital on the way. They're letting her out for the day. I played her the freezer over the phone, you know. She cried.", "가는 길에 병원 들러서 문구점 언니도 같이 가요. 외출 하루 받아 놨대. 냉동고 소리를 전화로 들려줬더니, 언니가 울더라고."),
                        L("If you need anything, buy it before then. That day I'm a customer too.", "필요한 거 있으면 미리 사 둬요. 그날은 나도 손님이야."),
                    },
                    heart = 3f, unlock = "closed_sign",
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Masil,
                    invite = L("I went. To the sea. Come by this evening, I've got something to show you.", "갔다 왔어요. 바다. 저녁에 와요. 보여 줄 거 있어."),
                    hint = L("In the evening, sit with her on the plastic chairs in front of Happy Mart (masil)", "저녁에 행복슈퍼 앞 플라스틱 의자로 마실 가기"),
                    scene = new[]
                    {
                        L("(She pours a handful of shells onto the bench. A good deal of sand comes too.)", "(조개껍데기 한 줌을 평상에 쏟아요. 모래도 한 줌 따라 나와요.)"),
                        L("We sat and did nothing, the two of us. Two whole hours. The waves just keep coming. They work harder than I do.", "언니랑 둘이 아무것도 안 하고 앉아 있었어. 두 시간을. 파도는 계속 오더라. 나보다 부지런해."),
                        L("And when I got back? The village head says the whole village was bored all day. ...So I'm someone people notice when she's gone. How about that.", "근데 돌아오니까 이장님이 그러시네. 가게 하루 닫으니 온 동네가 심심했다고. ...나, 없으면 티 나는 사람이더라."),
                    },
                    heart = 6f,
                },
            },
        });
        // ---------------- Hangyeol: the young mail carrier, new this summer (Market by day, the reservoir bench in the evening) (F-2b) ----------------
        All.Add(new VillagerDef
        {
            id = "hangyeol",
            name = L("Hangyeol", "한결"),
            scene = "Market",
            arrives = Season.Summer,
            position = new Vector2(3.05f, -6.35f),              // beside the red motorbike, by the bus stop
            eveningScene = "Farm",
            eveningPosition = new Vector2(262.15f, 6.6f),       // the bench under the willow (LakeArea)
            eveningPlace = L("the bench by the reservoir", "저수지 버드나무 벤치"),
            intro = L("Hello! I'm Hangyeol, the new mail carrier. Started today. I've been lost three times already.", "안녕하세요! 새로 온 집배원 한결이에요. 오늘부터 이 동네 맡았어요. ...벌써 길을 세 번 잃었고요."),
            grayIdle = new[] { L("Mostly bills. And seed catalogs. Nobody writes letters.", "거의 고지서예요. 아니면 씨앗 책자. 편지는 없어요."),
                               L("It's fine. I'm used to it. ...Being lost, I mean.", "괜찮아요. 익숙해요. ...길 잃는 거요.") },
            colorIdle = new[] { L("Somebody wrote an actual letter today! By hand! I drove extra slow.", "오늘 진짜 편지가 있었어요! 손으로 쓴 거! 일부러 천천히 몰았어요."),
                                L("Grandma Boksun waves from the mill now. Every morning.", "복순 할머니가 이제 방앗간에서 손 흔들어 주세요. 아침마다.") },
            restored = L("My bag feels light today. ...I checked twice. I delivered everything.", "가방이 가벼워요. ...두 번 확인했는데, 다 전한 거 맞아요."),
            seasonLines = new[]
            {
                L("In winter the letters arrive cold. I warm them in my jacket first.", "겨울엔 편지도 차가워요. 품에 좀 넣었다가 드려요."),
                L("Seed parcels, all day long. The whole bag rattles.", "하루 종일 씨앗 소포예요. 가방에서 자그락자그락 소리가 나요."),
                L("I wrap everything in plastic when it rains. The mail stays dry. I don't.", "비 오면 우편물은 비닐로 다 싸요. 편지는 안 젖어요. 저는 젖고요."),
                L("Chuseok parcels! I can't see over the back of the bike.", "추석 소포요! 짐칸이 제 키보다 높아요."),
            },
            masilLines = new[]
            {
                L("(The light on the water goes out bit by bit. Neither of you is in a hurry.)", "(물 위의 빛이 조금씩 꺼져요. 둘 다 서두르지 않아요.)"),
                L("The bike makes a ticking sound when it cools. Listen. ...There.", "오토바이가 식으면서 딱딱 소리를 내요. 들어 봐요. ...지금."),
            },
            chapters = new[]
            {
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Pumasi, spot = "postbike",
                    invite = L("These addresses! \"The persimmon-tree house.\" \"The old man's mill.\" None of it's on my map. Could you... look at them with me?", "주소가 '감나무 집', '영감네 방앗간' 이래요. 지도에 안 나와요. 혹시... 같이 좀 봐 주실 수 있어요?"),
                    hint = L("By day, help sort the mail at the red motorbike by the bus stop", "낮에 버스 정류장 옆 빨간 오토바이에서 우편물 가르기 거들기"),
                    steps = new[] { L("\"The persimmon-tree house.\" Nobody lives there now. You set it aside.", "'감나무 집'. 지금은 아무도 안 살아요. 따로 빼 둬요."), L("\"The old man's mill.\" That's Grandma Boksun's.", "'영감네 방앗간'. 복순 할머니 댁이에요."), L("\"The empty house on the lower lane.\" ...That's your house.", "'아랫길 빈집'. ...우리 집이에요.") },
                    scene = new[]
                    {
                        L("\"The empty house on the lower lane\"... that's you? I'm so sorry. It isn't empty anymore, is it.", "'아랫길 빈집'이... 여기 계신 분이셨어요? 죄송해요. 이제 빈집이 아닌데."),
                        L("I'll write it properly on my list. What should I put? ...Just your name? I like that. A name.", "제 수첩에 고쳐 적을게요. 뭐라고 적을까요? ...그냥 이름이요? 좋네요. 이름."),
                    },
                    heart = 3f,
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Saecham,
                    invite = L("Lunch? Oh, I ate. On the bike. A triangle kimbap. ...I got used to eating standing up.", "점심이요? 아, 먹었어요. 오토바이 위에서, 삼각김밥. ...서서 먹는 게 버릇이 돼서요."),
                    hint = L("Bring Hangyeol something to eat (any food)", "한결에게 새참 가져다주기 (아무 음식)"),
                    scene = new[]
                    {
                        L("Food has a taste when you sit down for it. Who knew.", "앉아서 먹으니까 맛이 나네요. 신기하다."),
                        L("I failed the same exam four times, in Seoul. The fourth time I packed before the results came out.", "서울에서 같은 시험을 네 번 떨어졌어요. 네 번째엔 결과 나오기도 전에 짐을 쌌고요."),
                        L("Here it's twenty letters a day. I like twenty. Twenty ends.", "여기선 하루에 편지 스무 통이에요. 스무 통이 좋아요. 끝이 있어서."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Summer, kind = ChapterKind.Masil,
                    invite = L("After work I park by the reservoir and look at the water. The bench under the willow. If you're bored... come by.", "일 끝나면 저수지에 오토바이 세워 놓고 물 봐요. 버드나무 밑 벤치요. 심심하시면... 저녁에 오세요."),
                    hint = L("In the evening, sit with Hangyeol on the bench by the reservoir (masil)", "저녁에 저수지 버드나무 벤치로 마실 가기"),
                    scene = new[]
                    {
                        L("(An envelope comes out of the bag. The returned letter from the persimmon-tree house.)", "(한결이 가방에서 봉투를 하나 꺼내요. 감나무 집으로 돌아온 그 편지예요.)"),
                        L("\"Addressee unknown.\" Stamped three times. A mother to her son. And now the sender's gone too.", "'수취인 불명' 도장이 세 번 찍혔어요. 어머니가 아들한테 보낸 거예요. 이젠 보낸 분도 안 계시고요."),
                        L("The rules say I should destroy it. I can't. If somebody visits that house, at Chuseok maybe, I'll hand it over.", "규정대로면 없애야 하는데 못 하겠어요. 추석에라도 누가 그 집에 들르면, 그때 전하려고요."),
                        L("I'll keep it until then. Not losing things is... the one thing I'm good at.", "그때까지 제가 가지고 있을게요. 잃어버리지 않는 거 하나는, 제가 잘해요."),
                    },
                    heart = 6f, unlock = "letter_kept",
                },
                new ChapterDef
                {
                    season = Season.Autumn, fromDay = 8, kind = ChapterKind.Pumasi, spot = "postbike",
                    invite = L("I'm making a new notebook. All the addresses that aren't on the map. I know them now, so the next person won't get lost. Would you look it over with me?", "수첩을 새로 만들고 있어요. 지도에 없는 주소들요. 이제 제가 다 아니까, 다음 사람은 안 헤매게요. 같이 봐 주실래요?"),
                    hint = L("By day, go over the new address book at the red motorbike by the bus stop", "낮에 버스 정류장 옆 빨간 오토바이에서 새 주소 수첩 같이 보기"),
                    steps = new[] { L("\"The old man's mill.\" Next to it: \"Boksun. Waves every morning.\"", "'영감네 방앗간' 옆에 적어요. '복순 할머니. 아침마다 손 흔들어 주심.'"), L("\"The persimmon-tree house.\" Not crossed out. \"Key with the village head.\"", "'감나무 집'. 지우지 않고 이렇게 적어요. '열쇠는 이장님께.'"), L("The lower lane. There's a name there. Yours, just as you wrote it in summer.", "'아랫길'. 그 칸에는 이름이 있어요. 여름에 적은 내 이름 그대로요.") },
                    scene = new[]
                    {
                        L("There's one letter left in the bag. It's... mine. From Seoul. It's been at the very bottom since spring.", "가방에 편지가 하나 남았어요. 이건... 제 거예요. 서울에서 온 거요. 봄부터 맨 밑에 있었어요."),
                        L("I looked after everyone else's letters so carefully. And I couldn't open my own.", "남의 편지는 그렇게 챙기면서, 제 건 못 뜯었네요."),
                        L("...A little longer. Not much longer.", "...조금만 더 있다가요. 조금만."),
                    },
                    heart = 4f,
                },
                new ChapterDef
                {
                    season = Season.Autumn, kind = ChapterKind.Masil,
                    invite = L("Could you come to the bench this evening? I don't think I can open it by myself.", "오늘 저녁에 벤치로 와 주실 수 있어요? 혼자서는 못 뜯겠어서요."),
                    hint = L("In the evening, sit with Hangyeol on the bench by the reservoir (masil)", "저녁에 저수지 버드나무 벤치로 마실 가기"),
                    scene = new[]
                    {
                        L("(Hangyeol opens the envelope. The result of the fourth exam. A long look, and then, of all things, a laugh.)", "(한결이 봉투를 뜯어요. 네 번째 시험 결과예요. 한참 보더니, 뜻밖에 웃어요.)"),
                        L("Failed. By two questions. ...I carried this around for half a year. It's one sheet of paper.", "떨어졌네요. 두 문제 차이로. ...이걸 반년을 지고 다녔어요. 종이 한 장인데."),
                        L("I'm not taking it again. And I'm not running away this time. I can tell the difference now. I just like it here. ...It feels good to say that out loud.", "시험은 이제 안 보려고요. 이번엔 도망치는 거 아니에요. 그 차이는 이제 알아요. 그냥, 여기가 좋아서요. ...말로 하니까 시원하네요."),
                        L("(The paper gets folded, and goes into the back of the notebook. Not the bag. The notebook.)", "(종이를 접어서 수첩 맨 뒤에 끼워요. 가방 말고, 수첩에요.)"),
                    },
                    heart = 6f,
                },
            },
        });
    }

    public static VillagerDef Get(string id)
    {
        foreach (var v in All) if (v.id == id) return v;
        return null;
    }

    public static string ItemsText(ItemStack[] stacks)
    {
        var parts = new List<string>();
        foreach (var s in stacks) parts.Add(Loc.Ko ? $"{ItemNames.Display(s.itemName)} {s.count}개" : $"{s.count} {s.itemName}");
        return string.Join(", ", parts);
    }
}
