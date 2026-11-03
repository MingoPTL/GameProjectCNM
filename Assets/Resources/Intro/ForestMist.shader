Shader "Bloodwood/Intro/Forest Mist"
{
    Properties { _MistTime("Mist time",Float)=0 _Opacity("Mist opacity",Float)=1 _TintColor("Mist tint",Color)=(.19,.24,.27,1) }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _MistTime,_Opacity;
            float4 _TintColor;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=i.uv*float2(5,3)+float2(_MistTime*.035,0);
                float n=noise(p)*.6+noise(p*2.1)*.28+noise(p*4.2)*.12;
                float edge=pow(saturate(1-length((i.uv-.5)*2)),1.4);
                return float4(_TintColor.rgb,saturate(edge*smoothstep(.2,.8,n)*.52*_Opacity));
            }
            ENDCG
        }
    }
}
