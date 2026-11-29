Shader "CG/S23 Reference/Toon"
{
    Properties { _BaseColor ("Base Color", Color) = (0.8,0.8,0.8,1) _ToonSteps ("Toon Bands", Range(2,6)) = 4 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Toon"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _ToonSteps;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct V { float4 positionHCS:SV_POSITION; float3 normalWS:TEXCOORD0; half4 color:COLOR; };
            V vert(A i) { V o; o.positionHCS=TransformObjectToHClip(i.positionOS.xyz); o.normalWS=TransformObjectToWorldNormal(i.normalOS); o.color=i.color; return o; }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normalWS); Light l=GetMainLight();
                float d=saturate(dot(n,l.direction)); float steps=max(2.0,_ToonSteps);
                float band=floor(d*(steps-1.0)+0.5)/(steps-1.0);
                return half4(_BaseColor.rgb*i.color.rgb*(SampleSH(n)+l.color*band),1);
            }
            ENDHLSL
        }
    }
}
