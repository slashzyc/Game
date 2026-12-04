using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace SecondPerson.UnityRuntime
{
    public sealed class UiButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public UnityEngine.UI.Image focusMark;
        public TMP_Text label;
        public ChoiceStyle style;
        UnityEngine.UI.Button button;
        bool hovered, selected;
        public void Configure(ChoiceStyle value)
        {
            style=value; button=GetComponent<UnityEngine.UI.Button>();
            var image=(UnityEngine.UI.Image)button.targetGraphic;
            bool primary=style==ChoiceStyle.Primary;
            image.sprite=null; image.type=UnityEngine.UI.Image.Type.Simple; image.color=Color.white;
            label.color=button.interactable?UiPalette.Paper:UiPalette.Disabled;
            label.characterSpacing=.65f;
            var colors=button.colors;
            colors.normalColor=primary?UiPalette.Hex("173C50"):style==ChoiceStyle.Quiet||style==ChoiceStyle.Back?UiPalette.Alpha(UiPalette.Raised,.36f):UiPalette.Alpha(UiPalette.Raised,.88f);
            colors.highlightedColor=UiPalette.Selected; colors.selectedColor=UiPalette.Selected;
            colors.pressedColor=UiPalette.Hex("32647A"); colors.disabledColor=UiPalette.Hex("101B23"); colors.fadeDuration=.12f;
            button.colors=colors;
            if(focusMark) focusMark.color=primary?UiPalette.Accent:UiPalette.Warm;
            UpdateFocus();
        }
        void Awake() { button=GetComponent<UnityEngine.UI.Button>(); UpdateFocus(); }
        void OnEnable() { hovered=false; selected=false; UpdateFocus(); }
        public void OnPointerEnter(PointerEventData e) { hovered=true; UpdateFocus(); }
        public void OnPointerExit(PointerEventData e) { hovered=false; UpdateFocus(); }
        public void OnSelect(BaseEventData e)
        {
            selected=true; UpdateFocus();
            var scroll=GetComponentInParent<ScrollRect>();
            if (scroll && scroll.content && scroll.viewport)
            {
                Canvas.ForceUpdateCanvases();
                var rect=(RectTransform)transform;
                float total=scroll.content.rect.height-scroll.viewport.rect.height;
                if(total>0)
                {
                    var corners=new Vector3[4]; rect.GetWorldCorners(corners);
                    float top=-scroll.content.InverseTransformPoint(corners[1]).y;
                    float bottom=-scroll.content.InverseTransformPoint(corners[0]).y;
                    float current=(1-scroll.verticalNormalizedPosition)*total;
                    if(top<current) scroll.verticalNormalizedPosition=Mathf.Clamp01(1-top/total);
                    else if(bottom>current+scroll.viewport.rect.height) scroll.verticalNormalizedPosition=Mathf.Clamp01(1-(bottom-scroll.viewport.rect.height)/total);
                }
            }
        }
        public void OnDeselect(BaseEventData e) { selected=false; UpdateFocus(); }
        void UpdateFocus()
        {
            bool enabled=!button||button.interactable;
            if(focusMark) focusMark.enabled=(hovered||selected||style==ChoiceStyle.Primary) && enabled;
            if(label) label.color=enabled?UiPalette.Paper:UiPalette.Disabled;
        }
    }
}