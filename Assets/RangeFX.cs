using UnityEngine;

public static class RangeFX
{
    static Material glow;
    public static void Sound(string id,Vector3 at,float volume,bool spatial=true,float duration=0)
        =>CombatAudio.Sound(id,at,volume,spatial,duration);
    public static void Footstep(Vector3 position,float volume)=>CombatAudio.Footstep(position,volume);
    public static void Shot(int gun,Vector3 position,bool spatial)=>CombatAudio.Shot(gun,position,spatial);
    public static void StopAudio()=>CombatAudio.Stop();

    public static GameObject Spark(Transform parent,Vector3 position,Vector3 size,Color color,int layer=0)
    {
        if(!glow) glow=new Material(Shader.Find("Unlit/Color"));
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.GetComponent<Collider>().enabled=false;
        obj.layer=layer;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=size;
        var renderer=obj.GetComponent<Renderer>();
        renderer.sharedMaterial=glow;
        var block=new MaterialPropertyBlock();
        block.SetColor("_Color",color);
        renderer.SetPropertyBlock(block);
        return obj;
    }

    // Short, world-space effects share one bounded ring. Relay beams stay persistent.
    const int Capacity=64;
    static readonly Transform[] particles=new Transform[Capacity];
    static readonly float[] remaining=new float[Capacity];
    static readonly MaterialPropertyBlock[] colors=new MaterialPropertyBlock[Capacity];
    static int next;

    public static Transform Burst(Vector3 at,Vector3 size,Color color,float lifetime)
    {
        int i=next;
        next=(next+1)%Capacity;
        if(!particles[i]) {
            particles[i]=Spark(null,at,size,color).transform;
            colors[i]=new MaterialPropertyBlock();
            var mesh=particles[i].GetComponent<Renderer>();
            mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.receiveShadows=false;
        }
        var part=particles[i];
        part.SetPositionAndRotation(at,Quaternion.identity);
        part.localScale=size;
        colors[i].SetColor("_Color",color);
        part.GetComponent<Renderer>().SetPropertyBlock(colors[i]);
        remaining[i]=lifetime;
        part.gameObject.SetActive(true);
        return part;
    }
    public static void Advance(float dt)
    {
        for(int i=0;i<Capacity;i++)
            if(remaining[i]>0 && (remaining[i]-=dt)<=0 && particles[i])
                particles[i].gameObject.SetActive(false);
    }

    public static void Impact(RaycastHit hit,bool enemy)
    {
        Sound("impact",hit.point,.46f);
        for(int i=0;i<6;i++) {
            var dir=(hit.normal+Random.onUnitSphere).normalized;
            var spark=Burst(hit.point+dir*.068f,new Vector3(.012f,.012f,.095f),
                            enemy?Color.white:new Color(1,.63f,.15f),.06f+i*.014f);
            spark.transform.forward=dir;
        }
    }
}
