Shader "Bloodwood/B17 Culture" {
 Properties {_Color("Tint",Color)=(.1,.6,.13,.38)}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Color;
 struct a {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
 struct v {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
 v vert(a i){v o;o.p=UnityObjectToClipPos(i.p);o.world=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.uv=i.uv;return o;}
 float4 frag(v i):SV_Target {float fres=pow(1-abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.world))),2);float bands=.5+.5*sin(i.world.y*2+sin(i.world.x*3+_Time.y*.2)*.5);float3 color=lerp(float3(.03,.22,.04),float3(.4,1.4,.18),bands*.22+fres*.6);return float4(color,_Color.a+fres*.3);}
 ENDCG}
 }
}
