Shader "Fractured/Team Armor" {
 Properties {
  _MainTex("Base Color",2D)="white"{}
  [Normal] _BumpMap("Normal",2D)="bump"{}
  _MetallicGlossMap("Metal Smooth",2D)="black"{}
  _EmissionMap("Emission",2D)="black"{}
  _TeamMask("Team Mask",2D)="black"{}
  _Hair("Preserve hair",Float)=0
  _SecondUV("VEX TeamUV",Float)=0
  _TeamColor("Armor",Color)=(1,.36,.04,1)
  _Status("Dead, hit, scanned",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex,_BumpMap,_MetallicGlossMap,_EmissionMap,_TeamMask;
  half4 _TeamColor,_Status;
  half _SecondUV,_Hair;
  struct Input { float2 uv_MainTex; float2 uv2_TeamMask; };
  void surf(Input i,inout SurfaceOutputStandard o){
   float2 uv=i.uv_MainTex;
   half band=tex2D(_TeamMask,lerp(uv,i.uv2_TeamMask,_SecondUV)).r;
   half4 ms=tex2D(_MetallicGlossMap,uv);
   half3 baseRGB=tex2D(_MainTex,uv).rgb;
   half3 glow=tex2D(_EmissionMap,uv).rgb;
   // Compare ratios so midnight blue and cyan both change hue, even under low exposure.
   half cool=max(baseRGB.b,baseRGB.g);
   half plate=smoothstep(.04h,.22h,(cool-baseRGB.r)/max(.003h,cool));
   half ceramic=smoothstep(.48h,.82h,min(baseRGB.r,min(baseRGB.g,baseRGB.b)));
   // Keep the darkest fabric panels graphite while coloring the hard plates.
   half3 backing=lerp(baseRGB,half3(.6h,.6h,.6h)*cool,plate*(1-_Hair));
   #ifdef UNITY_COLORSPACE_GAMMA
    plate*=smoothstep(.133h,.253h,cool);
   #else
    plate*=smoothstep(.016h,.052h,cool);
   #endif
   half paint=max(band,max(plate,ceramic*.88h))*(1-_Hair);
   half3 team=_TeamColor.rgb;
   half3 painted=lerp(backing,team*(.38h+.62h*cool),paint);
   half light=max(glow.r,max(glow.g,glow.b));
   half3 lit=team*(light*1.6h+band*.6h+paint*(.10h+_Status.z*.65h));
   o.Albedo=lerp(painted,dot(painted,half3(.24,.68,.08))*.44h,_Status.x);
   o.Emission=(lit+_Status.y*.82h)*(1-_Status.x);
   o.Metallic=ms.r; o.Smoothness=ms.a;
   o.Normal=UnpackNormal(tex2D(_BumpMap,uv));
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Standard"
}
