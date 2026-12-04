using UnityEngine;
namespace SecondPerson.UnityRuntime
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        public Transform visual;
        public Animator animator;
        public float walkSpeed=1.4f, fastSpeed=3.2f, turnSpeed=420f;
        public LayerMask groundMask=1;
        [Header("Visual ground fit")]
        [Tooltip("Offsets only the visual model to compensate for CharacterController skin clearance. Collision and saved world positions are unchanged.")]
        [Range(-.1f,.1f)] public float visualGroundOffset=-.025f;
        [Header("Grounded locomotion")]
        public float acceleration=3.8f,deceleration=5.6f,turnSmoothTime=.12f;
        public float gravity=9.81f,terminalSpeed=25f,groundStickSpeed=2.5f;
        public float stepLength=.6533f,runStepLength=.96f,runAcceleration=4.8f,runDeceleration=7.2f,fallRecoveryDistance=3f;
        [Header("Planted turning")]
        public float turnInPlaceSpeed=240f,turnEnterAngle=65f,turnExitAngle=30f;
        public float turnCycleSeconds=.6f,turnMinimumTime=.26f;
        CharacterController controller;
        Vector3 planarVelocity;
        float falling,stepDistance,yawVelocity,configuredStepOffset,stationaryTime;
        string currentPose;
        bool movingLastFrame,turningInPlace;
        float turnElapsed,turnDirection=-1;
        public bool TurningInPlace {get{return turningInPlace;}}
        public Vector3 ActualVelocity {get;private set;}
        public Vector3 SafePosition {get;private set;}
        public bool IsGrounded {get;private set;}
        public float ActualPlanarSpeed {get;private set;}
        public float TurnRate {get;private set;}
        public bool IsSprinting {get{return ActualPlanarSpeed>walkSpeed+.35f;}}
        public System.Action Footstep;
        void Awake()
        {
            controller=GetComponent<CharacterController>();configuredStepOffset=Mathf.Clamp(controller.stepOffset,0,.22f);
            controller.minMoveDistance=0;SafePosition=transform.position;
            // The imported shoes rest near model Y=0; the capsule stops above the floor by its skin width.
            // Fit the child visual once, before shoe calibration. Never offset the controller root.
            if(visual && visual!=transform)visual.localPosition+=Vector3.up*visualGroundOffset;
            if(animator)
            {
                animator.applyRootMotion=false;
                var support=animator.GetComponent<TurnFootSupport>();
                if(!support) support=animator.gameObject.AddComponent<TurnFootSupport>();
                support.Bind(this);
            }
        }
        bool Ground(out RaycastHit hit)
        {
            Vector3 origin=transform.TransformPoint(controller.center)+Vector3.down*(controller.height*.5f-controller.radius)+Vector3.up*.05f;
            return Physics.SphereCast(origin,controller.radius*.9f,Vector3.down,out hit,.05f+controller.skinWidth+.12f,groundMask,QueryTriggerInteraction.Ignore)
                && Vector3.Angle(hit.normal,Vector3.up)<=controller.slopeLimit;
        }
        public void Tick(Vector2 move,float cameraYaw,bool fast,bool allowInput)
        {
            if(!controller||!controller.enabled)return;
            float elapsed=Time.deltaTime;
            if(!allowInput){planarVelocity=Vector3.zero;stepDistance=0;movingLastFrame=false;turningInPlace=false;turnElapsed=0;}
            if(elapsed<=0){ActualVelocity=Vector3.zero;ActualPlanarSpeed=0;return;}
            float dt=Mathf.Min(elapsed,.06f);
            Vector3 wish=allowInput?Quaternion.Euler(0,cameraYaw,0)*new Vector3(move.x,0,move.y):Vector3.zero;
            wish=Vector3.ClampMagnitude(wish,1);if(wish.sqrMagnitude<.0064f)wish=Vector3.zero;
            float speed=planarVelocity.magnitude;
            bool hasWish=wish.sqrMagnitude>0;
            float signedAngle=visual&&hasWish?Vector3.SignedAngle(visual.forward,wish,Vector3.up):0;
            float angle=Mathf.Abs(signedAngle);
            // A stopped body makes a supported turn. Do not abort the foot exchange as
            // soon as the first few centimetres of desired velocity appear.
            if(allowInput&&!turningInPlace&&hasWish&&speed<.18f&&angle>turnEnterAngle)
            {
                turningInPlace=true;turnElapsed=0;yawVelocity=0;
                turnDirection=signedAngle<0?-1:1;
            }
            if(turningInPlace)
            {
                turnElapsed+=dt;
                if(hasWish&&angle>turnExitAngle&&Mathf.Abs(signedAngle)>5&&TurnFootIsDown())turnDirection=signedAngle<0?-1:1;
                if(turnElapsed>=turnMinimumTime&&TurnFootIsDown()&&(!hasWish||angle<turnExitAngle))turningInPlace=false;
            }
            // Brake before reversing; let the body turn before the next forward step.
            bool reversing=speed>.18f&&wish.sqrMagnitude>0&&Vector3.Dot(planarVelocity.normalized,wish.normalized)<-.35f;
            float alignment=Mathf.SmoothStep(0,1,Mathf.InverseLerp(145,25,angle));
            float wantedSpeed=(fast?fastSpeed:walkSpeed)*wish.magnitude*alignment;
            Vector3 target=reversing||turningInPlace?Vector3.zero:(wish.sqrMagnitude>0?wish.normalized*wantedSpeed:Vector3.zero);
            float brake=Mathf.Lerp(deceleration,runDeceleration,Mathf.InverseLerp(walkSpeed,fastSpeed,speed));
            float gain=fast?runAcceleration:acceleration;
            planarVelocity=Vector3.MoveTowards(planarVelocity,target,(target.magnitude<speed?brake:gain)*dt);
            Vector3 facing=turningInPlace?wish:(planarVelocity.magnitude>.18f?planarVelocity.normalized:wish);
            if(visual&&facing.sqrMagnitude>.001f)
            {
                float oldYaw=visual.eulerAngles.y;
                float next=Mathf.SmoothDampAngle(oldYaw,Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg,ref yawVelocity,turnSmoothTime,turningInPlace?turnInPlaceSpeed:turnSpeed,dt);
                visual.rotation=Quaternion.Euler(0,next,0);TurnRate=Mathf.DeltaAngle(oldYaw,next)/elapsed;
            }
            else{yawVelocity=0;TurnRate=0;}
            RaycastHit floor;bool groundedBefore=controller.isGrounded||Ground(out floor);
            controller.stepOffset=groundedBefore?configuredStepOffset:0;
            if(groundedBefore&&falling<=0)falling=-groundStickSpeed;else falling=Mathf.Max(falling-gravity*dt,-terminalSpeed);
            Vector3 before=transform.position;
            CollisionFlags flags=controller.Move((planarVelocity+Vector3.up*falling)*dt);
            ActualVelocity=(transform.position-before)/elapsed;
            Vector3 actual=new Vector3(ActualVelocity.x,0,ActualVelocity.z);ActualPlanarSpeed=actual.magnitude;
            IsGrounded=(flags&CollisionFlags.Below)!=0||Ground(out floor);
            if((flags&CollisionFlags.Above)!=0&&falling>0)falling=0;
            if((flags&CollisionFlags.Sides)!=0)planarVelocity=actual;
            if(ActualPlanarSpeed<.025f&&wish.sqrMagnitude==0)planarVelocity=Vector3.zero;
            if(animator)
            {
                bool blocked=wish.sqrMagnitude>0&&ActualPlanarSpeed<.035f;
                animator.SetFloat("Speed",blocked?0:ActualPlanarSpeed,blocked?.015f:.045f,elapsed);
                // The Turn state's signed blend now chooses left/right leading feet.
                // Preserve its sign while settling a released key; zero would blend
                // opposite feet together halfway through the supporting step.
                animator.SetFloat("Turn",turnDirection);
                if(allowInput)SetMovementPose(turningInPlace);
            }
            bool moving=IsGrounded&&ActualPlanarSpeed>.10f;
            if(moving)
            {
                float stride=Mathf.Lerp(stepLength,runStepLength,Mathf.InverseLerp(walkSpeed,fastSpeed,ActualPlanarSpeed));
                if(!movingLastFrame&&stationaryTime>.15f)stepDistance=stride*.5f;
                stepDistance+=actual.magnitude*elapsed;
                if(stepDistance>=stride){stepDistance%=stride;if(Footstep!=null)Footstep();}
                stationaryTime=0;
            }
            else{stationaryTime+=elapsed;if(stationaryTime>.2f)stepDistance=0;}
            movingLastFrame=moving;
            // Require support under the center before recording a fall-recovery position.
            if(IsGrounded&&Mathf.Abs(ActualVelocity.y)<1.2f&&Physics.Raycast(transform.position+Vector3.up*.2f,Vector3.down,out floor,.45f,groundMask,QueryTriggerInteraction.Ignore)
                &&Vector3.Angle(floor.normal,Vector3.up)<=controller.slopeLimit)SafePosition=transform.position;
            if(transform.position.y<SafePosition.y-fallRecoveryDistance)Teleport(SafePosition);
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if(hit.normal.y>.6f)return;
            Vector3 normal=hit.normal;normal.y=0;normal.Normalize();float inward=Vector3.Dot(planarVelocity,normal);
            if(inward<0)planarVelocity-=normal*inward;
        }
        public void Teleport(Vector3 point)
        {
            if(!controller)controller=GetComponent<CharacterController>();
            controller.enabled=false;transform.position=point;controller.enabled=true;
            planarVelocity=Vector3.zero;falling=0;stepDistance=0;yawVelocity=0;stationaryTime=0;movingLastFrame=false;
            ActualVelocity=Vector3.zero;ActualPlanarSpeed=0;SafePosition=point;IsGrounded=false;turningInPlace=false;turnElapsed=0;
            if(animator){animator.SetFloat("Speed",0);animator.SetFloat("Turn",0);}SetPose("Locomotion",true);
        }
        bool TurnFootIsDown()
        {
            // Authored .6 s Turn: left foot down by .26, right by .56.
            // These support windows are animation timing, not a physical foot lock.
            float phase=Mathf.Repeat(turnElapsed/Mathf.Max(.1f,turnCycleSeconds),1);
            return (phase>=.433f&&phase<=.566f)||phase>=.933f||phase<=.066f;
        }
        void SetMovementPose(bool turn)
        {
            string stateName=turn?"Turn":"Locomotion";
            if(currentPose==stateName)return;
            int hash=Animator.StringToHash("Base Layer."+stateName);
            if(!animator.HasState(0,hash))return;
            if(turn)animator.CrossFadeInFixedTime(hash,.075f,0,0);
            else if(currentPose=="Turn")
            {
                // Walk phase 0 plants the left heel, .5 plants the right heel.
                // Match the most recently landed turn foot instead of always
                // restarting the same leading foot after every small turn.
                float phase=Mathf.Repeat(turnElapsed/Mathf.Max(.1f,turnCycleSeconds),1);
                bool firstFootLanded=phase>=.433f&&phase<.933f;
                bool leftLanded=(turnDirection<0)==firstFootLanded;
                var state=animator.GetCurrentAnimatorStateInfo(0);
                animator.CrossFade(hash,.10f/Mathf.Max(.1f,state.length),0,leftLanded?0:.5f,0);
            }
            else animator.CrossFadeInFixedTime(hash,.15f,0);
            currentPose=stateName;
        }
        public void SetPose(string stateName,bool force=false)
        {
            if(stateName!="Turn"){turningInPlace=false;turnElapsed=0;}
            if(!animator||(!force&&currentPose==stateName))return;int hash=Animator.StringToHash("Base Layer."+stateName);
            if(!animator.HasState(0,hash))return;currentPose=stateName;animator.CrossFadeInFixedTime(hash,.15f,0);
        }
        public void Face(Vector3 target)
        {
            if(!visual)return;Vector3 d=target-visual.position;d.y=0;
            if(d.sqrMagnitude>.01f)visual.rotation=Quaternion.RotateTowards(visual.rotation,Quaternion.LookRotation(d),turnSpeed*Time.deltaTime);
        }
    }
}


