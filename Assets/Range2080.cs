using UnityEngine;

public class Range2080 : MonoBehaviour
{
    CharacterController body;
    Camera eye;
    Transform dummy;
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
        dummy = new GameObject("Drone").transform;
        dummy.position = new Vector3(0,0,14);
        Box(dummy,Vector3.up,new Vector3(.9f,1.3f,.6f),coral);
        Box(dummy,Vector3.up*1.95f,Vector3.one*.55f,Color.yellow).name="Head";
        var gun = Box(eye.transform,new Vector3(.21f,-.19f,.44f),new Vector3(.13f,.15f,.52f),navy);
        gun.GetComponent<Collider>().enabled=false;
        body = gameObject.AddComponent<CharacterController>();
        body.center = Vector3.up;
        body.radius = .35f;
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState=CursorLockMode.None; return; }
        if(Cursor.lockState!=CursorLockMode.Locked) {
            if(Input.GetMouseButtonDown(0)) Cursor.lockState=CursorLockMode.Locked;
            return;
        }
        float t=Time.time, dt=Time.deltaTime;
        dummy.position=new Vector3(3*Mathf.Sin(t),0,14);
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
        if(reload>0) {
            if(t<reload) return;
            ammo=24;
            reload=0;
        }
        if(ammo==0 || (Input.GetKeyDown(KeyCode.R) && ammo<24)) { reload=t+1.4f; return; }
        if(!Input.GetMouseButton(0) || t<shot) return;
        shot=t+.1f;
        ammo--;
        pitch-=.35f;
        if(Physics.Raycast(eye.transform.position,eye.transform.forward,out RaycastHit result,60)
            && result.transform.parent==dummy) {
            hit=t+.12f;
            hp-=result.transform.name=="Head"?50:25;
            if(hp<=0) { score++; hp=200; }
        }
    }

    void OnGUI()
    {
        var style=new GUIStyle(GUI.skin.label){fontSize=18,alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=Color.white;
        GUI.Box(new Rect(0,0,Screen.width,44),"");
        GUI.Label(new Rect(0,0,Screen.width,44),
            $"2080   /   Ziele {score}     Drohne {hp} LP     {(reload>0?"Lade ...":ammo+" / 24")}     Dash {Mathf.CeilToInt(Mathf.Max(0,ready-Time.time))} s",style);
        bool locked=Cursor.lockState==CursorLockMode.Locked;
        GUI.Label(new Rect(Screen.width/2-160,Screen.height/2-20,320,40),
            locked?(Time.time<hit?"×":"+"):"Zum Starten klicken",style);
    }
}
