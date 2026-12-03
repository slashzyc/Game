using TMPro;
using UnityEngine;
namespace SecondPerson.UnityRuntime
{
    [RequireComponent(typeof(TMP_Text))]
    public sealed class UiTypeSize : MonoBehaviour
    {
        public float regularSize = 26;
        public void Apply(bool large) { GetComponent<TMP_Text>().fontSize = regularSize + (large && regularSize <= 40 ? 4 : 0); }
    }
}