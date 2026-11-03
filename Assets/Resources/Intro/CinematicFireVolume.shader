Shader "Bloodwood/Intro/Cinematic Fire Volume"
{
    Properties { _FlightTime("Unscaled flight time",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Cull Front ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _FlightTime;
            struct v2f {float4 pos:SV_POSITION;float3 local:TEXCOORD0;};
            v2f vert(float4 p:POSITION){v2f o;o.pos=UnityObjectToClipPos(p);o.local=p.xyz;return o;}
            float hash(float3 p){p=frac(p*.3183099+.17);p*=17;return frac(p.x*p.y*p.z*(p.x+p.y+p.z));}
            float noise(float3 p)
            {
                float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y),f.z);
            }
            float turbulence(float3 p){return .58*noise(p)+.28*noise(p*2.07+9)+.14*noise(p*4.21+21);}
            float4 frag(v2f i):SV_Target
            {
                float3 origin=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
                float3 ray=normalize(i.local-origin);
                float3 inv=1/(ray+float3(.00001,.00001,.00001));
                float3 a=(float3(-1.1,-1.1,-4.8)-origin)*inv,b=(float3(1.1,1.1,1.1)-origin)*inv;
                float3 lo=min(a,b),hi=max(a,b);float start=max(0,max(lo.x,max(lo.y,lo.z))),end=min(hi.x,min(hi.y,hi.z));
                if(end<=start)discard;
                float stepSize=(end-start)/56;float4 result=0;
                // Volume rather than a painted sphere: a hot turbulent head trails into
                // tapered, sheared tongues of fire. Noise is advected down the flight axis.
                for(int s=0;s<56;s++)
                {
                    float3 p=origin+ray*(start+(s+.5)*stepSize);
                    float tail=saturate(-p.z/4.7);
                    float3 q=p*3.7+float3(0,0,_FlightTime*8);
                    float n=turbulence(q);
                    float2 drift=float2(noise(float3(p.z*1.2,_FlightTime*2,6)),noise(float3(p.z*1.3,4,_FlightTime*2)))-.5;
                    float radial=length(p.xy-drift*tail*.6);
                    float head=1-length(p*float3(1.25,1.25,1.55));
                    float radius=.64*pow(1-tail,1.1);
                    float wake=(p.z<0&&p.z>-4.7)?(radius-radial)*1.55:-1;
                    float density=max(head,wake)-(n*.52+.04);
                    density=max(0,density)*6;
                    float alpha=1-exp(-density*stepSize*3);
                    float heat=saturate(density*.30+(1-tail)*.18);
                    float3 flame=lerp(float3(1.2,.045,.003),float3(3.2,.8,.045),smoothstep(.05,.6,heat));
                    flame=lerp(flame,float3(4.2,3.5,1.8),smoothstep(.65,1,heat));
                    result.rgb+=(1-result.a)*alpha*flame;
                    result.a+=(1-result.a)*alpha;
                    if(result.a>.985)break;
                }
                return result;
            }
            ENDCG
        }
    }
}
