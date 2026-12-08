Shader "EscapeRoom/Oculaire"
{
    Properties { _MainTex("Voûte étoilée", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Background" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _Stars[8];
            float4 _Pointer;
            float _Step, _Hover, _Error;

            struct Attributes { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; float3 eyeRay : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = TransformObjectToHClip(input.vertex.xyz);
                o.direction = input.vertex.xyz;
                o.eyeRay = TransformWorldToView(TransformObjectToWorld(input.vertex.xyz));
                return o;
            }
            float stroke(float2 p, float2 a, float2 b, float width)
            {
                float2 delta = b - a;
                float t = saturate(dot(p-a,delta)/max(dot(delta,delta),0.00001));
                return 1-smoothstep(width,width+0.0015,length(p-a-t*delta));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.direction);
                float2 uv = float2(0.5+atan2(d.x,d.z)/6.2831853,0.5+asin(clamp(d.y,-1,1))/3.14159265);
                float3 c = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                float3 gold = float3(1.0,0.63,0.20);
                if (d.z > 0.82)
                {
                    float2 p = d.xy / d.z;
                    [unroll] for (int k=0;k<8;k++)
                    {
                        float2 delta=p-_Stars[k].xy;
                        float r=length(delta);
                        float3 tint=k<_Step ? gold : float3(.73,.85,1);
                        float intensity=0.9*exp(-r*210)+0.22*exp(-r*56);
                        float spike=exp(-abs(delta.x)*1200-abs(delta.y)*121)+exp(-abs(delta.y)*1200-abs(delta.x)*121);
                        c += tint*(intensity+0.29*spike);
                        if (abs(k-_Hover)<0.25) c+=.55*tint*(1-smoothstep(.001,.0025,abs(r-.015)));
                        int nextIndex=k==7 ? 1 : k+1;
                        bool complete=k==7 ? _Step>=8 : _Step>k+1;
                        c+=stroke(p,_Stars[k].xy,_Stars[nextIndex].xy,.00065)*(complete ? gold*.90 : float3(.023,.032,.045));
                    }
                }
                float aim=length(d-_Pointer.xyz);
                c += lerp(float3(.35,.63,.79),float3(1,.18,.07),_Error)*
                    (1-smoothstep(.0007,.0025,abs(aim-.0075)));
                float periphery = length(normalize(i.eyeRay).xy);
                float aperture = 1.0 - smoothstep(0.63, 0.93, periphery);
                return half4(c * aperture,1);
            }
            ENDHLSL
        }
    }
}
