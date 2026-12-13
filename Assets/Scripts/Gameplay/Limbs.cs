using System.Collections.Generic;
using UnityEngine;

// v0.44: arms and legs for the 3D characters. The character models now carry a skeleton (Hips, Spine, Chest, Head and
// UpperArm/LowerArm/Hand, UpperLeg/LowerLeg/Foot on each side, made by docs/tools/autorig.py). The game already swings the
// hidden block rig's arms and legs (walking, swings, wind-ups, waving, sitting, dying); this puts those swings on the bones,
// then adds what blocks can't do: elbows and knees that bend, feet that stay flat, a chest that twists with the arms, hips
// that turn with the steps and a head that steadies itself. The hand nodes (what a character holds) move to the model's hands.
// Everything is in the character's own frame (+z forward, +y up), so the bones' own axes don't matter.
public class Limbs : MonoBehaviour
{
    class Bone { public Transform t; public Quaternion rest; } // rest: the bone's turn in the frame, in the bind pose
    Bone hips, spine, chest, head;
    readonly Bone[] ua = new Bone[2], la = new Bone[2], ul = new Bone[2], ll = new Bone[2], ft = new Bone[2];
    readonly Transform[] grip = new Transform[2], hand = new Transform[2], blockArm = new Transform[2], blockLeg = new Transform[2];
    readonly Quaternion[] relax = new Quaternion[2], armQ = new Quaternion[2], legQ = new Quaternion[2];
    readonly float[] legPitch = new float[2], knee = new float[2], elbow = new float[2];
    readonly float[] armPitch = new float[2];
    float twist, hipYaw, t;
    bool first = true, ownPose;
    public static readonly string[] BoneNames = { "Hips", "Spine", "Chest", "Head", "UpperArm.L", "LowerArm.L", "Hand.L", "UpperArm.R", "LowerArm.R", "Hand.R",
        "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R" };

    public bool Holding => hand[1] != null;
    public float Elbow(int side) => elbow[side];
    public float Knee(int side) => knee[side];
    public float Twist => twist;

    // model: the character model just placed; frame: the node it hangs off (the puppet); rigRoot: the block rig's root.
    // null when the model has no skeleton (the old one-piece models)
    public static Limbs Attach(Transform model, Transform frame, Transform rigRoot)
    {
        if (model == null || frame == null) return null;
        var map = new Dictionary<string, Transform>();
        foreach (var tr in model.GetComponentsInChildren<Transform>(true)) if (!map.ContainsKey(tr.name)) map[tr.name] = tr;
        foreach (var n in BoneNames) if (!map.ContainsKey(n)) return null;
        // an imported Animator with nothing to play would only fight us for the bones
        foreach (var an in model.GetComponentsInChildren<Animator>(true)) an.enabled = false;
        // the mesh's box is measured standing still; a raised arm reaches past it (and got cut off at the screen's edge)
        foreach (var sk in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var b = sk.localBounds; b.Expand(b.size.magnitude * 0.6f); sk.localBounds = b; }
        var l = frame.gameObject.AddComponent<Limbs>();
        l.ownPose = frame.GetComponent<Puppet>() == null;
        Quaternion inv = Quaternion.Inverse(frame.rotation);
        Bone B(string n) => new Bone { t = map[n], rest = inv * map[n].rotation };
        l.hips = B("Hips"); l.spine = B("Spine"); l.chest = B("Chest"); l.head = B("Head");
        string[] S = { "L", "R" };
        for (int i = 0; i < 2; i++)
        {
            l.ua[i] = B("UpperArm." + S[i]); l.la[i] = B("LowerArm." + S[i]);
            l.ul[i] = B("UpperLeg." + S[i]); l.ll[i] = B("LowerLeg." + S[i]); l.ft[i] = B("Foot." + S[i]);
            l.grip[i] = map.TryGetValue("Grip." + S[i], out var g) ? g : map["Hand." + S[i]];
            if (rigRoot != null)
            {
                l.blockArm[i] = rigRoot.Find("Arm" + S[i]);
                l.blockLeg[i] = rigRoot.Find("Leg" + S[i]);
                if (l.blockArm[i] != null) l.hand[i] = l.blockArm[i].Find(i == 1 ? "Hand" : "HandL");
            }
            // the models stand in an A pose with the arms out; let them hang closer to the body (not into it)
            Vector3 dir = inv * (map["LowerArm." + S[i]].position - map["UpperArm." + S[i]].position);
            float out_ = Vector3.Angle(dir, Vector3.down);
            float relaxDeg = Mathf.Clamp(out_ - 26f, 0f, 30f);
            var axis = Vector3.Cross(dir, Vector3.down);
            l.relax[i] = axis.sqrMagnitude > 1e-6f ? Quaternion.AngleAxis(relaxDeg, axis.normalized) : Quaternion.identity;
            l.armQ[i] = l.legQ[i] = Quaternion.identity;
        }
        return l;
    }

