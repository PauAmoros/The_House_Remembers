Shader "THR/Contorno"
{
    Properties { _Centro ("Centro local", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Centro;
            CBUFFER_END
            float4 Vert(float3 positionOS : POSITION) : SV_POSITION
            {
                float3 pos = TransformWorldToView(TransformObjectToWorld(positionOS));
                float3 centro = TransformWorldToView(TransformObjectToWorld(_Centro.xyz));
                float2 delta = pos.xy - centro.xy;
                float2 dir = delta * rsqrt(max(dot(delta,delta), 1e-7));
                pos.xy += dir * abs(pos.z) * 0.0038;
                pos.z -= 0.008;
                return mul(UNITY_MATRIX_P, float4(pos,1));
            }
            half4 Frag() : SV_Target
            {
                return half4(1, .83, .51, .38 + .06 * sin(_Time.y * 3));
            }
            ENDHLSL
        }
    }
}
