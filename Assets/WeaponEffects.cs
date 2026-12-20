using UnityEngine;

// One pool per shooter. All motion uses the caller's simulation clock.
// No colliders on visual effects and no draws from the gameplay random stream.
public sealed class WeaponEffects
{
    const int Geometry = ~((1 << 8) | (1 << 9) | (1 << 30));
    const float Lifetime = 1.45f;
    static Material brass, white, amber;
    static Mesh shell, plume;
    readonly Transform mount, flash;
    readonly Light light;
    readonly int layer;
    readonly Case[] pool = new Case[20]; // 800 rpm for 1.45 s
    readonly System.Random random = new System.Random();
    int next;
    float age = 1, roll;

    struct Case
    {
        public Transform mesh;
        public Vector3 point, velocity, axis;
        public Quaternion spin;
        public float age;
        public int contacts;
    }

    // Surfaces of revolution along local Z. Rings also form the case rim.
    static Mesh Lathe(string name, int sides, params Vector2[] rings)
    {
        var points = new Vector3[sides * rings.Length];
        var tris = new int[sides * (rings.Length - 1) * 6];
        int n = 0;
        for (int i = 0; i < points.Length; i++) {
            var ring = rings[i / sides];
            float angle = 2 * Mathf.PI * (i % sides) / sides;
            points[i] = new Vector3(Mathf.Cos(angle)*ring.x, Mathf.Sin(angle)*ring.x, ring.y);
            if (i < sides) continue;
            int j = (i + 1) % sides == 0 ? i + 1 - sides : i + 1;
            tris[n++] = i-sides; tris[n++] = j-sides; tris[n++] = i;
            tris[n++] = j-sides; tris[n++] = j; tris[n++] = i;
        }
        var mesh = new Mesh { name = name, vertices = points, triangles = tris };
        mesh.RecalculateNormals();
        return mesh;
    }

    Transform Part(Transform parent, Mesh mesh, Material surface)
    {
        var go = new GameObject(mesh.name) { layer = layer };
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = surface;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go.transform;
    }

