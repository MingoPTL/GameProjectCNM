Shader "Hidden/ForestSurvival/FireballBloom"
{
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
        _Bloom ("Bloom", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 1.1
        _Intensity ("Intensity", Float) = 0.65
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Bloom;
        float _Threshold, _Intensity; float2 _Direction;
        float4 extract(v2f_img i):SV_Target
        {
            float3 c=tex2D(_MainTex,i.uv).rgb; float l=max(c.r,max(c.g,c.b));
            return float4(c*max(0,l-_Threshold)/max(l,.001),1);
        }
        float4 blur(v2f_img i):SV_Target
        {
            return tex2D(_MainTex,i.uv)*.4+(tex2D(_MainTex,i.uv+_Direction)+tex2D(_MainTex,i.uv-_Direction))*.24
                +(tex2D(_MainTex,i.uv+_Direction*2)+tex2D(_MainTex,i.uv-_Direction*2))*.06;
        }
        float4 composite(v2f_img i):SV_Target
        {
            float3 c=tex2D(_MainTex,i.uv).rgb+tex2D(_Bloom,i.uv).rgb*_Intensity;
            // Soft highlight shoulder for the standalone lab's HDR camera.
            c=c/(1+c*.15); return float4(c,1);
        }
        ENDCG
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment extract
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment composite
            ENDCG }
    }
}
