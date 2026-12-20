Shader "Fractured/Vex Team BuiltIn" {
 Properties {
  _MainTex("Base Color",2D)="white"{}
  [Normal] _BumpMap("Normal",2D)="bump"{}
  _MetallicGlossMap("Metal Smooth",2D)="black"{}
  _EmissionMap("Emission",2D)="black"{}
  [HDR] _EmissionColor("Emission Strength",Color)=(2.8,2.8,2.8,1)
  _TeamMask("Team Mask UV2",2D)="black"{}
  [HDR] _TeamColor("Team Color",Color)=(0.03,0.8,1,1)
  _TeamMix("Team Mix",Range(0,1))=0
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex,_BumpMap,_MetallicGlossMap,_EmissionMap,_TeamMask;
  half4 _TeamColor,_EmissionColor;
  half _TeamMix;
  struct Input { float2 uv_MainTex; float2 uv2_TeamMask; };
  void surf(Input i,inout SurfaceOutputStandard o){
   float2 uv=i.uv_MainTex;
   half mask=tex2D(_TeamMask,i.uv2_TeamMask).r*_TeamMix;
   half4 ms=tex2D(_MetallicGlossMap,uv);
   o.Metallic=ms.r; o.Smoothness=ms.a;
   o.Normal=UnpackNormal(tex2D(_BumpMap,uv));
   o.Albedo=lerp(tex2D(_MainTex,uv).rgb,_TeamColor.rgb,mask);
   o.Emission=lerp(tex2D(_EmissionMap,uv).rgb*_EmissionColor.rgb,_TeamColor.rgb,mask);
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Standard"
}