    public WeaponEffects(Transform mount, int layer)
    {
        this.mount = mount;
        this.layer = layer;
        if (!shell) {
            shell = Lathe("Brass case", 10, new Vector2(0,-.5f), new Vector2(.5f,-.5f),
                new Vector2(.5f,-.44f), new Vector2(.42f,-.43f), new Vector2(.42f,-.38f),
                new Vector2(.49f,-.36f), new Vector2(.47f,.5f), new Vector2(.38f,.5f),
                new Vector2(.38f,.15f), new Vector2(0,.15f));
            brass = new Material(Shader.Find("Standard")) { color = new Color(.93f,.62f,.22f) };
            brass.SetFloat("_Metallic",.62f);
            brass.SetFloat("_Glossiness",.68f);
            plume = Lathe("Muzzle flame", 7, new Vector2(0,0), new Vector2(.14f,.22f),
                new Vector2(.08f,.52f), new Vector2(0,1));
            white = new Material(Shader.Find("Unlit/Color")) { color = new Color(1,.95f,.68f) };
            amber = new Material(Shader.Find("Unlit/Color")) { color = new Color(1,.51f,.11f) };
        }
        flash = Part(mount, plume, white);
        for (int i=0;i<5;i++) {
            var jet = Part(flash, plume, amber);
            jet.localRotation = Quaternion.Euler(0,0,i*72) * Quaternion.Euler(48,0,0);
            jet.localScale = new Vector3(.35f,.35f,i%2==0?.58f:.80f);
        }
        light = flash.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1,.62f,.22f);
        light.range = layer == 30 ? 1.55f : 2.3f;
        light.cullingMask = layer == 30 ? ~0 : ~(1<<30);
        flash.gameObject.SetActive(false);
    }

    public void Reset()
    {
        age = 1;
        flash.gameObject.SetActive(false);
        foreach (var casing in pool) if (casing.mesh) casing.mesh.gameObject.SetActive(false);
    }

    float Vary() => (float)random.NextDouble();
    public void Shot(int gun, Vector3 muzzle, Vector3 port)
    {
        age = 0;
        roll = Vary()*2-1;
        flash.localPosition = muzzle;
        flash.localRotation = Quaternion.Euler(0,0,roll*180);
        flash.gameObject.SetActive(true);
        Pulse(gun);
        ref var c = ref pool[next];
        next = (next+1)%pool.Length;
        if (!c.mesh) c.mesh = Part(mount, shell, brass);
        c.mesh.gameObject.layer = layer;
        c.mesh.gameObject.SetActive(true);
        c.mesh.localScale = new Vector3(.011f,.011f,gun==2?.044f:.022f);
        c.point = mount.TransformPoint(port);
        c.spin = mount.rotation;
        c.mesh.SetPositionAndRotation(c.point,c.spin);
        c.velocity = mount.TransformDirection(new Vector3(1.7f+Vary(),1.1f+.95f*Vary(),-.38f+.52f*Vary()));
        c.axis = mount.TransformDirection(new Vector3(.45f,roll,.26f)).normalized;
        c.age = 0;
        c.contacts = 0;
    }

    void Pulse(int gun)
    {
        float fade = 1 - age/.044f;
        if (fade <= 0) { flash.gameObject.SetActive(false); return; }
        float length = gun == 0 ? .086f : gun == 1 ? .113f : .155f;
        flash.localScale = Vector3.one * (length * (.42f+.58f*fade) * (1+.17f*roll));
        light.intensity = fade * (layer == 30 ? 1.7f : 3.2f);
    }

    // Damped recovery includes a small dip as the weapon settles.
    public float Kick(int gun)
    {
        float t = age / (gun == 0 ? .21f : gun == 1 ? .102f : .146f);
        if (t >= 1) return 0;
        return Mathf.Exp(-3.9f*t)*Mathf.Cos(5.2f*t);
    }
    public float Slide => Mathf.Clamp01(1-age/.066f);
    public float Roll => roll;

    public void Tick(float dt, int gun)
    {
        if (dt <= 0) return;
        age += dt;
        if (flash.gameObject.activeSelf) Pulse(gun);
    }

    // Sample after posing the gun. Parent for cleanup only, never for flight.
    public void MoveCases(float dt)
    {
        if (dt<=0) return;
        for (int i=0;i<pool.Length;i++) {
            ref var c = ref pool[i];
            if (!c.mesh || !c.mesh.gameObject.activeSelf) continue;
            c.age += dt;
            if (c.age >= Lifetime) { c.mesh.gameObject.SetActive(false); continue; }
            // Leave the close-up camera once the casing clears the viewmodel.
            if (layer==30 && c.age>=.16f) c.mesh.gameObject.layer=0;
            if (c.contacts < 3) {
                var end = c.point + dt*(c.velocity + Physics.gravity*(.5f*dt));
                c.velocity += Physics.gravity*dt;
                c.spin = Quaternion.AngleAxis(dt*1260/(1+c.contacts),c.axis)*c.spin;
                if (Physics.Linecast(c.point,end,out var hit,Geometry,QueryTriggerInteraction.Ignore)) {
                    c.point = hit.point + .007f*hit.normal;
                    c.velocity = Vector3.Reflect(c.velocity,hit.normal)*.39f;
                    if (hit.normal.y>.65f && ++c.contacts==3) {
                        var tangent = Vector3.ProjectOnPlane(c.spin*Vector3.forward,hit.normal);
                        if (tangent.sqrMagnitude<.0001f) tangent=Vector3.Cross(hit.normal,Vector3.right);
                        c.spin = Quaternion.LookRotation(tangent,hit.normal);
                    }
                } else c.point = end;
            }
            c.mesh.SetPositionAndRotation(c.point,c.spin);
        }
    }
}
