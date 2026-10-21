Shader "Bloodwood/Toxic/Core"
{
 Properties { [HDR]_Hot("Bioluminescence",Color)=(1.65,2.3,.85,1) _Cold("Deep fluid",Color)=(.32,.65,.12,1) _Flow("Liquid circulation",Float)=.45 }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Hot,_Cold;float _Flow;
   struct v2f{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 v:TEXCOORD2;};
   v2f vert(appdata_base v)
   {
    // Surface tension ripples are restrained at the head and larger at the liquid tip.
    float tail=saturate(-v.vertex.z);float t=_Time.y;
    v.vertex.xy+=float2(sin(v.vertex.z*7+t*4),cos(v.vertex.z*6+t*3.4))*(.006+tail*.035);
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.p=v.vertex.xyz;o.n=UnityObjectToWorldNormal(v.normal);o.v=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;return o;
   }
   float hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
   float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y),f.z);}
   float4 frag(v2f i):SV_Target
   {
    float t=_Time.y*_Flow;float3 p=i.p*4.6+float3(t*.24,-t*.12,t*.65);
    float3 warp=float3(noise(p+t*.12),noise(p+8.2),noise(p-4.6));
    float n=noise(p+warp*2.1)*.72+noise(p*2.1-t*.18)*.28;
    float flow=smoothstep(.24,.76,n);
    float ribbon=pow(saturate(1-abs(noise(p+warp*3)-.52)*7),4);
    float3 N=normalize(i.n),V=normalize(i.v),L=normalize(float3(-.35,1,.55));
    float fres=pow(1-saturate(dot(N,V)),3);
    float wet=pow(saturate(dot(N,normalize(L+V))),90);
    float3 c=lerp(_Cold.rgb,_Hot.rgb,flow*.78+.2);
    c+=float3(.75,1,.48)*ribbon*.32;
    c=c*(.83+.17*saturate(dot(N,L)))+float3(.7,1,.65)*fres*.65+float3(1.7,1.85,1.4)*wet;
    return float4(c,1);
   }
   ENDCG
  }
 }
}
