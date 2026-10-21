Shader "Bloodwood/Toxic/Rotten Vines"
{
 Properties { _Color("Wet mossy roots",Color)=(.25,.32,.1,1) [HideInInspector]_MainTex("UV reference",2D)="white"{} }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  fixed4 _Color;
  struct Input { float3 worldPos;float2 uv_MainTex; };
  void surf(Input IN,inout SurfaceOutputStandard o)
  {
   float ridges=.5+.5*sin(IN.uv_MainTex.x*60+sin(IN.uv_MainTex.y*32)*2);
   float grain=frac(sin(dot(floor(IN.worldPos*90),float3(31.4,47.2,19.5)))*5731.2);
   o.Albedo=_Color.rgb*(.6+ridges*.65+grain*.25);o.Smoothness=.62;o.Metallic=0;
   // Light scattered back from the bioluminescent liquid keeps the cage readable.
   o.Emission=_Color.rgb*(.3+ridges*.16);
  }
  ENDCG
 }
 Fallback "Diffuse"
}
