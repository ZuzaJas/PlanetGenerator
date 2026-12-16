
Shader "Custom/VertexColorUnlit"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Dane, które shader odbiera z Mesh
            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            // Dane przekazywane z Vertex Shader
            // do Fragment Shader
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color : TEXCOORD0;
            };

            // Vertex Shader
            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                OUT.positionHCS =
                    TransformObjectToHClip(IN.positionOS.xyz);

                // Przekazujemy kolor wierzchołka dalej
                OUT.color = IN.color;

                return OUT;
            }

            // Fragment Shader
            half4 frag(Varyings IN) : SV_Target
            {
                // Zwracamy interpolowany kolor
                // zamiast koloru materiału
                return IN.color;
            }

            ENDHLSL
        }
    }
}
