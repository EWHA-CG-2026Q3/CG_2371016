Shader "CG/S25/Shield"
{
    Properties
    {
        _Opacity ("Opacity", Range(0,1)) = 0.32
        _BodyColor ("Body Color", Color) = (0.10,0.62,0.90,1)
        _RimColor ("Rim Color", Color) = (0.35,0.92,1,1)
        _RimPower ("Rim Power", Range(0.5,8)) = 2.8
        _RimStrength ("Rim Strength", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "S25Shield"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Opacity;
                float4 _BodyColor;
                float4 _RimColor;
                float _RimPower;
                float _RimStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewWS);
                float fresnel = pow(saturate(1.0 - abs(dot(n, v))), _RimPower);
                float rim = saturate(fresnel * _RimStrength);
                float edge = smoothstep(0.12, 0.82, rim);
                float alpha = saturate(max(edge * _RimColor.a, _Opacity * _BodyColor.a * 0.56));
                float3 color = lerp(_BodyColor.rgb, _RimColor.rgb, edge);
                color += _RimColor.rgb * rim * 0.22;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
