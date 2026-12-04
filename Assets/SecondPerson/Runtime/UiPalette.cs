using TMPro;
using UnityEngine;
namespace SecondPerson.UnityRuntime
{
    public enum ChoiceStyle { Auto, Primary, Secondary, Quiet, Back }
    public static class UiPalette
    {
        public static readonly Color Ink = Hex("060B10");
        public static readonly Color Panel = Hex("0B1620");
        public static readonly Color Raised = Hex("142B3A");
        public static readonly Color Paper = Hex("EAF3F8");
        public static readonly Color Muted = Hex("9CB1C0");
        public static readonly Color Accent = Hex("65D9F3");
        public static readonly Color Warm = Hex("F5BE69");
        public static readonly Color Disabled = Hex("657987");
        public static readonly Color Line = Hex("315367");
        public static readonly Color Selected = Hex("25516B");
        public static Color Hex(string value) { Color c; ColorUtility.TryParseHtmlString("#" + value,out c); return c; }
        public static Color Alpha(Color c,float a) { c.a=a; return c; }

        // Existing authored Canvas references remain intact; replace only the old
        // palette and round panel sprites. Decorative gradients and model previews stay.
        public static void ApplyTheme(Transform root)
        {
            if(!root) return;
            foreach(var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                graphic.color=Remap(graphic.color);
                var image=graphic as UnityEngine.UI.Image;
                if(image && image.type==UnityEngine.UI.Image.Type.Sliced)
                { image.sprite=null; image.type=UnityEngine.UI.Image.Type.Simple; }
            }
            foreach(var feedback in root.GetComponentsInChildren<UiButtonFeedback>(true))
                if(feedback.label) feedback.Configure(feedback.style);
        }
        static Color Remap(Color value)
        {
            string[] old={"0D171F","17252E","243640","F2EEE5","B3C1C5","B9D9D2","D9BB8D","71838B"};
            Color[] updated={Ink,Panel,Raised,Paper,Muted,Accent,Warm,Disabled};
            for(int i=0;i<old.Length;i++)
            {
                Color before=Hex(old[i]);
                if(Mathf.Abs(before.r-value.r)<.012f && Mathf.Abs(before.g-value.g)<.012f && Mathf.Abs(before.b-value.b)<.012f)
                    return Alpha(updated[i],value.a);
            }
            return value;
        }
    }
}
