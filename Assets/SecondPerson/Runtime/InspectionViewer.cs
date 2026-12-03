using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SecondPerson.UnityRuntime
{
    public sealed class InspectionViewer : MonoBehaviour
    {
        public Camera inspectionCamera;
        public RawImage image;
        public Transform pivot;
        GameObject copy;
        RenderTexture texture;
        Light previewLight;
        float zoom = 1.4f;
        Quaternion initialRotation = Quaternion.Euler(18,155,0);

        void Awake()
        {
            texture = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32);
            texture.name = "物件检查";
            inspectionCamera.targetTexture = texture;
            image.texture = texture;
            inspectionCamera.enabled = false;
            var lamp = new GameObject("检视柔光");
            lamp.transform.SetParent(inspectionCamera.transform,false);
            previewLight = lamp.AddComponent<Light>(); previewLight.type = LightType.Point;
            previewLight.color = new Color(1,.96f,.88f); previewLight.intensity = 3;
            previewLight.range = 4; previewLight.cullingMask = 1 << 10; previewLight.shadows = LightShadows.None;
            previewLight.enabled = false;
        }

        public void Show(Transform source)
        {
            Close();
            if (!source) return;
            var mesh = source.GetComponent<MeshFilter>();
            Vector3 size = mesh && mesh.sharedMesh ? Vector3.Scale(mesh.sharedMesh.bounds.size,source.lossyScale) : Vector3.one;
            bool flatPage = Mathf.Abs(size.y) < Mathf.Min(Mathf.Abs(size.x),Mathf.Abs(size.z)) * .1f;
            initialRotation = flatPage ? Quaternion.Euler(-75,0,0) : Quaternion.Euler(18,155,0);
            ResetView();
            copy = Instantiate(source.gameObject, pivot);
            copy.SetActive(true);
            foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
            foreach (var collider in copy.GetComponentsInChildren<Collider>()) Destroy(collider);
            foreach (var light in copy.GetComponentsInChildren<Light>()) Destroy(light);
            foreach (var component in copy.GetComponentsInChildren<Transform>()) component.gameObject.layer = 10;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = source.lossyScale;
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Close(); return; }
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            copy.transform.position += pivot.position - bounds.center;
            float scale = 0.7f / Mathf.Max(0.02f, bounds.size.magnitude);
            copy.transform.localPosition *= scale;
            copy.transform.localScale *= scale;
            ResetView();
            inspectionCamera.enabled = true;
            if (previewLight) previewLight.enabled = true;
            image.gameObject.SetActive(true);
        }

        void Update()
        {
            if (!copy || Mouse.current == null) return;
            Vector2 mouse = Mouse.current.position.ReadValue();
            if (!RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform, mouse)) return;
            if (Mouse.current.leftButton.isPressed)
            {
                Vector2 d = Mouse.current.delta.ReadValue();
                pivot.Rotate(Vector3.up, -d.x * 0.35f, Space.World);
                pivot.Rotate(Vector3.right, d.y * 0.35f, Space.World);
            }
            zoom = Mathf.Clamp(zoom - Mouse.current.scroll.ReadValue().y * 0.0015f, 0.7f, 2.5f);
            UpdateCamera();
        }

        public void ResetView()
        {
            if (!pivot || !inspectionCamera) return;
            pivot.localRotation = initialRotation;
            zoom = 1.4f;
            UpdateCamera();
        }

        void UpdateCamera()
        {
            inspectionCamera.transform.position = pivot.position + new Vector3(0, 0, -zoom);
            inspectionCamera.transform.LookAt(pivot);
        }

        public void Close()
        {
            if (copy) Destroy(copy);
            copy = null;
            if (image) image.gameObject.SetActive(false);
            if (inspectionCamera) inspectionCamera.enabled = false;
            if (previewLight) previewLight.enabled = false;
        }

        void OnDestroy()
        {
            if (texture) { texture.Release(); Destroy(texture); }
        }
    }
}
