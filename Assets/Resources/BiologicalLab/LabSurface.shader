Shader "Bloodwood/B17 Surface" {
 Properties {
 _Color("Tint",Color)=(1,1,1,1)
 _MainTex("Albedo",2D)="white"{}
 _BumpMap("Normal",2D)="bump"{}
 _Metallic("Metallic",Range(0,1))=0
 _Glossiness("Smoothness",Range(0,1))=.4
 _EmissionColor("Emission",Color)=(0,0,0,0)
 _LabOrigin("Room origin",Vector)=(0,0,0,0)
 _Patina("Wear, oxidation and streaks",2D)="gray"{}
 _Wear("Exposure",Range(0,1))=0
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap;fixed4 _Color;half _Metallic,_Glossiness;half4 _EmissionColor;float4 _LabOrigin;
 sampler2D _Patina; half _Wear;
 struct Input {float2 uv_MainTex;float2 uv_BumpMap;float3 worldPos;float3 worldNormal;INTERNAL_DATA};
 void surf(Input IN,inout SurfaceOutputStandard o){
 o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
 o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_BumpMap));o.Metallic=_Metallic;o.Smoothness=_Glossiness;
 // Low-cost authored indirect bounce for the sealed room; realtime lights provide direct light.
 float3 p=IN.worldPos-_LabOrigin.xyz;
 if (_Wear > 0) {
    float3 n=abs(WorldNormalVector(IN,float3(0,0,1)));
    float2 plane=n.y>max(n.x,n.z)?p.xz:(n.z>n.x?p.xy:p.zy);
    half3 mask=tex2D(_Patina,plane*.49).rgb;
    half rust=mask.g*mask.g*_Wear;
    o.Albedo*=1+_Wear*(mask.r-.50)*.95;
    o.Albedo=lerp(o.Albedo,half3(.17,.074,.033),rust*.74);
    o.Albedo*=1-mask.b*_Wear*.25;
    o.Smoothness*=1-rust*.72;
    o.Metallic*=1-rust*.8;
 }
 float cold=exp(-length(float2(abs(p.x)-8.5,p.y-4.4))*.32);
 float culture=exp(-length(p-float3(0,2,1))*.42);
 float alarm=exp(-length(p-float3(0,3.8,22.8))*.30);
 o.Emission=_EmissionColor.rgb+o.Albedo*(float3(.12,.63,.66)*cold*.7+float3(.25,1,.08)*culture*.9+float3(1,.035,.008)*alarm*1.5);
 o.Alpha=1;}
 ENDCG
 }
 FallBack "Diffuse"
}
