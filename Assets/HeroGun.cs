using System.Linq;
using UnityEngine;

// World-space weapon for the Vex, Lyra and Pulse motion rigs.
public sealed class HeroGun
{
    static readonly Material[] finishes = new Material[3];
    readonly Transform grip, leftHand, leftKnuckle;
    readonly WeaponEffects effects;
    readonly Quaternion home;
    Transform model, magazine, action;
    Vector3 closed, port;
    Vector3 seated, centre, muzzle;
    int equipped = -1;

    public Vector3 Muzzle => grip.TransformPoint(muzzle);

    public HeroGun(Transform rightHand, Transform leftHand)
    {
        this.leftHand = leftHand;
        leftKnuckle = leftHand.GetComponentsInChildren<Transform>(true)
            .Single(t => t.name == "LeftMiddleProximal");
        var bones = rightHand.GetComponentsInChildren<Transform>(true);
        Vector3 Bone(string name) => bones.Single(t => t.name == name).position;

        // The three Aim clips have the same palm orientation. The knuckle
        // line points up and the middle metacarpal toes inward by 5 degrees.
        var up = Bone("RightIndexProximal") - Bone("RightLittleProximal");
        var palm = Vector3.ProjectOnPlane(Bone("RightMiddleProximal") - rightHand.position, up);
        var aim = Quaternion.LookRotation(palm, up) * Quaternion.Euler(0, 5, 0);
        grip = new GameObject("Weapon grip").transform;
        grip.gameObject.layer = rightHand.gameObject.layer;
        grip.SetPositionAndRotation(rightHand.position + aim * new Vector3(-.037f, 0, .058f), aim);
        grip.SetParent(rightHand, true); // Preserve metre units across FBX armature scales.
        home = grip.localRotation;
        effects = new WeaponEffects(grip,grip.gameObject.layer);
    }

    public void Shot()
    {
        if (equipped < 0 || !grip.gameObject.activeSelf) return;
        effects.Shot(equipped,muzzle,port);
        Recoil();
    }

    void Recoil()
    {
        float rise = equipped == 0 ? 6 : equipped == 1 ? 2 : 3.5f;
        grip.localRotation = home * Quaternion.Euler(-rise * effects.Kick(equipped),0,0);
        action.localPosition = closed;
        action.position -= grip.forward * (.03f * effects.Slide);
    }

    void Equip(int gun)
    {
        if (model) {
            model.gameObject.SetActive(false);
            Object.Destroy(model.gameObject);
        }
        string id = gun == 0 ? "Spark" : gun == 1 ? "Rift" : "Vesper";
        string path = gun == 2 ? "Vesper/Vesper72" : id + "/Models/" + id;
        model = Object.Instantiate(Resources.Load<GameObject>(path), grip, false).transform;
        var parts = model.GetComponentsInChildren<Transform>(true);
        foreach (var part in parts) part.gameObject.layer = grip.gameObject.layer;
        Transform Part(string name) => parts.Single(t => t.name == name);
        Vector3 Local(string name) => grip.InverseTransformPoint(Part(name).position);
        magazine = Part("Magazine");
        if (gun == 2) {
            // Vesper has no grip or muzzle sockets. Measurements from Chassis in metres.
            var axis = Vector3.ProjectOnPlane(Local("Magazine") - Local("Bolt"), Vector3.up);
            model.localRotation = Quaternion.FromToRotation(axis, Vector3.forward) * model.localRotation;
            model.localPosition += new Vector3(0, .073f, .116f) - Local("Chassis");
            muzzle = Local("Chassis") + new Vector3(0, .015f, .361f);
        } else {
            var axis = Local("SightFront") - Local("SightRear");
            var up = Local("SightRear") - Local("Grip_R");
            model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(axis, up)) * model.localRotation;
            model.localPosition -= Local("Grip_R");
            muzzle = Local("Muzzle");
        }
        action = Part(gun==0 ? "Slide" : "Bolt");
        closed = action.localPosition;
        port = gun==0 ? new Vector3(.02f,.064f,.025f) : Local("Bolt") + Vector3.right*.04f;
        seated = magazine.localPosition;
        centre = magazine.GetComponent<MeshFilter>().sharedMesh.bounds.center;
        if (!finishes[gun]) {
            if (gun == 2) {
                finishes[gun] = AtlasMaterial.Create("Vesper/Vesper", 1f);
                finishes[gun].SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>("Vesper/MetalSmooth"));
            } else finishes[gun] = AtlasMaterial.Create(id + "/Textures/" + id, 3.3f);
        }
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            renderer.sharedMaterial = finishes[gun];
        equipped = gun;
    }

    public void Sync(int gun, float reloadPhase, bool visible, float dt = -1)
    {
        bool show = visible && gun >= 0 && gun < finishes.Length;
        if (grip.gameObject.activeSelf != show) grip.gameObject.SetActive(show);
        if (!show) { effects.Reset(); return; }
        if (gun != equipped) Equip(gun);
        if (dt < 0) dt=Time.deltaTime;
        effects.Tick(dt,gun);
        Recoil();
        effects.MoveCases(dt);
        magazine.localPosition = seated;
        // Match left-hand travel on the 54-frame Reload take, including interrupted reloads.
        if (reloadPhase <= .1f || reloadPhase >= .8f) return;
        float weight = Mathf.Min(Mathf.InverseLerp(.1f, .2f, reloadPhase),
                                 Mathf.InverseLerp(.8f, .69f, reloadPhase));
        var hand = Vector3.Lerp(leftHand.position, leftKnuckle.position, .72f);
        magazine.position += (hand - magazine.TransformPoint(centre)) * Mathf.SmoothStep(0, 1, weight);
    }
}
