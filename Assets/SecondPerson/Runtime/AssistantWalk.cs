using UnityEngine;
namespace SecondPerson.UnityRuntime
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class AssistantWalk : MonoBehaviour
    {
        public LabSession session;
        public Transform player;
        public Animator animator;
        public Vector3[] waypoints;
        public float speed=.85f,acceleration=1.9f,deceleration=3.2f;
        CharacterController motor;
        int destination;
        float dwell=5,blockedFor,falling,yawVelocity;
        Vector3 velocity;
        public float ActualSpeed {get;private set;}
        readonly RaycastHit[] hits=new RaycastHit[12];
        void Awake(){motor=GetComponent<CharacterController>();if(animator)animator.applyRootMotion=false;}
        bool Blocked(Vector3 direction)
        {
            int count=Physics.CapsuleCastNonAlloc(transform.position+Vector3.up*.3f,transform.position+Vector3.up*1.4f,.24f,direction,hits,.42f,1|(1<<8),QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(hits[i].collider&&hits[i].collider.transform!=transform&&!hits[i].collider.transform.IsChildOf(transform))return true;
            return false;
        }
        void Update()
        {
            if(!session||!animator||waypoints==null||waypoints.Length<2)return;
            float elapsed=Time.deltaTime;if(elapsed<=0){velocity=Vector3.zero;return;}
            float dt=Mathf.Min(elapsed,.06f);bool modal=session.Phase!=InputPhase.Explore;
            Vector3 toPlayer=player?player.position-transform.position:Vector3.one*100;toPlayer.y=0;
            bool yieldToPlayer=toPlayer.magnitude<1.25f;Vector3 target=Vector3.zero;
            if(!modal&&!yieldToPlayer&&dwell<=0)
            {
                Vector3 delta=waypoints[destination]-transform.position;delta.y=0;
                if(delta.magnitude<.12f){destination=(destination+1)%waypoints.Length;dwell=5;}
                else
                {
                    Vector3 direction=delta.normalized;float yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
                    float angle=Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y,yaw));
                    transform.rotation=Quaternion.Euler(0,Mathf.SmoothDampAngle(transform.eulerAngles.y,yaw,ref yawVelocity,.18f,150,dt),0);
                    float arrival=Mathf.Sqrt(2*deceleration*Mathf.Max(0,delta.magnitude-.08f));
                    if(!Blocked(direction))target=direction*Mathf.Min(speed,arrival)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(135,20,angle));
                }
            }
            if(modal){velocity=Vector3.zero;yawVelocity=0;}
            else velocity=Vector3.MoveTowards(velocity,target,(target.magnitude<velocity.magnitude?deceleration:acceleration)*dt);
            if(!modal&&!yieldToPlayer)dwell-=dt;
            if(motor.isGrounded&&falling<=0)falling=-2.5f;else falling=Mathf.Max(falling-9.81f*dt,-25);
            Vector3 before=transform.position;var flags=motor.Move((velocity+Vector3.up*falling)*dt);
            Vector3 displacement=transform.position-before;displacement.y=0;ActualSpeed=displacement.magnitude/elapsed;
            if((flags&CollisionFlags.Sides)!=0)velocity=displacement/elapsed;
            animator.SetFloat("Speed",ActualSpeed,ActualSpeed<.04f?.02f:.06f,elapsed);
            // A nearby player pauses the route; only a world obstruction ages its retry timer.
            if(!modal&&!yieldToPlayer&&dwell<=0&&ActualSpeed<.04f)blockedFor+=elapsed;else blockedFor=0;
            if(blockedFor>2.5f){destination=(destination+1)%waypoints.Length;blockedFor=0;dwell=1;velocity=Vector3.zero;}
        }
    }
}

