#if CHECKPOINT_TEST_STANDALONE
using System;
using System.Web.Script.Serialization;
namespace UnityEngine
{
    [Serializable] public struct Vector3 { public float x, y, z; public Vector3(float a, float b, float c) { x = a; y = b; z = c; } }
    public static class Application { public static string dataPath { get { throw new InvalidOperationException("Standalone recovery tests must use explicit isolated paths."); } } }
    public static class JsonUtility
    {
        public static string ToJson(object value, bool pretty) { return new JavaScriptSerializer().Serialize(value); }
        public static T FromJson<T>(string text) { return new JavaScriptSerializer().Deserialize<T>(text); }
    }
}
#endif