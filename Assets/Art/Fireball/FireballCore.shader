Shader "ForestSurvival/Fireball/Lava Core"
{
    Properties
    {
        [HDR] _HotColor ("Molten HDR", Color) = (6,2.1,0.12,1)
        _CrustColor ("Crust", Color) = (0.045,0.009,0.004,1)
        _NoiseScale ("Crack Scale", Float) = 4.5
        _FlowSpeed ("Flow Speed", Float) = 0.65
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _HotColor, _CrustColor;
            float _NoiseScale, _FlowSpeed;
            struct v2f { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; float3 view:TEXCOORD2; };
            float hash(float3 p) { p=frac(p*.3183099+.17); p*=17; return frac(p.x*p.y*p.z*(p.x+p.y+p.z)); }
            float noise(float3 p)
            {
                float3 i=floor(p),f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y),f.z);
            }
            v2f vert(appdata_base v)
            {
                v2f o; float3 p=v.vertex.xyz;
                p+=v.normal*(noise(p*9+_Time.y*.7)-.5)*.045;
                o.pos=UnityObjectToClipPos(float4(p,1)); o.local=p;
                o.normal=UnityObjectToWorldNormal(v.normal); o.view=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,float4(p,1)).xyz; return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 p=i.local*_NoiseScale+float3(0,-_Time.y*_FlowSpeed,_Time.y*.18);
                float n=noise(p+noise(p*2)*1.4)*.72+noise(p*3.1)*.28;
                float crack=pow(saturate(1-abs(n-.5)*13),2);
                float molten=smoothstep(.63,.82,n);
                float rim=pow(1-saturate(dot(normalize(i.normal),normalize(i.view))),3);
                float3 crust=_CrustColor.rgb*(.4+noise(p*18)*1.2);
                float3 c=lerp(crust,_HotColor.rgb,crack)+molten*_HotColor.rgb*1.8+rim*_HotColor.rgb*.25;
                return float4(c,1);
            }
            ENDCG
        }
    }
}
