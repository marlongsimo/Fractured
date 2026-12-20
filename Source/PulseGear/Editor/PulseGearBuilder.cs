using UnityEngine;
using UnityEditor;
using System.Linq;
public static class PulseGearBuilder {
    const string Dir="Assets/PulseGear/";
    [MenuItem("Tools/Fractured/Create Pulse Gear")]
    static void Build(){
        foreach(var id in new[]{"Pulse_Sensor","Pulse_Probe"}){
            bool sensor=id=="Pulse_Sensor";
            Texture2D Load(string suffix){
                string path=Dir+"Textures/"+id+"_"+suffix+".png";
                var imp=(TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
                imp.sRGBTexture=suffix=="BaseColor"||suffix=="Emission";
                imp.maxTextureSize=sensor?1024:512;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var m=new Material(Shader.Find("Standard"));
            m.mainTexture=Load("BaseColor");
            m.SetTexture("_BumpMap",Load("Normal"));
            m.SetTexture("_MetallicGlossMap",Load("MetalSmooth"));
            m.SetFloat("_GlossMapScale",1f);
            m.SetTexture("_EmissionMap",Load("Emission"));
            m.SetColor("_EmissionColor",Color.white*1.6f);
            foreach(string k in new[]{"_NORMALMAP","_METALLICGLOSSMAP","_EMISSION"})m.EnableKeyword(k);
            AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Dir+id+".mat"));
            var root=new GameObject(id);
            try{
                var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Models/"+id+".fbx"),root.transform,false);
                var all=model.GetComponentsInChildren<Transform>(true);
                Transform Find(string n)=>all.Single(t=>t.name==n);
                var dir=Vector3.ProjectOnPlane(Find("ScanOrigin").position,Vector3.up);
                model.transform.rotation=Quaternion.FromToRotation(dir.normalized,Vector3.forward)*model.transform.rotation;
                foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=m;
                if(sensor){
                    var ctrl=root.AddComponent<PulseSensor>();
                    ctrl.head=Find("ScannerHead");
                    ctrl.feet=new[]{Find("Foot_01"),Find("Foot_02"),Find("Foot_03")};
                }else{
                    var cap=new Material(m);
                    cap.SetFloat("_Mode",2);
                    cap.SetOverrideTag("RenderType","Transparent");
                    cap.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    cap.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    cap.SetInt("_ZWrite",0);
                    cap.EnableKeyword("_ALPHABLEND_ON");
                    cap.renderQueue=3000;
                    cap.color=new Color(1,1,1,.65f);
                    cap.SetColor("_EmissionColor",Color.white*.76f);
                    AssetDatabase.CreateAsset(cap,AssetDatabase.GenerateUniqueAssetPath(Dir+"PulseAmber.mat"));
                    Find("SensorCap").GetComponent<MeshRenderer>().sharedMaterial=cap;
                }
                PrefabUtility.SaveAsPrefabAsset(root,AssetDatabase.GenerateUniqueAssetPath(Dir+id+".prefab"));
            }finally{Object.DestroyImmediate(root);}
        }
    }
}
