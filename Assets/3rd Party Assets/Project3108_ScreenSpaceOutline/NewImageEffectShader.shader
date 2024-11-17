Shader "Hidden/NewImageEffectShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _OutputColor("Output Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Cull Back
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _OutputColor;

            fixed4 frag(v2f_img i) : SV_Target
            {
                return _OutputColor;
            }
            ENDCG
        }
    }
}
