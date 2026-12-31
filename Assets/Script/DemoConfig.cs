// 체험판(데모) 설정을 한곳에 (K-5).
//  - 체험판 켜기: Player Settings > Scripting Define Symbols에 DEMO_BUILD, 또는 GameManager의 Demo Mode 체크
//  - StoreUrl: 데모 끝 화면의 버튼이 여는 주소. 비어 있으면 친구 테스트용 (가게 버튼 없음, 플레이 기록을 남김)
public static class DemoConfig
{
    public const string Version = "0.5.0";

    // 스팀 페이지가 생기면 그 주소로. 넣는 순간 플레이 기록은 꺼짐
    public const string StoreUrl = "";
    public const string StoreNameEn = "Steam", StoreNameKo = "스팀";
    public static string StoreName => Loc.T(StoreNameEn, StoreNameKo);

#if DEMO_BUILD
    public const bool Build = true;
#else
    public const bool Build = false;
#endif

    public static bool FriendTest => IsDemo && string.IsNullOrEmpty(StoreUrl);
    public static bool IsDemo => DataManager.instance != null ? DataManager.instance.demoMode : Build;
}
