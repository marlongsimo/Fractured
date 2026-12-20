Shader "Fractured/Site Sign" {
 Properties {
  _MainTex ("Graphic", 2D) = "white" {}
  _Show ("Graphic opacity", Range(0,1)) = 1
  _Background ("Matte navy", Color) = (0.09,0.15,0.2,1)
  _Glow ("Legibility", Range(0,1)) = 0.55
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  sampler2D _MainTex;
  half4 _Background;
  half _Show, _Glow;
  struct Input { float2 uv_MainTex; };
  void surf(Input IN, inout SurfaceOutputStandard o) {
    half4 decal=tex2D(_MainTex, IN.uv_MainTex);
    o.Albedo=lerp(_Background.rgb,decal.rgb,decal.a*_Show);
    o.Metallic=0;
    o.Smoothness=0.18;
    o.Emission=o.Albedo*_Glow;
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
