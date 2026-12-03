using UnityEngine;
namespace SecondPerson.UnityRuntime
{
    public enum ChoiceStyle { Auto, Primary, Secondary, Quiet, Back }
    public static class UiPalette
    {
        public static readonly Color Ink = Hex("0D171F");
        public static readonly Color Panel = Hex("17252E");
        public static readonly Color Raised = Hex("243640");
        public static readonly Color Paper = Hex("F2EEE5");
        public static readonly Color Muted = Hex("B3C1C5");
        public static readonly Color Accent = Hex("B9D9D2");
        public static readonly Color Warm = Hex("D9BB8D");
        public static readonly Color Disabled = Hex("71838B");
        public static Color Hex(string value) { Color c; ColorUtility.TryParseHtmlString("#" + value,out c); return c; }
        public static Color Alpha(Color c,float a) { c.a=a; return c; }
    }
}