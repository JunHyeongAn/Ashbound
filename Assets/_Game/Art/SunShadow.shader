Shader "Ashbound/SunShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Alpha", 2D) = "white" {}
        _Opacity ("Opacity", Range(0,1)) = 0.46
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Opacity;
            CBUFFER_END
            struct AshShadowInput { float3 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct AshShadowOutput { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            AshShadowOutput Vert(AshShadowInput input)
            {
                AshShadowOutput output;
                output.position = TransformObjectToHClip(input.vertex);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(AshShadowOutput input) : SV_Target
            {
                // 원본의 투명 영역은 제외하고 시트의 실루엣만 사용한다.
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                return half4(0.032, 0.023, 0.058, alpha * _Opacity);
            }
            ENDHLSL
        }
    }
}
