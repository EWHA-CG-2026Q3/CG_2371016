Shader "CG/S23 Reference/Outline"
{
    Properties { _OutlineColor ("Outline Color", Color) = (0.02,0.04,0.03,1) _OutlineWidth ("Outline Width", Range(0,0.08)) = 0.025 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct V { float4 positionHCS:SV_POSITION; };
            V vert(A i) { V o; float3 p=i.positionOS.xyz+normalize(i.normalOS)*_OutlineWidth; o.positionHCS=TransformObjectToHClip(p); return o; }
            half4 frag(V i):SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
