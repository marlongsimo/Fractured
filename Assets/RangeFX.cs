using UnityEngine;
using System.Collections.Generic;

public static class RangeFX
{
    static readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    static Material glow;
    public static void Sound(string id, Vector3 at, float volume, bool spatial=true,float duration=0)
    {
        if(!clips.TryGetValue(id,out var clip) || !clip)
            clips[id]=clip=Resources.Load<AudioClip>("Audio/"+id);
        var source=new GameObject(id).AddComponent<AudioSource>();
        source.transform.position=at;
        source.clip=clip;
        source.volume=volume;
        source.spatialBlend=spatial?1:0;
        source.rolloffMode=AudioRolloffMode.Linear;
        source.maxDistance=32;
        source.pitch=duration>0?clip.length/duration:id=="step"?Random.Range(.87f,1.1f):1;
        source.Play();
        Object.Destroy(source.gameObject,clip.length/source.pitch+.05f);
    }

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

    public static void Impact(RaycastHit hit,bool enemy)
    {
        Sound("impact",hit.point,.46f);
        for(int i=0;i<6;i++) {
            var dir=(hit.normal+Random.onUnitSphere).normalized;
            var spark=Spark(null,hit.point+dir*.068f,new Vector3(.012f,.012f,.095f),
                            enemy?Color.cyan:new Color(1,.63f,.15f));
            spark.transform.forward=dir;
            Object.Destroy(spark,.06f+i*.014f);
        }
    }
}
