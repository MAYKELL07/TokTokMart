using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

namespace GokilKisah
{
    // Authored RectTransforms are never replaced by the binding pass. Only changing game data is applied.
    public sealed class TokMartCanvas : MonoBehaviour
    {
        public RectTransform designRoot;
        public AudioSource starAudio;
        readonly Dictionary<string,RawImage> controlImages=new Dictionary<string,RawImage>();
        readonly Dictionary<string,TokMartCanvasElement> elements=new Dictionary<string,TokMartCanvasElement>();
        HashSet<TokMartCanvasElement> seen = new HashSet<TokMartCanvasElement>();
        HashSet<TokMartCanvasElement> visibleLastFrame = new HashSet<TokMartCanvasElement>();
        bool visibilityInitialized;
        readonly Dictionary<string,int> counts=new Dictionary<string,int>();
        readonly Stack<Transform> parents=new Stack<Transform>();
        readonly Stack<string> paths=new Stack<string>();
        readonly HashSet<string> clicks=new HashSet<string>();
        readonly Dictionary<string,float> sliders=new Dictionary<string,float>();
        Matrix4x4 sourceMatrix, sourceInverse;
        readonly Dictionary<RectTransform, CanvasGroup> animatedScreens = new Dictionary<RectTransform, CanvasGroup>();
        public bool building {get;private set;}
        [System.NonSerialized] public bool authoringBake;
        readonly Dictionary<Texture2D,Sprite> panelSprites=new Dictionary<Texture2D,Sprite>();
        public static Color GuiColor(Color c){c.a=1-Mathf.Pow(1-Mathf.Clamp01(c.a),2.2f);return c;}
        bool previewing;
        void Awake()=>Index();
        void Index(bool wire=true)
        {
            elements.Clear();
            controlImages.Clear();
            visibilityInitialized = false;
            visibleLastFrame.Clear();
            if(!designRoot)return;
            foreach(var e in designRoot.GetComponentsInChildren<TokMartCanvasElement>(true))
            {
                if(string.IsNullOrEmpty(e.key))continue;
                if(!elements.TryAdd(e.key,e))
                {
                    if(wire)Debug.LogWarning("Duplicate UI binding '"+e.key+"' on "+e.name,this);
                    continue;
                }
                if(wire){e.owner=this;e.Wire();}
                var raw=e.GetComponent<RawImage>();
                if(raw&&raw.texture&&e.key.StartsWith("DrawMobileControls_"))controlImages[raw.texture.name]=raw;
            }
        }
        public static TokMartCanvas Create()
        {
#if !UNITY_EDITOR
            throw new InvalidOperationException("UI must be authored in the scene or prefab before building.");
#else
            var go=new GameObject("TokTokMart Editable UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(TokMartCanvas));
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;canvas.vertexColorAlwaysGammaSpace=true;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var root=new GameObject("Design (1600 x 900)",typeof(RectTransform)).GetComponent<RectTransform>();root.SetParent(go.transform,false);root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);root.sizeDelta=new Vector2(1600,900);
            var result=go.GetComponent<TokMartCanvas>();result.designRoot=root;result.EnsureEvents();return result;
#endif
        }
        void EnsureEvents(){if(!EventSystem.current&&!FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include)){var go=new GameObject("UI EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}}
        public void Begin(Matrix4x4 matrix){if(elements.Count==0)Index();sourceMatrix=matrix;sourceInverse=matrix.inverse;seen.Clear();counts.Clear();parents.Clear();parents.Push(designRoot);paths.Clear();paths.Push("");building=true;}
        public void End()
        {
            if (visibilityInitialized)
                foreach (var element in visibleLastFrame) HideIfUnused(element);
            else
            {
                foreach (var element in elements.Values) HideIfUnused(element);
                visibilityInitialized = true;
            }
            (seen, visibleLastFrame) = (visibleLastFrame, seen);
            building = false;
        }

        void HideIfUnused(TokMartCanvasElement element)
        {
            if (!element || (!element.hideFromGame && seen.Contains(element))) return;
            if (element.gameObject.activeSelf) element.gameObject.SetActive(false);
            clicks.Remove(element.key);
            sliders.Remove(element.key);
        }
#if UNITY_EDITOR
        public void RenderLayoutPreview(Action draw)
        {
            previewing = true;
            try
            {
                if (elements.Count == 0) Index(false);
                Begin(Matrix4x4.identity);
                draw();
            }
            finally
            {
                End();
                previewing = false;
            }
        }

        public void ReleaseLayoutPreviewSprites()
        {
            foreach (var sprite in panelSprites.Values) DestroyImmediate(sprite);
            panelSprites.Clear();
        }
#endif
        public bool HasBinding(string key)=>elements.TryGetValue(key,out var element)&&element;
        int runtimeScopeDepth;
        internal bool GeneratingUi => runtimeScopeDepth > 0;
        bool CanCreate => CanAuthor || GeneratingUi;
        internal IDisposable RuntimeScope(string id,string title)
        {
            runtimeScopeDepth++;
            return new RuntimeScopeLease(this, Scope(id, title));
        }
        sealed class RuntimeScopeLease : IDisposable
        {
            readonly TokMartCanvas owner;
            readonly IDisposable scope;
            public RuntimeScopeLease(TokMartCanvas owner, IDisposable scope){this.owner=owner;this.scope=scope;}
            public void Dispose(){scope.Dispose();owner.runtimeScopeDepth--;}
        }
        bool CanAuthor {
            get {
#if UNITY_EDITOR
                return authoringBake&&!previewing;
#else
                return false;
#endif
            }
        }
        readonly HashSet<string> missingBindings=new HashSet<string>();
        public int MissingBindingCount=>missingBindings.Count;
        void ReportMissing(string key) {
            if(!previewing&&missingBindings.Add(key))Debug.LogWarning("Authored UI binding missing: "+key+". Restore the element in the Canvas prefab; runtime UI creation is disabled.",this);
        }
        string NextKey(string id)
        {
            string parent=paths.Peek();
            string stem=parent.Length==0?id:parent+"/"+id;
            counts.TryGetValue(stem,out int number);
            counts[stem]=number+1;
            return stem+"_"+number;
        }
        TokMartCanvasElement Element(string key,string title,string kind)
        {
            if(!elements.TryGetValue(key,out var e)||!e)
            {
                if(!CanCreate){if(!previewing)ReportMissing(key);return null;}
                var go=new GameObject(title,typeof(RectTransform),typeof(TokMartCanvasElement));go.transform.SetParent(parents.Peek(),false);e=go.GetComponent<TokMartCanvasElement>();e.key=key;e.owner=this;e.kind=kind;
                var r=e.GetComponent<RectTransform>();r.anchorMin=new Vector2(0,1);r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.sizeDelta=new Vector2(1600,900);
                elements[key]=e;
            }
            if(e.gameObject.activeSelf == e.hideFromGame)
                e.gameObject.SetActive(!e.hideFromGame);
            if(CanAuthor)e.transform.SetAsLastSibling();
            seen.Add(e);
            return e;
        }
        internal void SkipScope(string id) => NextKey(id);
        public IDisposable Scope(string id,string title)
        {
            bool root=id.StartsWith("DrawSettings",StringComparison.Ordinal);
            if(root){parents.Push(designRoot);paths.Push("");}
            string key=NextKey(id);
            var e=Element(key,title,"Group");
            if (Application.isPlaying && !authoringBake && !previewing && e &&
                (root || id.StartsWith("DrawSkill",StringComparison.Ordinal) ||
                    id is "Onboarding" or "TrainingMenu" or "TrainingCard" or "DrawArcadeSelection" or "ShiftBrief"))
            {
                var rect = (RectTransform)e.transform;
                if (!animatedScreens.TryGetValue(rect, out var group))
                {
                    group = e.gameObject.AddComponent<CanvasGroup>();
                    animatedScreens.Add(rect, group);
                }
                if (!visibleLastFrame.Contains(e)) group.alpha = 0;
                group.alpha = StoreGameController.ReducedMotion ? 1 : Mathf.MoveTowards(group.alpha, 1, Time.unscaledDeltaTime * 7.4f);
            }
            parents.Push(e?e.transform:parents.Peek());
            paths.Push(key);
            return new ScopeLease(this,root);
        }
        void PopScope(){parents.Pop();paths.Pop();}
        sealed class ScopeLease:IDisposable
        {
            readonly TokMartCanvas owner;
            readonly bool root;
            public ScopeLease(TokMartCanvas owner,bool root){this.owner=owner;this.root=root;}
            public void Dispose(){owner.PopScope();if(root)owner.PopScope();}
        }
        public Rect CanvasRect(Rect rect,Matrix4x4 matrix)
        {
            if(matrix==sourceMatrix)return rect;
            var m=sourceInverse*matrix;var a=m.MultiplyPoint3x4(rect.min);var b=m.MultiplyPoint3x4(rect.max);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
        }
        TokMartCanvasElement Visual(string id,string title,string kind,Rect rect,Matrix4x4 matrix)
        {
            var e=Element(NextKey(id),title,kind);if(e)e.Layout(CanvasRect(rect,matrix));return e;
        }
        public void Label(Rect rect,string value,GUIStyle style,Matrix4x4 matrix,Color? outlineColor=null)
        {
            var e=Visual("Label","Text: "+(value??"").Replace('\n',' '),"Text",rect,matrix);
            if(!e)return;var t=e.GetComponent<Text>();var tmp=t?null:e.GetComponent<TMP_Text>();
            if(!t&&!tmp&&!CanCreate){ReportMissing(e.key+"/Text or TMP_Text");return;}
            if(!t&&!tmp){t=e.gameObject.AddComponent<Text>();t.raycastTarget=false;t.font=style.font;t.fontSize=style.fontSize;t.alignment=style.alignment;t.horizontalOverflow=style.wordWrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.supportRichText=false;}
            int scaledSize=Mathf.RoundToInt(style.fontSize*(matrix==sourceMatrix?1f:(sourceInverse*matrix).GetColumn(0).magnitude));
            e.SetText(value,style.normal.textColor,scaledSize);
            if (outlineColor.HasValue && t && CanCreate && !t.TryGetComponent<Outline>(out _))
            {
                var outline = t.gameObject.AddComponent<Outline>();
                outline.effectColor = outlineColor.Value;
                outline.effectDistance = new Vector2(1.8f, 1.8f);
            }
        }
        public void Texture(Rect rect,Texture texture,Rect uv,Color tint,Matrix4x4 matrix,ScaleMode mode=ScaleMode.StretchToFill)
        {
            if(!texture)return;
            if(mode==ScaleMode.ScaleToFit){float ratio=(float)texture.width/texture.height;if(rect.width/rect.height>ratio){float w=rect.height*ratio;rect.x+=(rect.width-w)/2;rect.width=w;}else{float h=rect.width/ratio;rect.y+=(rect.height-h)/2;rect.height=h;}}
            else if(mode==ScaleMode.ScaleAndCrop){float ratio=(float)texture.width/texture.height;float area=rect.width/rect.height;if(area>ratio){float h=ratio/area;uv=new Rect(0,(1-h)/2,1,h);}else{float w=area/ratio;uv=new Rect((1-w)/2,0,w,1);}}
            var e=Visual("Image","Image: "+texture.name,"Image",rect,matrix);if(!e)return;var image=e.GetComponent<RawImage>();if(!image&&!CanCreate){ReportMissing(e.key+"/RawImage");return;}if(!image){image=e.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.texture=texture;image.uvRect=uv;image.color=GuiColor(tint);}
            e.SetImage(texture,uv,tint);
            if(e.key.StartsWith("DrawMobileControls_"))controlImages[texture.name]=image;
        }
        public void Panel(Rect rect,Color color,Texture2D texture,Matrix4x4 matrix, Sprite artwork = null)
        {
            var e=Visual("Panel","Rounded panel","Panel",rect,matrix);if(!e)return;var image=e.GetComponent<Image>();
            if(!image&&!CanCreate){ReportMissing(e.key+"/Image");return;}
            if(!image){image=e.gameObject.AddComponent<Image>();image.raycastTarget=false;image.sprite=PanelSprite(texture);image.type=Image.Type.Sliced;image.color=GuiColor(color);}
            if (authoringBake && !e.hasData) image.sprite = PanelSprite(texture);
            if (artwork && image.sprite != artwork)
            {
                image.sprite = artwork;
                image.type = Image.Type.Simple;
            }
            e.SetPanel(color);
        }
        Sprite PanelSprite(Texture2D texture)
        {
            if (!panelSprites.TryGetValue(texture, out var sprite))
                panelSprites[texture] = sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
            return sprite;
        }

        public bool Button(Rect rect,bool enabled,Matrix4x4 matrix)
        {
            var e=Visual("Button","Button hit area","Button",rect,matrix);if(!e)return false;var b=e.GetComponent<Button>();if(!b&&!CanCreate){ReportMissing(e.key+"/Button");return false;}if(!b){var image=e.gameObject.AddComponent<Image>();image.color=Color.clear;b=e.gameObject.AddComponent<Button>();b.transition=Selectable.Transition.None;e.Wire();}
            b.interactable=enabled&&!e.disableInteraction;
            return !previewing&&clicks.Remove(e.key)&&b.isActiveAndEnabled&&b.IsInteractable();
        }
        public float Slider(Rect rect,float value,bool enabled,Matrix4x4 matrix)
        {
            var e=Visual("Slider","Slider hit area","Slider",rect,matrix);if(!e)return value;var s=e.GetComponent<Slider>();if(!s&&!CanCreate){ReportMissing(e.key+"/Slider");return value;}if(!s){var image=e.gameObject.AddComponent<Image>();image.color=Color.clear;s=e.gameObject.AddComponent<Slider>();s.transition=Selectable.Transition.None;s.minValue=0;s.maxValue=1;var handle=new GameObject("Handle area",typeof(RectTransform));handle.transform.SetParent(e.transform,false);var h=handle.GetComponent<RectTransform>();h.anchorMin=Vector2.zero;h.anchorMax=Vector2.one;h.offsetMin=h.offsetMax=Vector2.zero;s.handleRect=h;e.Wire();}
            s.interactable=enabled&&!e.disableInteraction;
            if(!previewing&&sliders.Remove(e.key,out var changed)&&s.isActiveAndEnabled&&s.IsInteractable())value=changed;s.SetValueWithoutNotify(value);return value;
        }
        public RawImage ControlImage(string name)=>controlImages.TryGetValue(name,out var value)?value:null;
        public void Click(string key){clicks.Add(key);}
        public void Slide(string key,float value){sliders[key]=value;}
    }
}