    // the limb's swing forward in degrees (0 hanging down, 90 straight ahead, 180 overhead, negative behind)
    static float Pitch(Quaternion q)
    {
        var d = q * Vector3.down;
        return Mathf.Atan2(d.z, -d.y) * Mathf.Rad2Deg;
    }

    void Set(Bone b, Quaternion frameRot, Quaternion delta) { if (b != null && b.t != null) b.t.rotation = frameRot * delta * b.rest; }

    // the Puppet calls this at the end of its own LateUpdate (so the body is where it will be drawn)
    public void Pose(float dt)
    {
        if (hips == null || hips.t == null || dt <= 0f) return;
        t += dt;
        float k = first ? 1f : 1f - Mathf.Exp(-30f * dt); // the block rig can jump (an enemy's arm snaps up): ease it
        first = false;
        Quaternion F = transform.rotation;
        for (int i = 0; i < 2; i++)
        {
            armQ[i] = Quaternion.Slerp(armQ[i], blockArm[i] != null ? blockArm[i].localRotation : Quaternion.identity, k);
            legQ[i] = Quaternion.Slerp(legQ[i], blockLeg[i] != null ? blockLeg[i].localRotation : Quaternion.identity, k);
            armPitch[i] = Pitch(armQ[i]);
            // knees bend while the leg swings forward (lifting the foot), straight while it pushes back
            float lp = Pitch(legQ[i]); // forward positive (the block legs turn +x to go back)
            float rate = (lp - legPitch[i]) / dt;
            legPitch[i] = lp;
            float wantKnee = Mathf.Clamp(rate * 0.07f, 0f, 50f) + Mathf.Clamp(-lp, 0f, 40f) * 0.35f
                + Mathf.Clamp(lp - 40f, 0f, 50f) * 1.6f; // sitting (the thigh well up in front): the shins hang down
            knee[i] = Mathf.Lerp(knee[i], wantKnee, 1f - Mathf.Exp(-14f * dt));
            // elbows: a little bend at rest, more when the arm comes up in front (carrying, holding a weapon, waving)
            float wantElbow = 9f + Mathf.Clamp(armPitch[i], 0f, 120f) * 0.32f;
            elbow[i] = Mathf.Lerp(elbow[i], Mathf.Clamp(wantElbow, 0f, 60f), 1f - Mathf.Exp(-16f * dt));
        }
        // the chest turns with the arms (the swinging arm's shoulder comes forward), the hips with the legs
        float wantTwist = Mathf.Clamp((armPitch[0] - armPitch[1]) * 0.13f, -20f, 20f);
        twist = Mathf.Lerp(twist, wantTwist, 1f - Mathf.Exp(-18f * dt));
        float wantHip = Mathf.Clamp((legPitch[0] - legPitch[1]) * 0.14f, -10f, 10f);
        hipYaw = Mathf.Lerp(hipYaw, wantHip, 1f - Mathf.Exp(-18f * dt));

        Quaternion dH = Quaternion.AngleAxis(hipYaw, Vector3.up);
        Quaternion dS = Quaternion.AngleAxis(hipYaw * 0.4f + twist * 0.4f, Vector3.up);
        Quaternion dC = Quaternion.AngleAxis(twist, Vector3.up);
        float breathe = Mathf.Sin(t * 2.3f) * 1.2f;
        Set(hips, F, dH);
        Set(spine, F, dS);
        Set(chest, F, dC * Quaternion.AngleAxis(breathe, Vector3.right));
        // the head keeps looking ahead while the body turns under it
        Set(head, F, Quaternion.AngleAxis(twist * 0.25f, Vector3.up) * Quaternion.AngleAxis(-breathe * 0.6f, Vector3.right));
        for (int i = 0; i < 2; i++)
        {
            // block limbs: a turn about x of -a swings them forward by a (their rest is straight down)
            Quaternion arm = dC * armQ[i];
            Set(ua[i], F, arm * relax[i]);
            Quaternion fore = arm * Quaternion.AngleAxis(-elbow[i], Vector3.right);
            Set(la[i], F, fore * relax[i]);
            Quaternion leg = dH * legQ[i];
            Set(ul[i], F, leg);
            Set(ll[i], F, leg * Quaternion.AngleAxis(knee[i], Vector3.right));
            // feet stay level with the hips (a little toe-off as the leg goes back)
            Set(ft[i], F, dH * Quaternion.AngleAxis(Mathf.Clamp(-legPitch[i], 0f, 30f) * 0.4f, Vector3.right));
            // what's in the hand: in the model's hand, pointing the way the forearm does
            if (hand[i] != null && grip[i] != null)
            {
                hand[i].position = grip[i].position;
                hand[i].rotation = F * fore;
            }
        }
    }

    // no puppet (a model hung straight off its root): pose ourselves
    void LateUpdate()
    {
        if (ownPose) Pose(Time.deltaTime);
    }
}
