using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    [RequireComponent(typeof(Animator))]
    public sealed class ContactAnimation : MonoBehaviour
    {
        public Transform target;
        [Range(0, 1)] public float weight;
        public Transform lookTarget;
        public float forwardLean;
        Animator animator;
        void Awake() { animator = GetComponent<Animator>(); }
        void OnAnimatorIK(int layerIndex)
        {
            if (!animator || !animator.isHuman) return;
            if (target && forwardLean > 0 && weight > 0)
            {
                var spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                if (spine && spine.parent)
                {
                    Quaternion bent = Quaternion.AngleAxis(forwardLean * weight, transform.right) * spine.rotation;
                    animator.SetBoneLocalRotation(HumanBodyBones.Spine, Quaternion.Inverse(spine.parent.rotation) * bent);
                }
            }
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, target ? weight : 0);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, target ? weight : 0);
            if (target)
            {
                animator.SetIKPosition(AvatarIKGoal.RightHand, target.position);
                animator.SetIKRotation(AvatarIKGoal.RightHand, target.rotation);
            }
            animator.SetLookAtWeight(lookTarget ? 0.45f : 0f);
            if (lookTarget) animator.SetLookAtPosition(lookTarget.position);
        }
    }
}
