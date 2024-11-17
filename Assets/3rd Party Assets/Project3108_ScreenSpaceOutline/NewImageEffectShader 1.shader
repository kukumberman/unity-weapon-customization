Shader "Hidden/NewImageEffectShader 1"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}

        [Header(Gaussian Blur)]
        _Kernel("Kernel", int) = 3
        _Spread("Spread", float) = 1

        [Header(Outline)]
        _OutlineColor("Outline Color", Color) = (1, 1, 1, 1)
        _Intensity("Intensity", Float) = 1
        [Toggle]
        _HardEdge("Hard Edge", Float) = 0
        _Threshold("Threshold", Range(0.01, 1)) = 0.5
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        // 0
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            int _Kernel;
            float _Spread;

            float gaussianFormula(int x, int y, float spread)
            {
                static const float TWO_PI = 6.28319;
                static const float E = 2.71828;
                float sigmaSqu = spread * spread;
                float result = (1.0 / sqrt(TWO_PI * sigmaSqu)) * pow(E, -(float(x * x) + float(y * y)) / (2.0 * sigmaSqu));
                return result;
            }

            float3 gaussianBlur(sampler2D tex, float2 texelSize, float2 uv, uint kernel, float spread)
            {
                int upper = (kernel - 1) / 2;
                int lower = -upper;

                float kernelSum = 0.0;

                float3 result = 0;

                for (int x = lower; x <= upper; x++)
                {
                    for (int y = lower; y <= upper; y++)
                    {
                        float gaussian = gaussianFormula(x, y, spread);
                        kernelSum += gaussian;
                        float2 offset = float2(texelSize.x * float(x), texelSize.y * float(y));
                        result += gaussian * tex2D(tex, uv + offset).xyz;
                    }
                }

                result /= kernelSum;

                return result;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                if (_Kernel >= 3)
                {
                    fixed3 blur = gaussianBlur(_MainTex, _MainTex_TexelSize.xy, i.uv, _Kernel, _Spread);
                    return fixed4(blur, 1);
                }
                else
                {
                    return tex2D(_MainTex, i.uv);
                }
            }
            
            ENDCG
        }

        // 1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MaskTexture;

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed3 blur = tex2D(_MainTex, i.uv).rgb;
                fixed3 mask = tex2D(_MaskTexture, i.uv);
                fixed3 diff = saturate(blur - mask);

                return fixed4(diff, 1);
            }
            ENDCG
        }

        // 2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Outline;
            fixed4 _OutlineColor;
            float _Intensity;
            float _HardEdge;
            float _Threshold;

            fixed4 blend(fixed4 src, fixed4 dst)
            {
                return src * 1 + dst * (1 - src.a);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 screenColor = tex2D(_MainTex, i.uv);
                fixed outline = tex2D(_Outline, i.uv).r * _Intensity;
                outline = saturate(outline);

                if (_HardEdge > 0)
                {
                    outline = step(_Threshold, outline);
                }
                
                fixed4 outlineColor = outline * _OutlineColor;
                return blend(outlineColor, screenColor);
            }
            ENDCG
        }
    } 
}
