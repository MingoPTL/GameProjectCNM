Shader "Bloodwood/Toxic/Acid Rain Warning"
{
    Properties
    {
        _Progress("Time to impact",Range(0,1))=0
        [HDR]_Edge("Danger rim",Color)=(1.8,.16,.045,1)
        [HDR]_Fill("Toxic fill",Color)=(.25,.8,.055,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off Offset -1,-1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Progress;float4 _Edge,_Fill;
            struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
            float4 frag(v2f i):SV_Target
            {
                float2 p=i.uv*2-1;float r=length(p);
                float ring=smoothstep(.91,.94,r)*(1-smoothstep(.975,1,r));
                float fill=(1-smoothstep(_Progress-.025,_Progress+.025,r))*(1-smoothstep(.88,.92,r));
                float sweep=pow(saturate(1-abs(r-_Progress)*35),3)*(1-smoothstep(.88,.93,r));
                float a=atan2(p.y,p.x);
                float ticks=step(.7,cos(a*16))*smoothstep(.83,.85,r)*(1-smoothstep(.90,.91,r));
                // Progress-driven pulse freezes with gameplay, including inventory pause.
                float urgent=smoothstep(.68,1,_Progress);
                float pulse=1-urgent*(.18+.18*sin(_Progress*85));
                float alpha=saturate(ring*.92+ticks*.5+fill*.18+sweep*.26)*pulse;
                float3 color=lerp(_Fill.rgb,_Edge.rgb,saturate(ring+ticks));
                return float4(color,alpha);
            }
            ENDCG
        }
    }
}
