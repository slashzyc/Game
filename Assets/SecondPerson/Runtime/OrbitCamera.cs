using UnityEngine;
using UnityEngine.Rendering;
namespace SecondPerson.UnityRuntime
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Transform player,shotTarget;
        public float yaw=15f,pitch=20f,sensitivity=.09f,distance=3.05f;
        public float pivotHeight=1.42f,shoulderOffset=1.0f;
        public float defaultPitch=20f;
        public LayerMask obstructionMask=1;
        public bool cinematic;
        public Vector3 cinematicPosition,cinematicLookAt;
        public float collisionRadius=.20f,collisionPadding=.06f,returnSmoothTime=.16f;
        public float bodyHideRadius=.46f,bodyRestoreRadius=.62f;
        Vector3 smoothVelocity;
        bool snap=true,previousCinematic,actorSuppressed;
        float shoulderSide=1,shoulderSwitchCooldown;
        Camera output;
        Transform rendererRoot;
        Renderer[] actorRenderers;
        ShadowCastingMode[] actorShadowModes;
        readonly RaycastHit[] hits=new RaycastHit[24];
        public float ResolvedDistance {get;private set;}
        public bool Obstructed {get;private set;}
        public bool LocalActorHidden {get;private set;}
        public float ShoulderSide {get{return shoulderSide;}}
        void Awake(){output=Camera.main;}
        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
            RenderPipelineManager.endCameraRendering+=AfterCamera;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            RenderPipelineManager.endCameraRendering-=AfterCamera;
            RestoreActor();LocalActorHidden=false;
        }
        void RestoreActor()
        {
            if(!actorSuppressed)return;
            for(int i=0;i<actorRenderers.Length;i++)if(actorRenderers[i])actorRenderers[i].shadowCastingMode=actorShadowModes[i];
            actorSuppressed=false;
        }
        void BeforeCamera(ScriptableRenderContext context,Camera camera)
        {
            // Restore before any other camera (preview / Scene View) can see the temporary mode.
            RestoreActor();
            if(!output)output=Camera.main;
            if(camera!=output||!player)return;
            Vector3 offset=camera.transform.position-player.position;
            Vector3 closest=player.position+Vector3.up*Mathf.Clamp(offset.y,.15f,1.8f);
            float distanceToBody=Vector3.Distance(camera.transform.position,closest);
            LocalActorHidden=distanceToBody<(LocalActorHidden?bodyRestoreRadius:bodyHideRadius);
            if(!LocalActorHidden)return;
            var motor=player.GetComponent<PlayerMotor>();Transform visual=motor&&motor.visual?motor.visual:player;
            if(rendererRoot!=visual||actorRenderers==null)
            {
                rendererRoot=visual;actorRenderers=visual.GetComponentsInChildren<Renderer>(true);
                actorShadowModes=new ShadowCastingMode[actorRenderers.Length];
            }
            for(int i=0;i<actorRenderers.Length;i++)
            {
                if(!actorRenderers[i])continue;
                actorShadowModes[i]=actorRenderers[i].shadowCastingMode;
                actorRenderers[i].shadowCastingMode=ShadowCastingMode.ShadowsOnly;
            }
            actorSuppressed=true;
        }
        void AfterCamera(ScriptableRenderContext context,Camera camera){RestoreActor();}
        public void Look(Vector2 delta)
        {
            // Mouse delta is accumulated per frame already; dt would make sensitivity frame-rate dependent.
            float gain=sensitivity*GamePreferences.LookSensitivity;
            yaw=Mathf.Repeat(yaw+delta.x*gain,360);
            pitch=Mathf.Clamp(pitch+delta.y*gain*(GamePreferences.InvertLookY?1:-1),-18,48);
        }
        // Returning from a menu or a cinematic preserves the player's chosen view.
        public void ResetView(){snap=true;cinematic=false;smoothVelocity=Vector3.zero;}
        public void RecenterView()
        {
            if(player)
            {
                var motor=player.GetComponent<PlayerMotor>();
                Transform heading=motor&&motor.visual?motor.visual:player;
                yaw=heading.eulerAngles.y;
            }
            pitch=Mathf.Clamp(defaultPitch,-18,48);
            shoulderSide=1;shoulderSwitchCooldown=.45f;
            ResetView();
        }
        float Radius()
        {
            if(!output)output=Camera.main;if(!output)return collisionRadius;
            float h=Mathf.Tan(output.fieldOfView*.5f*Mathf.Deg2Rad)*output.nearClipPlane;
            return Mathf.Clamp(Mathf.Max(collisionRadius,h*Mathf.Sqrt(1+output.aspect*output.aspect)+.025f),collisionRadius,.38f);
        }
        Vector3 Resolve(Vector3 pivot,Vector3 desired,float radius,out bool blocked)
        {
            Vector3 delta=desired-pivot;float length=delta.magnitude;blocked=false;if(length<.001f)return desired;
            int count=Physics.SphereCastNonAlloc(pivot,radius,delta/length,hits,length,obstructionMask,QueryTriggerInteraction.Ignore);
            float nearest=length;
            for(int i=0;i<count;i++)
            {
                if(!hits[i].collider||hits[i].collider.transform==player||hits[i].collider.transform.IsChildOf(player))continue;
                nearest=Mathf.Min(nearest,Mathf.Max(.03f,hits[i].distance-collisionPadding));
            }
            blocked=nearest<length-.001f;
            return pivot+delta/length*nearest;
        }
        void LateUpdate()
        {
            if(!player)return;
            if(previousCinematic!=cinematic){snap=true;smoothVelocity=Vector3.zero;previousCinematic=cinematic;}
            shoulderSwitchCooldown=Mathf.Max(0,shoulderSwitchCooldown-Time.unscaledDeltaTime);
            Vector3 pivot=player.position+Vector3.up*pivotHeight;
            Quaternion rotation=Quaternion.Euler(pitch,yaw,0);
            Vector3 wanted=pivot+rotation*new Vector3(shoulderSide*shoulderOffset,.08f,-distance);
            Vector3 look=pivot+rotation*(Vector3.forward*.65f+Vector3.right*(shoulderSide*shoulderOffset*.65f));
            if(cinematic){wanted=cinematicPosition;look=cinematicLookAt;pivot=look;}
            float radius=Radius();bool wantedBlocked;
            wanted=Resolve(pivot,wanted,radius,out wantedBlocked);
            if(!cinematic&&shoulderSwitchCooldown<=0&&(wantedBlocked||shoulderSide<0))
            {
                Vector3 alternate=pivot+rotation*new Vector3(-shoulderSide*shoulderOffset,.08f,-distance);
                bool alternateBlocked;alternate=Resolve(pivot,alternate,radius,out alternateBlocked);
                float currentLength=Vector3.Distance(pivot,wanted),alternateLength=Vector3.Distance(pivot,alternate);
                if(alternateLength>currentLength+.45f||(shoulderSide<0&&!alternateBlocked&&alternateLength>=distance))
                {
                    shoulderSide=-shoulderSide;wanted=alternate;wantedBlocked=alternateBlocked;shoulderSwitchCooldown=.45f;
                }
            }
            Obstructed=wantedBlocked;
            Vector3 position;
            // Snap inward before contact, but damp the release after clearing a doorway.
            if(snap||Vector3.Distance(pivot,wanted)<Vector3.Distance(pivot,transform.position)){position=wanted;smoothVelocity=Vector3.zero;}
            else position=Vector3.SmoothDamp(transform.position,wanted,ref smoothVelocity,returnSmoothTime,Mathf.Infinity,Time.unscaledDeltaTime);
            bool interpolationBlocked;Vector3 safe=Resolve(pivot,position,radius,out interpolationBlocked);Obstructed|=interpolationBlocked;
            if((safe-position).sqrMagnitude>.00001f)smoothVelocity=Vector3.zero;
            transform.position=safe;ResolvedDistance=Vector3.Distance(pivot,safe);
            Vector3 facing=look-safe;if(facing.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(facing,Vector3.up);
            snap=false;
        }
    }
}
