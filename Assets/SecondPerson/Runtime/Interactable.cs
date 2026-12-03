using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    public enum InteractionKind { Observe, Sensor, Calibration, Socket, Experiment, Power, Assistant, Recycle, Door }

    public sealed class Interactable : MonoBehaviour
    {
        public string stableId;
        public string title;
        [TextArea(3, 10)] public string description;
        public InteractionKind kind;
        public Transform focus;
        public Transform standPoint;
        public Transform contactPoint;
        public Transform inspectModel;
        public float reach = 2.2f;
        public Vector3 Focus { get { return focus ? focus.position : transform.position + Vector3.up; } }

        public bool AvailableFrom(Transform player, Transform cameraView)
        {
            Vector3 delta = Focus - (player.position + Vector3.up * 1.25f);
            if (delta.magnitude > reach) return false;
            Vector3 projected = Focus - cameraView.position;
            if (Vector3.Dot(cameraView.forward, projected.normalized) < 0.35f) return false;
            RaycastHit hit;
            if (Physics.Raycast(player.position + Vector3.up * 1.25f, delta.normalized, out hit, delta.magnitude, 1, QueryTriggerInteraction.Ignore))
                return hit.transform == transform || hit.transform.IsChildOf(transform);
            return true;
        }
    }
}
