void ScaleUV_float(float2 UV, float Scale, float2 Pivot, out float2 Out)
{
    Out = (UV - Pivot) * Scale + Pivot;
}

void AlphaBlending_float(float4 Source, float4 Destination, out float4 Out)
{
    // SrcAlpha OneMinusSrcAlpha
    Out = Source * Source.a + Destination * (1 - Source.a);
}
