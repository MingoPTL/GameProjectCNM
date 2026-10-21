Shader "Bloodwood/Spider Organic"
{
    Properties
    {
        _Color("Tint",Color)=(1,1,1,1)
        _MainTex("Albedo",2D)="white"{}
        _BumpMap("Normal",2D)="bump"{}
        _BumpScale("Normal strength",Range(0,1))=.45
        _EmissionMap("Poison glow mask",2D)="black"{}
        _EmissionColor("Glow",Color)=(.35,.35,.35,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        // The supplied GLB explicitly uses a double-sided material: its vine cards
        // and thin hanging strands need their back faces rendered as well.
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex,_BumpMap,_EmissionMap;
        fixed4 _Color,_EmissionColor;
        half _BumpScale;
        struct Input { float2 uv_MainTex; float facing:VFACE; };
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;
            half3 n=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
            n.xy*=_BumpScale;n.z=sqrt(saturate(1-dot(n.xy,n.xy)));
            o.Normal=n*(IN.facing>=0?1:-1);
            o.Metallic=0;o.Smoothness=.18;
            o.Emission=tex2D(_EmissionMap,IN.uv_MainTex).rgb*_EmissionColor.rgb;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
