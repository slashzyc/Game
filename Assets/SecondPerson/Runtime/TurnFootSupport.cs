using System.Collections.Generic;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    // A short world-space support phase for the existing alternating Turn clip.
    // Only foot IK is written: the collision root, pelvis and hand-contact solver stay authoritative.
    [RequireComponent(typeof(Animator)), DisallowMultipleComponent]
    public sealed class TurnFootSupport : MonoBehaviour
    {
        sealed class Foot
        {
            public AvatarIKGoal goal;
            public HumanBodyBones bone;
            public Vector3 rawPosition, soleLocal, anchor;
            public Quaternion rawRotation, anchorRotation;
            public float bottomBandHeight, weight;
            public bool latched;
        }
        readonly Foot left = new Foot { goal = AvatarIKGoal.LeftFoot, bone = HumanBodyBones.LeftFoot };
        readonly Foot right = new Foot { goal = AvatarIKGoal.RightFoot, bone = HumanBodyBones.RightFoot };
        Animator animator;
        PlayerMotor motor;
        bool rawPoseReady, calibrated, failedCalibration;
        int selected = -1;
        float previousDirection;
        public bool Calibrated { get { return calibrated; } }
        public Vector3 LeftSoleLocal { get { return left.soleLocal; } }
        public Vector3 RightSoleLocal { get { return right.soleLocal; } }
        public float LeftSupportWeight { get { return left.weight; } }
        public float RightSupportWeight { get { return right.weight; } }

        void Awake() { animator = GetComponent<Animator>(); motor = GetComponentInParent<PlayerMotor>(); }
        public void Bind(PlayerMotor owner) { motor = owner; }
        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || !animator || !animator.isHuman || !motor) return;
            ReadAnimatedFoot(left); ReadAnimatedFoot(right); rawPoseReady = true;
            float dt = Mathf.Min(Time.deltaTime, .06f);
            var current = animator.GetCurrentAnimatorStateInfo(0);
            var next = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : current;
            bool turnState = next.IsName("Turn") || current.IsName("Turn");
            bool eligible = calibrated && motor.TurningInPlace && motor.IsGrounded && motor.ActualPlanarSpeed < .15f && turnState;
            int desired = -1;
            if (eligible)
            {
                // The actual clip clock (including its crossfade) owns support timing.
                float phase = Mathf.Repeat((next.IsName("Turn") ? next : current).normalizedTime, 1);
                float direction = animator.GetFloat("Turn");
                // Unmirrored: left swings during .08-.44, right during .54-.90.
                bool leftSupport = phase >= .44f && phase < .94f;
                if (direction > 0) leftSupport = !leftSupport;
                desired = leftSupport ? 0 : 1;
                if (previousDirection * direction < 0) { left.latched = false; right.latched = false; }
                previousDirection = direction;
            }
            if (desired != selected)
            {
                if (desired == 0) left.latched = false;
                if (desired == 1) right.latched = false;
                selected = desired;
            }
            ApplyFoot(left, desired == 0, dt);
            ApplyFoot(right, desired == 1, dt);
        }
        void ReadAnimatedFoot(Foot foot)
        {
            foot.rawPosition = animator.GetIKPosition(foot.goal);
            foot.rawRotation = animator.GetIKRotation(foot.goal);
        }
        void ApplyFoot(Foot foot, bool support, float dt)
        {
            Vector3 animatedSole = foot.rawPosition + foot.rawRotation * foot.soleLocal;
            if (support && !foot.latched)
            {
                RaycastHit ground;
                if (Physics.Raycast(animatedSole + Vector3.up * .18f, Vector3.down, out ground, .32f, motor.groundMask, QueryTriggerInteraction.Ignore)
                    && Vector3.Angle(ground.normal, Vector3.up) < 35)
                {
                    float soleGap = animatedSole.y - foot.bottomBandHeight - ground.point.y;
                    // A raised shoe is still swinging. Wait for real animation contact rather than pulling it down.
                    if (soleGap >= -.025f && soleGap <= .018f)
                    {
                        foot.anchor = animatedSole;
                        foot.anchor.y = ground.point.y + foot.bottomBandHeight + .002f;
                        foot.anchorRotation = foot.rawRotation; foot.latched = true;
                    }
                }
            }
            float horizontalError = new Vector2(animatedSole.x-foot.anchor.x, animatedSole.z-foot.anchor.z).magnitude;
            bool supported = support && foot.latched && horizontalError < .15f;
            float target = supported ? 1 : 0;
            foot.weight = Mathf.MoveTowards(foot.weight, target, dt / (supported ? .07f : .08f));
            if (foot.weight <= .0001f) { if (!support) foot.latched = false; animator.SetIKPositionWeight(foot.goal, 0); animator.SetIKRotationWeight(foot.goal, 0); return; }
            // Allow a small pivot when the body turns beyond the comfortable ankle range.
            Quaternion plantedRotation = Quaternion.RotateTowards(foot.rawRotation, foot.anchorRotation, 35);
            Vector3 plantedPosition = foot.anchor - plantedRotation * foot.soleLocal;
            // Returning to locomotion releases the foot over a few frames, without delaying input.
            animator.SetIKPositionWeight(foot.goal, foot.weight);
            animator.SetIKRotationWeight(foot.goal, foot.weight * .85f);
            animator.SetIKPosition(foot.goal, plantedPosition);
            animator.SetIKRotation(foot.goal, plantedRotation);
        }
        void LateUpdate()
        {
            if (calibrated || failedCalibration || !rawPoseReady || !motor || !animator || !animator.isHuman) return;
            if (!motor.IsGrounded || motor.ActualPlanarSpeed > .025f || motor.TurningInPlace || animator.IsInTransition(0)) return;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName("Locomotion") || animator.GetFloat("Speed") > .03f) return;
            var leftBone = animator.GetBoneTransform(left.bone); var rightBone = animator.GetBoneTransform(right.bone);
            if (!leftBone || !rightBone) { failedCalibration = true; return; }
            var leftPoints = new List<Vector3>(); var rightPoints = new List<Vector3>();
            var baked = new Mesh();
            try
            {
                foreach (var renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    bool shoe = renderer.name.IndexOf("shoe", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!shoe) foreach (var material in renderer.sharedMaterials)
                        if (material && material.name.IndexOf("shoe", System.StringComparison.OrdinalIgnoreCase) >= 0) { shoe = true; break; }
                    if (!shoe || !renderer.sharedMesh) continue;
                    // Compensate the imported renderer scale before applying localToWorld below.
                    renderer.BakeMesh(baked, true);
                    foreach (Vector3 vertex in baked.vertices)
                    {
                        Vector3 p = renderer.transform.TransformPoint(vertex);
                        if ((p-leftBone.position).sqrMagnitude <= (p-rightBone.position).sqrMagnitude) leftPoints.Add(p); else rightPoints.Add(p);
                    }
                }
                calibrated = Calibrate(left, leftPoints) && Calibrate(right, rightPoints);
                failedCalibration = !calibrated;
                if (!calibrated) Debug.LogWarning("Turn shoe support unavailable: actual sole calibration could not be established.");
            }
            finally { Destroy(baked); }
        }
        static bool Calibrate(Foot foot, List<Vector3> points)
        {
            if (points.Count < 4) return false;
            float minimum = float.PositiveInfinity;
            foreach (Vector3 p in points) minimum = Mathf.Min(minimum, p.y);
            Vector3 center = Vector3.zero; int count = 0;
            foreach (Vector3 p in points) if (p.y <= minimum + .008f) { center += p; count++; }
            if (count < 3) return false;
            center /= count;
            foot.soleLocal = Quaternion.Inverse(foot.rawRotation) * (center - foot.rawPosition);
            foot.bottomBandHeight = center.y - minimum;
            // Reject unexpected assets rather than guessing from the ankle bone.
            return foot.soleLocal.magnitude > .005f && foot.soleLocal.magnitude < .3f;
        }
        void OnDisable()
        {
            selected = -1; left.weight = right.weight = 0; left.latched = right.latched = false;
        }
    }
}