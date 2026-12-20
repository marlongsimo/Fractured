using UnityEngine;
using UnityEngine.Rendering;

// Only the simulation's supplied ages advance the view. Paused gameplay freezes the trail too.
public sealed class PulseGearView
{
    readonly Transform sensor, probe, head, tail, lensOrigin;
    public Vector3 SensorOrigin=>lensOrigin.position;
    readonly Transform[] feet=new Transform[3];
    readonly Quaternion[] open=new Quaternion[3];
    readonly Vector3[] hinges=new Vector3[3];
    readonly Quaternion headHome;
    readonly LineRenderer wave, trail;
    readonly Vector3[] history=new Vector3[32];
    readonly float[] times=new float[32];
    int count;

    public PulseGearView(Transform parent=null)
    {
        sensor=Load("Pulse_Sensor");
        head=Find(sensor,"ScannerHead");
        lensOrigin=Find(sensor,"ScanOrigin");
        headHome=head.rotation;
        for(int i=0;i<feet.Length;i++) {
            var foot=feet[i]=Find(sensor,"Foot_0"+(i+1));
            open[i]=foot.localRotation;
            var axis=Vector3.Cross(foot.position-sensor.position,Vector3.up).normalized;
            hinges[i]=foot.parent.InverseTransformDirection(axis);
        }

        probe=Load("Pulse_Probe");
        tail=Find(probe,"TrailOrigin");
        var lens=Find(probe,"SensorCap").GetComponent<MeshRenderer>();
        var cap=new Material(lens.sharedMaterial);
        cap.SetFloat("_Mode",2);
        cap.SetOverrideTag("RenderType","Transparent");
        cap.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
        cap.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        cap.SetInt("_ZWrite",0);
        cap.EnableKeyword("_ALPHABLEND_ON");
        cap.renderQueue=(int)RenderQueue.Transparent;
        cap.color=new Color(1,1,1,.65f);
        cap.SetColor("_EmissionColor",Color.white*.76f);
        lens.sharedMaterial=cap;

        var amber=new Material(Shader.Find("Unlit/Color")){color=new Color(1,.7f,.17f)};
        trail=Line("Probe trail",amber);
        trail.transform.SetParent(probe,false);
        trail.startWidth=.026f;
        trail.endWidth=0;
        wave=Line("Pulse wave",amber);
        sensor.SetParent(parent,true);
        probe.SetParent(parent,true);
        wave.transform.SetParent(parent,true);
        wave.loop=true;
        wave.useWorldSpace=false;
        wave.positionCount=128;
        for(int i=0;i<wave.positionCount;i++) {
            float a=2*Mathf.PI*i/wave.positionCount;
            wave.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
        }
        Hide();
    }

    static Transform Find(Transform root,string name)=>
        System.Array.Find(root.GetComponentsInChildren<Transform>(true),t=>t.name==name);

    static Transform Load(string id) {
        var root=new GameObject(id).transform;
        var model=Object.Instantiate(Resources.Load<GameObject>("PulseGear/Models/"+id),root,false).transform;
        var forward=Vector3.ProjectOnPlane(Find(model,"ScanOrigin").position-model.position,Vector3.up);
        model.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(forward,Vector3.forward,Vector3.up),Vector3.up)*model.rotation;
        var mat=AtlasMaterial.Create("PulseGear/Textures/"+id,1.6f);
        foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>(true)) mesh.sharedMaterial=mat;
        return root;
    }

    static LineRenderer Line(string name,Material material) {
        var line=new GameObject(name).AddComponent<LineRenderer>();
        line.sharedMaterial=material;
        line.useWorldSpace=true;
        line.shadowCastingMode=ShadowCastingMode.Off;
        line.receiveShadows=false;
        line.enabled=false;
        return line;
    }

    public void Sensor(bool visible,Vector3 position,float age) {
        sensor.gameObject.SetActive(visible);
        if(!visible) return;
        sensor.position=position;
        float angle=Mathf.SmoothStep(99,0,age/.8f);
        for(int i=0;i<feet.Length;i++)
            feet[i].localRotation=Quaternion.AngleAxis(angle,hinges[i])*open[i];
        head.rotation=Quaternion.AngleAxis(150*Mathf.Max(0,age-.8f),Vector3.up)*headHome;
    }

    public void Probe(bool visible,Vector3 position,Vector3 direction,float age) {
        probe.gameObject.SetActive(visible);
        if(!visible) { count=0; trail.enabled=false; return; }
        probe.position=position;
        if(direction.sqrMagnitude>.000001f) probe.forward=direction;
        if(count>0 && age<times[0]) count=0;
        while(count>0 && age-times[count-1]>.11f) count--;
        if(count==0 || age>times[0]) {
            count=Mathf.Min(count+1,history.Length);
            for(int i=count-1;i>0;i--) {
                history[i]=history[i-1];
                times[i]=times[i-1];
            }
        }
        history[0]=tail.position;
        times[0]=age;
        trail.enabled=count>1;
        trail.positionCount=count;
        for(int i=0;i<count;i++) trail.SetPosition(i,history[i]);
    }

    public void Wave(Vector3 center,float age,float radius) {
        wave.enabled=age>=0 && age<=.6f && radius>0;
        if(!wave.enabled) return;
        float progress=age/.6f;
        wave.transform.position=center+Vector3.up*.05f;
        wave.transform.localScale=Vector3.one*Mathf.Max(.001f,radius*progress);
        wave.widthMultiplier=Mathf.Lerp(.078f,.012f,progress);
    }

    public void Hide() {
        sensor.gameObject.SetActive(false);
        probe.gameObject.SetActive(false);
        count=0;
        trail.enabled=wave.enabled=false;
    }
}
