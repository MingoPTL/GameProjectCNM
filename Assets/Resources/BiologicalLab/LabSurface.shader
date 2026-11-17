Shader "Bloodwood/B17 Surface" {
 Properties {
 _Color("Tint",Color)=(1,1,1,1)
 _MainTex("Albedo",2D)="white"{}
 _BumpMap("Normal",2D)="bump"{}
 _Metallic("Metallic",Range(0,1))=0
 _Glossiness("Smoothness",Range(0,1))=.4
 _EmissionColor("Emission",Color)=(0,0,0,0)
 _LabOrigin("Room origin",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap;fixed4 _Color;half _Metallic,_Glossiness;half4 _EmissionColor;float4 _LabOrigin;
 struct Input {float2 uv_MainTex;float2 uv_BumpMap;float3 worldPos;};
 void surf(Input IN,inout SurfaceOutputStandard o){
 o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
 o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_BumpMap));o.Metallic=_Metallic;o.Smoothness=_Glossiness;
 // Low-cost authored indirect bounce for the sealed room; realtime lights provide direct light.
 float3 p=IN.worldPos-_LabOrigin.xyz;
 float cold=exp(-length(float2(abs(p.x)-3.8,p.y-4.4))*.4);
 float culture=exp(-length(p-float3(0,2,1))*.42);
 float alarm=exp(-length(p-float3(0,2.7,10))*.30);
 o.Emission=_EmissionColor.rgb+o.Albedo*(float3(.12,.63,.66)*cold*.7+float3(.25,1,.08)*culture*.9+float3(1,.035,.008)*alarm*1.5);
 o.Alpha=1;}
 ENDCG
 }
 FallBack "Diffuse"
}
