using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using SecondPerson.UnityRuntime;

// Read-only mesh observation. Never queues input, moves a body, adjusts IK, or changes story state.
public static class MotionContactTrace
{
    sealed class Shoe
    {
        public SkinnedMeshRenderer renderer;
        public Mesh baked;
        public float? bakeCpuMaximumResidual;
        public string cpuCheckStatus;
        public int[] left, right, leftSole, rightSole;
    }
    sealed class SkinSource { public Vector3[] vertices; public BoneWeight[] weights; public Matrix4x4[] poses; }
    static readonly Dictionary<int, SkinSource> skinSources = new Dictionary<int, SkinSource>();
    // Synchronous Editor-CLI preparation only: never changes mesh import readability.
    public static object Ready()
    {
        var session=UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if(!session || !session.player || !session.player.animator) throw new InvalidOperationException("A running chapter is required.");
        var cached=new List<object>();
        foreach(var renderer in session.player.animator.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(!renderer.sharedMesh || !(renderer.name.IndexOf("shoe",StringComparison.OrdinalIgnoreCase)>=0 || renderer.sharedMaterials.Any(m=>m && m.name.IndexOf("shoe",StringComparison.OrdinalIgnoreCase)>=0))) continue;
            var source=ReadSource(renderer.sharedMesh);skinSources[renderer.sharedMesh.GetInstanceID()]=source;
            cached.Add(new{name=renderer.name,meshId=renderer.sharedMesh.GetInstanceID(),vertices=source.vertices.Length});
        }
        return new {cached,scope="Read-only source arrays cached in this loaded diagnostic type. Call Run from the same type instance; no importer or scene changes."};
    }
    static SkinSource ReadSource(Mesh mesh)
    {
        var source=new SkinSource{vertices=mesh.vertices,weights=mesh.boneWeights,poses=mesh.bindposes};
        if(source.vertices.Length!=mesh.vertexCount || source.weights.Length!=mesh.vertexCount) throw new InvalidOperationException("Source arrays unavailable; call Ready synchronously through Editor CLI first.");
        return source;
    }
    static float[] XYZ(Vector3 p) { return new[] { p.x, p.y, p.z }; }
    static Vector3 Mean(Vector3[] vertices, int[] indices, Transform transform)
    {
        Vector3 sum = Vector3.zero;
        foreach (int i in indices) sum += transform.TransformPoint(vertices[i]);
        return indices.Length == 0 ? transform.position : sum / indices.Length;
    }
    static int[] InitialSole(Vector3[] vertices, int[] indices, Transform transform)
    {
        if (indices.Length == 0) return new int[0];
        float low = indices.Min(i => transform.TransformPoint(vertices[i]).y);
        return indices.Where(i => transform.TransformPoint(vertices[i]).y <= low + .008f).ToArray();
    }
    static object Foot(Shoe shoe, Vector3[] vertices, int[] whole, int[] anchors, Transform ankle, LayerMask mask)
    {
        if (whole.Length == 0 || !ankle) return null;
        Vector3 center = Mean(vertices, anchors, shoe.renderer.transform);
        float minimum = whole.Min(i => shoe.renderer.transform.TransformPoint(vertices[i]).y);
        float maximum = whole.Max(i => shoe.renderer.transform.TransformPoint(vertices[i]).y);
        RaycastHit ground;
        bool supported = Physics.Raycast(center + Vector3.up * .35f, Vector3.down, out ground, .9f, mask, QueryTriggerInteraction.Ignore);
        return new {
            ankle = XYZ(ankle.position), ankleToLowestMeshY = ankle.position.y - minimum,
            shoeLowestY = minimum, shoeHighestY = maximum, stableInitialSoleCenter = XYZ(center),
            stableInitialSoleVertices = anchors.Length, totalShoeVertices = whole.Length,
            groundHit = supported, groundY = supported ? (float?)ground.point.y : null,
            lowestMeshGroundGap = supported ? (float?)(minimum - ground.point.y) : null,
            initialSoleCenterGroundGap = supported ? (float?)(center.y - ground.point.y) : null,
            groundNormal = supported ? XYZ(ground.normal) : null,
            groundObject = supported ? ground.collider.name : null
        };
    }
    static float? VerifyBakeWorld(SkinnedMeshRenderer renderer, Vector3[] baked)
    {
        var mesh = renderer.sharedMesh;
        if(!skinSources.TryGetValue(mesh.GetInstanceID(),out var source))
        {
            if(!mesh.isReadable)return null; // No forbidden source accessor or console error during PlayerLoop sampling.
            source=ReadSource(mesh);skinSources[mesh.GetInstanceID()]=source;
        }
        var vertices = source.vertices; var weights = source.weights;
        var poses = source.poses; var bones = renderer.bones; float maximum = 0;
        if (vertices.Length != baked.Length || weights.Length != vertices.Length) throw new InvalidOperationException("Shoe skinning source dimensions differ.");
        for (int i = 0; i < vertices.Length; i += Mathf.Max(1, vertices.Length / 40))
        {
            var w=weights[i]; var indices=new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3}; var values=new[]{w.weight0,w.weight1,w.weight2,w.weight3};
            Vector3 world=Vector3.zero;
            for(int j=0;j<4;j++) if(values[j]>0 && indices[j]>=0 && indices[j]<bones.Length && indices[j]<poses.Length && bones[indices[j]])
                world+=(bones[indices[j]].localToWorldMatrix*poses[indices[j]]).MultiplyPoint3x4(vertices[i])*values[j];
            maximum=Mathf.Max(maximum,Vector3.Distance(world,renderer.transform.TransformPoint(baked[i])));
        }
        return maximum;
    }
    public static async Task<object> Run(float seconds)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Start an owned running session first.");
        if (seconds < .1f || seconds > 40) throw new ArgumentOutOfRangeException("seconds", "Capture .1 to 40 seconds.");
        var session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if (!session || !session.player || !session.player.animator) throw new InvalidOperationException("No current player.");
        var motor = session.player; var animator = motor.animator;
        if (!animator.isHuman || !animator.avatar || !animator.avatar.isValid) throw new InvalidOperationException("Valid humanoid avatar required.");
        if (motor.ActualPlanarSpeed > .03f || !motor.IsGrounded) throw new InvalidOperationException("Begin from normal grounded standing; this only observes the existing pose.");
        var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot); var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        if (!left || !right) throw new InvalidOperationException("Humanoid foot mappings missing.");
        var sources = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.sharedMesh &&
            (r.name.IndexOf("shoe", StringComparison.OrdinalIgnoreCase) >= 0 || r.sharedMaterials.Any(m => m && m.name.IndexOf("shoe", StringComparison.OrdinalIgnoreCase) >= 0))).ToArray();
        if (sources.Length == 0) throw new InvalidOperationException("No explicitly named shoe geometry; refusing to treat ankle bones as soles.");
        var shoes = new List<Shoe>(); var frames = new List<object>();
        try
        {
            foreach (var renderer in sources)
            {
                var shoe = new Shoe { renderer = renderer, baked = new Mesh() };
                shoes.Add(shoe); renderer.BakeMesh(shoe.baked, true); var vertices = shoe.baked.vertices;
                shoe.bakeCpuMaximumResidual = VerifyBakeWorld(renderer, vertices);
                shoe.cpuCheckStatus=shoe.bakeCpuMaximumResidual.HasValue?"verified-against-cached-or-readable-source":"not-repeated-source-unreadable-no-ready-cache";
                if (shoe.bakeCpuMaximumResidual > .001f) throw new InvalidOperationException("Baked shoe world transform disagrees with CPU skinning: " + shoe.bakeCpuMaximumResidual);
                // Initial standing separation only; fixed vertex IDs remain stable throughout the trace.
                var leftIndices = new List<int>(); var rightIndices = new List<int>();
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = renderer.transform.TransformPoint(vertices[i]);
                    if ((p-left.position).sqrMagnitude <= (p-right.position).sqrMagnitude) leftIndices.Add(i); else rightIndices.Add(i);
                }
                shoe.left = leftIndices.ToArray(); shoe.right = rightIndices.ToArray();
                shoe.leftSole = InitialSole(vertices, shoe.left, renderer.transform); shoe.rightSole = InitialSole(vertices, shoe.right, renderer.transform);
            }
            float start = Time.unscaledTime, next = start; int previousFrame = -1;
            DateTime deadline = DateTime.UtcNow.AddSeconds(seconds + 15);
            while (Time.unscaledTime - start <= seconds)
            {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Player frames stopped.");
                if (Time.frameCount != previousFrame && Time.unscaledTime >= next)
                {
                    previousFrame = Time.frameCount; next = Time.unscaledTime + 1f/15;
                    var state = animator.GetCurrentAnimatorStateInfo(0);
                    var support = animator.GetComponent<TurnFootSupport>();
                    var meshes = new List<object>();
                    foreach (var shoe in shoes)
                    {
                        shoe.renderer.BakeMesh(shoe.baked, true); var vertices = shoe.baked.vertices;
                        meshes.Add(new { name=shoe.renderer.name, rendererScale=XYZ(shoe.renderer.transform.lossyScale), bakeCpuMaximumResidual=shoe.bakeCpuMaximumResidual, cpuCheckStatus=shoe.cpuCheckStatus,
                            left=Foot(shoe,vertices,shoe.left,shoe.leftSole,left,motor.groundMask),
                            right=Foot(shoe,vertices,shoe.right,shoe.rightSole,right,motor.groundMask) });
                    }
                    frames.Add(new {
                        frame=Time.frameCount, elapsed=Time.unscaledTime-start, phase=session.Phase.ToString(), focused=Application.isFocused,
                        position=XYZ(motor.transform.position), visualPosition=XYZ(motor.visual.position), visualYaw=motor.visual.eulerAngles.y,
                        actualSpeed=motor.ActualPlanarSpeed, turnRate=motor.TurnRate, turningInPlace=motor.TurningInPlace, grounded=motor.IsGrounded,
                        animationSpeed=animator.GetFloat("Speed"), animationTurn=animator.GetFloat("Turn"), state=state.fullPathHash, normalizedTime=state.normalizedTime,
                        inTransition=animator.IsInTransition(0), contactWeight=session.contact ? session.contact.weight : 0,
                        supportCalibrated=support && support.Calibrated, leftSupport=support ? support.LeftSupportWeight : 0, rightSupport=support ? support.RightSupportWeight : 0,
                        calibratedLeftSole=support ? XYZ(support.LeftSoleLocal) : null, calibratedRightSole=support ? XYZ(support.RightSoleLocal) : null,
                        cameraPosition=XYZ(session.outputCamera.transform.position), cameraForward=XYZ(session.outputCamera.transform.forward), shoes=meshes
                    });
                }
                await Task.Delay(3);
            }
            string directory = Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath), "MotionMesh"); Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,"motion-mesh-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");
            var result = new {
                utc=DateTime.UtcNow.ToString("O"), editor=Application.isEditor, seconds, sampleRateMaximumHz=15,
                avatar=animator.avatar.name, human=animator.isHuman, applyRootMotion=animator.applyRootMotion,
                leftFeetBottomHeight=animator.leftFeetBottomHeight, rightFeetBottomHeight=animator.rightFeetBottomHeight,
                scope="Read-only baked shoe mesh geometry and physics ground rays. BakeMesh(useScale:true) compensates the imported renderer scale before TransformPoint; CPU bone.localToWorld*bindpose weighted skinning is checked only when readable source arrays or a synchronous Ready cache are available. Each shoe reports explicit status; null residual means no repeated CPU check. Initial low 8 mm vertex band is selected from normal standing and tracked by fixed vertex IDs. Foot membership uses nearest ankle only at initialization. Lowest vertex / sole-band movement is not a perceptual pass, a pressure/contact sensor, or a substitute for normal camera footage. Sampling adds CPU work; do not use this trace for performance measurement. No input, state, body, animation, IK or camera changes.",
                frames
            };
            File.WriteAllText(path,JsonConvert.SerializeObject(result,Formatting.Indented));
            return new { path, frameSamples=frames.Count, scope=result.scope };
        }
        finally { foreach(var shoe in shoes) if(shoe.baked) UnityEngine.Object.Destroy(shoe.baked); }
    }
}