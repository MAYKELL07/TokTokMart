using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace GokilKisah
{
    [DisallowMultipleComponent]
    public sealed class TokMartCanvasElement:MonoBehaviour
    {
        [HideInInspector] public string key,kind;
        [HideInInspector] public Rect originalRect;
        [HideInInspector] public bool hasLayout,hasData;
        [HideInInspector] public string originalText;
        [HideInInspector] public Color originalColor;
        [HideInInspector] public int originalFontSize;
        [HideInInspector] public Texture originalTexture;
        [HideInInspector] public string sourceTextureName;
        [HideInInspector] public Rect originalUV;
        [Tooltip("Bind game values to properties that still match their defaults. Edited text, color, size, and artwork are kept. Disable to use the authored values for every property.")]
        public bool bindGameData=true;
        [Tooltip("Keep enabled for progress bars and moving task markers. Static layouts remain where you place them.")]
        public bool animateLayout=true;
        [Tooltip("Hide this element or whole group in previews and during play. Use this instead of the GameObject checkbox, which gameplay controls.")]
        public bool hideFromGame;
        [Tooltip("Keep this button or slider disabled even when the game would allow input.")]
        public bool disableInteraction;
        [System.NonSerialized] public TokMartCanvas owner;
        RectTransform rt;Vector2 authoredPosition,authoredSize;bool captured;
        public void Layout(Rect source)
        {
            if(!rt)rt=GetComponent<RectTransform>();
            if(!hasLayout)
            {
                originalRect=source;
                hasLayout=true;
                if(owner&&(owner.authoringBake||owner.GeneratingUi))
                {
                    rt.anchoredPosition=new Vector2(source.x,-source.y);
                    rt.sizeDelta=source.size;
                }
            }
            if(!captured){authoredPosition=rt.anchoredPosition;authoredSize=rt.sizeDelta;captured=true;}
            if (!animateLayout) return;
            var position = authoredPosition + new Vector2(source.x - originalRect.x, -source.y + originalRect.y);
            var size = authoredSize + source.size - originalRect.size;
            if (rt.anchoredPosition != position) rt.anchoredPosition = position;
            if (rt.sizeDelta != size) rt.sizeDelta = size;
        }
        bool capturedArt;
        bool liveText, liveColor, liveFontSize, liveTexture, liveUV;
        string authoredText;
        Color authoredColor, lastGameColor;
        float authoredFontSize;
        Texture authoredTexture;
        Rect authoredUV;

        // The baked values describe the game's defaults. An edit to one property
        // leaves the other properties eligible for live binding.
        static bool SameColor(Color left, Color right)
        {
            const float tolerance = 1f / 255f;
            return Mathf.Abs(left.r - right.r) <= tolerance && Mathf.Abs(left.g - right.g) <= tolerance &&
                Mathf.Abs(left.b - right.b) <= tolerance && Mathf.Abs(left.a - right.a) <= tolerance;
        }

        public void SetText(string value, Color color, int size)
        {
            var text = GetComponent<Text>();
            var tmp = text ? null : GetComponent<TMP_Text>();
            if (!text && !tmp) return;
            if (!hasData)
            {
                originalText = value;
                originalColor = color;
                originalFontSize = size;
                hasData = true;
                if (owner && (owner.authoringBake || owner.GeneratingUi))
                {
                    var initialTint = TokMartCanvas.GuiColor(color);
                    if (text) { text.text = value; text.color = initialTint; text.fontSize = size; }
                    else { tmp.text = value; tmp.color = initialTint; tmp.fontSize = size; }
                }
            }
            if (!capturedArt)
            {
                authoredText = text ? text.text : tmp.text;
                authoredColor = text ? text.color : tmp.color;
                authoredFontSize = text ? text.fontSize : tmp.fontSize;
                liveText = authoredText == originalText;
                liveFontSize = Mathf.Approximately(authoredFontSize, originalFontSize);
                CaptureColor(authoredColor);
                capturedArt = true;
            }
            if (!bindGameData) return;
            if (liveText)
            {
                if (text) { if (text.text != value) text.text = value; }
                else if (tmp.text != value) tmp.text = value;
            }
            if (TryGameColor(color, out var tint))
            {
                if (text) { if (text.color != tint) text.color = tint; }
                else if (tmp.color != tint) tmp.color = tint;
            }
            if (liveFontSize)
            {
                if (text) { if (text.fontSize != size) text.fontSize = size; }
                else if (tmp.fontSize != size) tmp.fontSize = size;
            }
        }

        public void SetImage(Texture texture, Rect uv, Color color)
        {
            var image = GetComponent<RawImage>();
            if (!hasData)
            {
                originalTexture = texture;
                sourceTextureName = texture ? texture.name : "";
                originalUV = uv;
                originalColor = color;
                hasData = true;
            }
            if (!capturedArt)
            {
                authoredTexture = image.texture;
                authoredUV = image.uvRect;
                liveTexture = authoredTexture == originalTexture;
                liveUV = authoredUV == originalUV;
                CaptureColor(image.color);
                capturedArt = true;
            }
            if (!bindGameData) return;
            if (liveTexture)
            {
                var current = texture && texture.name == sourceTextureName ? authoredTexture : texture;
                if (image.texture != current) image.texture = current;
            }
            if (liveUV && image.uvRect != uv) image.uvRect = uv;
            if (TryGameColor(color, out var tint)) image.color = tint;
        }

        public void SetPanel(Color color)
        {
            var image = GetComponent<Image>();
            if (!hasData)
            {
                originalColor = color;
                hasData = true;
            }
            if (!capturedArt)
            {
                CaptureColor(image.color);
                capturedArt = true;
            }
            if (bindGameData && TryGameColor(color, out var tint)) image.color = tint;
        }

        void CaptureColor(Color color)
        {
            authoredColor = color;
            lastGameColor = originalColor;
            liveColor = SameColor(color, TokMartCanvas.GuiColor(originalColor));
        }

        bool TryGameColor(Color color, out Color tint)
        {
            tint = default;
            if (!liveColor || color == lastGameColor) return false;
            lastGameColor = color;
            tint = color == originalColor ? authoredColor : TokMartCanvas.GuiColor(color);
            return true;
        }

        public void ResetBindingPreview(bool resetLayout = true)
        {
            if (resetLayout && captured)
            {
                rt.anchoredPosition = authoredPosition;
                rt.sizeDelta = authoredSize;
            }
            if (!capturedArt) return;
            lastGameColor = originalColor;
            var text = GetComponent<Text>();
            if (text) { text.text = authoredText; text.color = authoredColor; text.fontSize = Mathf.RoundToInt(authoredFontSize); }
            var tmp = GetComponent<TMP_Text>();
            if (tmp) { tmp.text = authoredText; tmp.color = authoredColor; tmp.fontSize = authoredFontSize; }
            var raw = GetComponent<RawImage>();
            if (raw) { raw.texture = authoredTexture; raw.uvRect = authoredUV; raw.color = authoredColor; }
            var image = GetComponent<Image>();
            if (image && kind == "Panel") image.color = authoredColor;
        }
        public void Wire()
        {
            var b=GetComponent<Button>();if(b){b.onClick.RemoveListener(Clicked);b.onClick.AddListener(Clicked);}
            var s=GetComponent<Slider>();if(s){s.onValueChanged.RemoveListener(Changed);s.onValueChanged.AddListener(Changed);}
        }
        void Clicked(){if(owner)owner.Click(key);}
        void Changed(float v){if(owner)owner.Slide(key,v);}
    }
}
