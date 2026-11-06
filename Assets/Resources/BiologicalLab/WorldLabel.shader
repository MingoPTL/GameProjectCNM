Shader "Bloodwood/B17 World Label" {
 Properties { _MainTex("Font atlas",2D)="white"{} }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" } Lighting Off ZWrite Off ZTest LEqual Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct v {float4 p:POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
 struct f {float4 p:SV_POSITION;float2 uv:TEXCOORD0;fixed4 c:COLOR;};
 f vert(v i){f o;o.p=UnityObjectToClipPos(i.p);o.uv=i.uv;o.c=i.c;return o;}
 fixed4 frag(f i):SV_Target {fixed4 c=i.c;c.a*=tex2D(_MainTex,i.uv).a;return c;}
 ENDCG }
 }
}
