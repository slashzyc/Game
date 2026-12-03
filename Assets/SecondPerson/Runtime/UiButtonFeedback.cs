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
            image.color=primary?UiPalette.Accent:style==ChoiceStyle.Quiet||style==ChoiceStyle.Back?UiPalette.Alpha(UiPalette.Raised,.28f):UiPalette.Raised;
            label.color=primary?UiPalette.Ink:UiPalette.Paper;
            var colors=button.colors;
            colors.normalColor=Color.white; colors.highlightedColor=new Color(1.14f,1.14f,1.12f,1); colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color(.76f,.85f,.83f,1); colors.disabledColor=new Color(.48f,.52f,.54f,.7f); colors.fadeDuration=.12f;
            button.colors=colors;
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
        void UpdateFocus() { if(focusMark) focusMark.enabled=(hovered||selected) && (!button||button.interactable); }
    }
}