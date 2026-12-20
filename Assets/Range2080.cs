using UnityEngine;

public class Range2080 : MonoBehaviour
{
    CharacterController body;
    Camera eye;
    VesperView weapon;
    Transform dummy;
    RelayDrone relay;
    float pitch, vertical, shot, reload, ready, hit, dashEnd;
    Vector3 dash;
    int hp = 200, ammo = 24, score;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Fracture").AddComponent<Range2080>();

    GameObject Box(Transform parent, Vector3 pos, Vector3 size, Color color)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().material.color = color;
        return obj;
    }

    void Start()
    {
        Application.targetFrameRate = 60;
        eye = Camera.main;
        if (!eye) eye = new GameObject("View").AddComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color(.42f,.76f,.96f);
        eye.nearClipPlane = .03f;
        eye.transform.SetParent(transform,false);
        eye.transform.localPosition = Vector3.up * 1.55f;
        if (!FindFirstObjectByType<Light>()) {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48,35,0);
        }
        var navy = new Color(.09f,.18f,.28f);
        var coral = new Color(1,.22f,.09f);
        Box(null,new Vector3(0,-.5f,7),new Vector3(26,1,30),navy);
        foreach (int side in new[]{-1,1}) {
            Box(null,new Vector3(side*13,2,7),new Vector3(1,4,30),Color.white);
            Box(null,new Vector3(0,2,7+side*15),new Vector3(26,4,1),Color.white);
            Box(null,new Vector3(side*4,.01f,7),new Vector3(.1f,.02f,29),Color.cyan);
            Box(null,new Vector3(side*8,1,6),new Vector3(3,2,3),coral);
            for(int i=0;i<8;i++)
                Box(null,new Vector3(side*(18+i%3),0,i*6-7),new Vector3(5,14+i*7%13,5),navy);
        }
        dummy=new GameObject("Relay").transform;
        relay=dummy.gameObject.AddComponent<RelayDrone>();
        relay.Setup();
        weapon=gameObject.AddComponent<VesperView>();
        weapon.Setup(eye);
        body = gameObject.AddComponent<CharacterController>();
        body.center = Vector3.up;
        body.radius = .35f;
        warning=Box(null,Vector3.zero,Vector3.one,Color.red).transform;
        warning.GetComponent<Collider>().enabled=false;
        foreach(int side in new[]{-1,1})
            Box(null,new Vector3(side*3,1,5),new Vector3(2,2,1),Color.white);
        ResetRound();
    }

    Transform warning;
    Vector3 aim;
    float fireAt, healAt, hurt, elapsed;
    int health;
    bool ended, aiming;

    void ResetRound()
    {
        weapon.ResetPose();
        body.enabled=false;
        transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        body.enabled=true;
        eye.transform.localRotation=Quaternion.identity;
        pitch=vertical=elapsed=shot=reload=ready=hit=dashEnd=healAt=hurt=0;
        fireAt=2;
        aiming=ended=false;
        warning.gameObject.SetActive(false);
        score=0;
        hp=health=200;
        ammo=24;
        dummy.position=new Vector3(0,0,14);
        relay.Face(transform.position);
        relay.Flash(0);
        relay.Illuminate(0,false);
    }

    void Drone(float t)
    {
        if(!aiming) {
            dummy.position=new Vector3(4*Mathf.Sin(t*(1+score*.12f)),0,14);
            relay.Face(transform.position);
            if(t<fireAt-.8f) return;
            aim=transform.position+Vector3.up*1.25f;
            aiming=true;
        }
        Vector3 origin=relay.Muzzle;
        Vector3 delta=aim-origin;
        warning.position=origin+delta*.5f;
        warning.forward=delta.normalized;
        warning.localScale=new Vector3(.045f,.045f,delta.magnitude);
        warning.gameObject.SetActive(true);
        if(t<fireAt) return;
        aiming=false;
        warning.gameObject.SetActive(false);
        fireAt=t+1.9f-score*.15f;
        if(Physics.Raycast(origin,delta.normalized,out RaycastHit contact,60,~(1<<9))
           && contact.collider==body) {
            health=Mathf.Max(0,health-35);
            hurt=t+.3f;
        }
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.V)) {
            weapon.vex.Toggle();
            return;
        }
        if(weapon.vex.Showing) {
            if(Input.GetKeyDown(KeyCode.Escape)) weapon.vex.Toggle();
            else weapon.vex.RotateHero();
            return;
        }
        if(Input.GetKeyDown(KeyCode.T)) ResetRound();
        if(ended) return;
        if(Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState=CursorLockMode.None; return; }
        if(Cursor.lockState!=CursorLockMode.Locked) {
            if(Input.GetMouseButtonDown(0)) Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        float dt=Time.deltaTime, t=elapsed+=dt;
        if(Input.GetKeyDown(KeyCode.Q) && t>=healAt && health<200) {
            health=Mathf.Min(200,health+65);
            healAt=t+10;
        }
        transform.Rotate(0,Input.GetAxisRaw("Mouse X")*2,0);
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-85,85);
        eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        var dir=transform.forward*Input.GetAxisRaw("Vertical")+transform.right*Input.GetAxisRaw("Horizontal");
        if(Input.GetKeyDown(KeyCode.E) && t>=ready) {
            dash=dir.sqrMagnitude>0 ? dir.normalized : transform.forward;
            dashEnd=t+.16f;
            ready=t+5;
        }
        if(body.isGrounded) vertical=Input.GetKey(KeyCode.Space)?7:-2;
        vertical-=22*dt;
        body.Move(((t<dashEnd?dash*24:dir.normalized*6)+Vector3.up*vertical)*dt);
        Physics.SyncTransforms();
        Drone(t);
        relay.Illuminate(t,aiming);
        if(health==0 || t>=60) { ended=true; return; }
        Physics.SyncTransforms();
        if(reload>0) {
            if(t<reload) return;
            ammo=24;
            reload=0;
        }
        if(ammo==0 || (Input.GetKeyDown(KeyCode.R) && ammo<24)) { reload=t+1.4f; return; }
        if(!Input.GetMouseButton(0) || t<shot) return;
        shot=t+.1f;
        ammo--;
        weapon.Fire(t);
        pitch-=.35f;
        if(Physics.Raycast(eye.transform.position,eye.transform.forward,out RaycastHit result,60)
            && result.collider.transform.IsChildOf(dummy)) {
            hit=t+.12f;
            relay.Flash(hit);
            hp-=result.collider.name=="SensorHead"?50:25;
            if(hp<=0) {
                score++;
                hp=200;
                aiming=false;
                warning.gameObject.SetActive(false);
                fireAt=t+2;
                ended=score>=5;
            }
        }
    }

    void LateUpdate()
    {
        if(weapon.vex.Showing) return;
        bool active=!ended && Cursor.lockState==CursorLockMode.Locked;
        weapon.Animate(elapsed,reload,active && Input.GetMouseButton(1));
    }

    void OnGUI()
    {
        var style=new GUIStyle(GUI.skin.label){fontSize=18,alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=Color.white;
        float w=Screen.width,h=Screen.height;
        style.fontSize=Mathf.Clamp(Screen.width/55,12,22);
        if(weapon.vex.Showing) {
            GUI.Label(new Rect(0,0,w,48),"VEX    /    DUELLANT",style);
            GUI.Label(new Rect(0,h-50,w,46),"A / D   Drehen      V   Zurück",style);
            return;
        }
        GUI.color=elapsed<hurt?Color.red:Color.black;
        GUI.DrawTexture(new Rect(0,0,w,46),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,h-46,w,46),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(0,0,w,46),
            $"FRACTURE   /   {score} von 5     •     {Mathf.Max(0,Mathf.CeilToInt(60-elapsed))} s     •     Relay {hp} LP",style);
        GUI.Label(new Rect(0,h-46,w,46),
            $"{health} LP     {(reload>0?"Lade ...":"VESPER 72   "+ammo+" / 24")}     E Dash {Cooldown(ready)}     Q Heilung {Cooldown(healAt)}",style);
        if(ended || Cursor.lockState!=CursorLockMode.Locked) {
            GUI.Box(new Rect(w/2-180,h/2-45,360,90),"");
            string title=score>=5?"Sektor gesichert":"Mission gescheitert";
            GUI.Label(new Rect(0,h/2-40,w,80),ended?title+"\nT zum Neustart":"Klick zum Start   /   V für VEX\n5 Drohnen in 60 Sekunden",style);
            return;
        }
        GUI.Label(new Rect(w/2-20,h/2-20,40,40),elapsed<hit?"×":"+",style);
        if(aiming) GUI.Label(new Rect(0,h*.65f,w,40),"AUSWEICHEN",style);
    }

    string Cooldown(float until) => until<=elapsed?"bereit":Mathf.CeilToInt(until-elapsed)+" s";
}
