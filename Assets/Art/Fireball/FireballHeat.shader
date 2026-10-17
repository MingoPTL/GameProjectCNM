Shader "ForestSurvival/Fireball/Heat BuiltIn"
{
    Properties
    {
        _NoiseTex ("RG Noise (linear, repeat)", 2D) = "gray" {}
        _Strength ("Screen UV Distortion", Range(0,0.03)) = 0.008
        _Opacity ("Opacity", Range(0,1)) = 0.4
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        GrabPass { "_FireballBackground" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _NoiseTex, _FireballBackground; float _Strength, _Opacity;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float4 grab:TEXCOORD0; float2 uv:TEXCOORD1; float alpha:TEXCOORD2; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.grab=ComputeGrabScreenPos(o.pos); o.uv=v.uv; o.alpha=v.color.a; return o; }
            float4 frag(v2f i):SV_Target
            {
                float mask=pow(saturate(1-length(i.uv*2-1)),2)*i.alpha;
                float2 n=tex2D(_NoiseTex,i.uv*2+float2(.13,-.4)*_Time.y).rg*2-1;
                i.grab.xy+=n*_Strength*mask*i.grab.w;
                return float4(tex2Dproj(_FireballBackground,UNITY_PROJ_COORD(i.grab)).rgb,mask*_Opacity);
            }
            ENDCG
        }
    }
}
