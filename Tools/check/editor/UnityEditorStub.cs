// UnityEditor (6000.0)의 겉모양. Assets/Editor와 #if UNITY_EDITOR 코드의 컴파일 검사용
namespace UnityEditor
{
    [System.AttributeUsage(System.AttributeTargets.Class)] public class InitializeOnLoadAttribute : System.Attribute { }
    [System.AttributeUsage(System.AttributeTargets.Method, AllowMultiple = true)]
    public class MenuItem : System.Attribute { public MenuItem(string itemName) { } public MenuItem(string itemName, bool isValidateFunction) { } }
    public static class SessionState { public static bool GetBool(string key, bool defaultValue) => defaultValue; public static void SetBool(string key, bool value) { } public static string GetString(string key, string defaultValue) => defaultValue; public static void SetString(string key, string value) { } }
    public static class EditorUtility { public static void RevealInFinder(string path) { } public static bool DisplayDialog(string title, string message, string ok, string cancel = "") => true; }
    public class SceneAsset : UnityEngine.Object { }
    public static class AssetDatabase { public static T LoadAssetAtPath<T>(string assetPath) where T : UnityEngine.Object => null; }
    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static bool isPlaying { get; set; }
        public static bool isPlayingOrWillChangePlaymode => false;
        public static bool isCompiling => false;
        public static bool ExecuteMenuItem(string menuItemPath) => true;
    }
    public enum BuildTarget { StandaloneOSX = 2, StandaloneWindows64 = 19 }
    public enum BuildTargetGroup { Standalone = 1 }
    [System.Flags] public enum BuildOptions { None = 0, Development = 1 }
    public class EditorBuildSettingsScene { public bool enabled { get; set; } public string path { get; set; } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes { get; set; } }
    public struct BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public BuildTargetGroup targetGroup { get; set; }
        public BuildTarget target { get; set; }
        public BuildOptions options { get; set; }
        public string[] extraScriptingDefines { get; set; }
    }
    public static class BuildPipeline
    {
        public static bool IsBuildTargetSupported(BuildTargetGroup buildTargetGroup, BuildTarget target) => true;
        public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions buildPlayerOptions) => null;
    }
}
namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }
    public struct BuildSummary { public BuildResult result => BuildResult.Succeeded; }
    public class BuildReport : UnityEngine.Object { public BuildSummary summary => default; }
}
namespace UnityEditor.SceneManagement
{
    public static class EditorSceneManager
    {
        public static SceneAsset playModeStartScene { get; set; }
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() => true;
        public static UnityEngine.SceneManagement.Scene OpenScene(string scenePath) => default;
    }
}
