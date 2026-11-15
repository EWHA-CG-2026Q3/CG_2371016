Shader "CG/S17_MyTexture"
{
    Properties { _BaseMap ("Base Map", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            sampler2D _BaseMap;

            void vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0,
                      out float2 uvOut : TEXCOORD0, out float4 positionCS : SV_POSITION)
            {
                uvOut = uv;
                positionCS = TransformObjectToHClip(positionOS);
            }

            float4 frag(float2 uv : TEXCOORD0) : SV_Target
            {
                // D3 is the fourth column and third row from the top in a 4x4 grid.
                float2 p = uv * 0.25 + float2(0.75, 0.25);
                return tex2D(_BaseMap, p);
            }
            ENDHLSL
        }
    }
}
