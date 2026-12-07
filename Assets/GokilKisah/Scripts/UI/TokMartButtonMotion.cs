using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace GokilKisah
{
    // Targets and pivots are authored by ReleasePolishTools, never generated during play.
    public sealed class TokMartButtonMotion:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler,ISubmitHandler
    {
        public RectTransform target;
        [HideInInspector] public bool centeredLayout;
        bool hovered,pressed;
        float scale=1,velocity,pop;
        Button button;
        Vector3 restingScale = Vector3.one;
        void Awake()
        {
            button = GetComponent<Button>();
            if (target) restingScale = target.localScale;
        }
        void OnEnable(){hovered=pressed=false;scale=1;velocity=pop=0;if(target)target.localScale=restingScale;}
        void OnDisable(){hovered=pressed=false;if(target)target.localScale=restingScale;}
        public void OnPointerEnter(PointerEventData e){hovered=true;}
        public void OnPointerExit(PointerEventData e){hovered=pressed=false;}
        public void OnPointerDown(PointerEventData e){if(button&&button.IsInteractable()){pressed=true;MobileHaptics.Pulse(12);}}
        public void OnPointerUp(PointerEventData e){if(pressed)pop=.12f;pressed=false;}
        public void OnSubmit(BaseEventData e){if(button&&button.IsInteractable()){pop=.14f;MobileHaptics.Pulse(15);}}
        void Update()
        {
            if(!target)return;
            if (StoreGameController.ReducedMotion)
            {
                scale = 1;
                velocity = pop = 0;
                target.localScale = restingScale;
                return;
            }
            bool active=button&&button.IsInteractable();
            float wanted=!active?1:pressed?.93f:hovered?1.045f:1;
            pop=Mathf.MoveTowards(pop,0,Time.unscaledDeltaTime*.75f);
            scale=Mathf.SmoothDamp(scale,wanted+pop,ref velocity,.055f,Mathf.Infinity,Time.unscaledDeltaTime);
            target.localScale=restingScale*scale;
        }
    }
}
