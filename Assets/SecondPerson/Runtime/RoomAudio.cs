using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    public sealed class RoomAudio : MonoBehaviour
    {
        public AudioSource effects, ambience;
        public AudioClip footstep, footstepSoft, footstepWood, paper, equipment, confirm, door;
        public float MasterVolume { get; private set; } = 1;
        public float AmbienceVolume { get; private set; } = .6f;
        AudioSource steps, worldEffects;
        Transform listener;
        int stepNumber;

        void Awake()
        {
            MasterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("audio.master",1));
            AmbienceVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("audio.ambience",.6f));
            ApplyVolumes();
        }
        void Start()
        {
            var session=GetComponent<LabSession>();
            listener=session && session.player ? session.player.transform : transform;
            var feet=new GameObject("脚步声"); feet.transform.SetParent(listener,false);
            feet.transform.localPosition=Vector3.up*.08f;
            steps=feet.AddComponent<AudioSource>(); steps.playOnAwake=false; steps.spatialBlend=1;
            steps.minDistance=1; steps.maxDistance=8; steps.rolloffMode=AudioRolloffMode.Linear; steps.dopplerLevel=0;
            var world=new GameObject("物件操作声"); world.transform.SetParent(transform,false);
            worldEffects=world.AddComponent<AudioSource>(); worldEffects.playOnAwake=false; worldEffects.spatialBlend=1;
            worldEffects.minDistance=1.5f; worldEffects.maxDistance=12; worldEffects.dopplerLevel=0;
            ApplyVolumes();
        }
        public void SetVolume(float master,float room)
        {
            MasterVolume=Mathf.Clamp01(master); AmbienceVolume=Mathf.Clamp01(room);
            PlayerPrefs.SetFloat("audio.master",MasterVolume); PlayerPrefs.SetFloat("audio.ambience",AmbienceVolume);
            ApplyVolumes();
        }
        void ApplyVolumes()
        {
            if(effects) effects.volume=MasterVolume;
            if(ambience) ambience.volume=MasterVolume*AmbienceVolume;
            if(steps) steps.volume=MasterVolume;
            if(worldEffects) worldEffects.volume=MasterVolume;
        }
        public void Step()
        {
            var source=steps?steps:effects;
            if(!source) return;
            AudioClip clip=footstepSoft?footstepSoft:footstep;
            if(listener && Physics.Raycast(listener.position+Vector3.up*.25f,Vector3.down,out var hit,1,~(1<<8),QueryTriggerInteraction.Ignore))
            {
                string name=hit.collider.name;
                if(footstepWood && (name.Contains("木") || name.Contains("Wood") || name.Contains("Office"))) clip=footstepWood;
            }
            source.pitch=(++stepNumber%2==0)?.96f:1.035f;
            if(clip) source.PlayOneShot(clip,.48f);
        }
        public void Play(AudioClip clip)
        {
            if(!effects || !clip) return;
            effects.pitch=1; effects.PlayOneShot(clip,.42f);
        }
        public void PlayAt(AudioClip clip,Vector3 point)
        {
            if(!clip) return;
            if(!worldEffects) { Play(clip); return; }
            worldEffects.transform.position=point; worldEffects.pitch=1;
            worldEffects.PlayOneShot(clip,.55f);
        }
    }
}
