// com.unity.ugui 2.0.0 (TextMeshPro) — TMPro (검사용 겉모양)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro
{
    public enum TextAlignmentOptions
    {
        TopLeft = 257, Top = 258, TopRight = 260, TopJustified = 264, TopFlush = 272, TopGeoAligned = 288,
        Left = 513, Center = 514, Right = 516, Justified = 520, Flush = 528, CenterGeoAligned = 544,
        BottomLeft = 1025, Bottom = 1026, BottomRight = 1028, BottomJustified = 1032, BottomFlush = 1040, BottomGeoAligned = 1056,
        BaselineLeft = 2049, Baseline = 2050, BaselineRight = 2052, BaselineJustified = 2056,
        MidlineLeft = 4097, Midline = 4098, MidlineRight = 4100, MidlineJustified = 4104,
        CaplineLeft = 8193, Capline = 8194, CaplineRight = 8196, CaplineJustified = 8200, Converted = 65535
    }
    public enum HorizontalAlignmentOptions { Left = 1, Center = 2, Right = 4, Justified = 8, Flush = 16, Geometry = 32 }
    public enum VerticalAlignmentOptions { Top = 256, Middle = 512, Bottom = 1024, Baseline = 2048, Geometry = 4096, Capline = 8192 }
    [System.Flags]
    public enum FontStyles { Normal = 0, Bold = 1, Italic = 2, Underline = 4, LowerCase = 8, UpperCase = 16, SmallCaps = 32, Strikethrough = 64, Superscript = 128, Subscript = 256, Highlight = 512 }
    public enum TextOverflowModes { Overflow = 0, Ellipsis = 1, Masking = 2, Truncate = 3, ScrollRect = 4, Page = 5, Linked = 6 }
    public enum TextWrappingModes { NoWrap = 0, Normal = 1, PreserveWhitespace = 2, PreserveWhitespaceNoWrap = 3 }
    public enum AtlasPopulationMode { Static = 0, Dynamic = 1, DynamicOS = 2 }

    public abstract class TMP_Asset : ScriptableObject
    {
        public Material material;
    }

    public class TMP_FontAsset : TMP_Asset
    {
        public static TMP_FontAsset CreateFontAsset(Font font) => null;
        public static TMP_FontAsset CreateFontAsset(Font font, int samplingPointSize, int atlasPadding, GlyphRenderMode renderMode, int atlasWidth, int atlasHeight,
            AtlasPopulationMode atlasPopulationMode = AtlasPopulationMode.Dynamic, bool enableMultiAtlasSupport = true) => null;
        public List<TMP_FontAsset> fallbackFontAssetTable { get; set; }
        public AtlasPopulationMode atlasPopulationMode { get; set; }
        public bool isMultiAtlasTexturesEnabled { get; set; }
        public Texture2D[] atlasTextures { get; set; }
        public Font sourceFontFile => null;
        public bool HasCharacter(char character, bool searchFallbacks = false, bool tryAddCharacter = false) => false;
        public bool HasCharacters(string text) => false;
        public bool TryAddCharacters(string characters, bool includeFontFeatures = false) => false;
        public void ClearFontAssetData(bool setAtlasSizeToZero = false) { }
    }

    public class TMP_Settings : ScriptableObject
    {
        public static TMP_Settings instance => null;
        public static TMP_FontAsset defaultFontAsset { get; set; }
        public static List<TMP_FontAsset> fallbackFontAssets { get; set; }
        public static bool enableWordWrapping => true;
    }

    public class TMP_TextInfo
    {
        public int characterCount;
        public int lineCount;
        public int pageCount;
    }

    public abstract class TMP_Text : MaskableGraphic
    {
        public virtual string text { get; set; }
        public virtual TMP_FontAsset font { get; set; }
        public virtual Material fontSharedMaterial { get; set; }
        public virtual Material fontMaterial { get; set; }
        public float fontSize { get; set; }
        public float fontSizeMin { get; set; }
        public float fontSizeMax { get; set; }
        public bool enableAutoSizing { get; set; }
        public FontStyles fontStyle { get; set; }
        public TextAlignmentOptions alignment { get; set; }
        public HorizontalAlignmentOptions horizontalAlignment { get; set; }
        public VerticalAlignmentOptions verticalAlignment { get; set; }
        [System.Obsolete("The enabledWordWrapping property is now obsolete. Please use the textWrappingMode property instead.")]
        public bool enableWordWrapping { get; set; }
        public TextWrappingModes textWrappingMode { get; set; }
        public TextOverflowModes overflowMode { get; set; }
        public bool isTextOverflowing => false;
        public bool isTextTruncated => false;
        public bool richText { get; set; }
        public bool enableKerning { get; set; }
        public bool isRightToLeftText { get; set; }
        public float characterSpacing { get; set; }
        public float wordSpacing { get; set; }
        public float lineSpacing { get; set; }
        public float paragraphSpacing { get; set; }
        public Vector4 margin { get; set; }
        public float alpha { get; set; }
        public Color32 faceColor { get; set; }
        public Color32 outlineColor { get; set; }
        public float outlineWidth { get; set; }
        public int maxVisibleCharacters { get; set; }
        public int maxVisibleLines { get; set; }
        public int pageToDisplay { get; set; }
        public bool extraPadding { get; set; }
        public bool isOverlay { get; set; }
        public bool parseCtrlCharacters { get; set; }
        public float preferredWidth => 0f;
        public float preferredHeight => 0f;
        public float renderedWidth => 0f;
        public float renderedHeight => 0f;
        public Bounds bounds => default;
        public Bounds textBounds => default;
        public TMP_TextInfo textInfo => null;
        public virtual void SetText(string sourceText) { }
        public void SetText(string sourceText, bool syncTextInputBox = true) { }
        public virtual void ForceMeshUpdate(bool ignoreActiveState = false, bool forceTextReparsing = false) { }
        public Vector2 GetPreferredValues() => default;
        public Vector2 GetPreferredValues(float width, float height) => default;
        public Vector2 GetPreferredValues(string text) => default;
        public Vector2 GetPreferredValues(string text, float width, float height) => default;
        public TMP_TextInfo GetTextInfo(string text) => null;
    }

    public class TextMeshProUGUI : TMP_Text { }

    public class TextMeshPro : TMP_Text
    {
        public int sortingLayerID { get; set; }
        public int sortingOrder { get; set; }
        public Renderer renderer => null;
        public MeshFilter meshFilter => null;
    }
}
