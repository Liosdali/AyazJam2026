Shader "IstenmeyenMiras/FloorLighting"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend DstColor Zero
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _LightMap, _MotionMap;
            float4 _PlayerLight, _FloorPixels;
            float _Ambient;
            struct Interpolators { float4 pos : SV_POSITION; float2 pixels : TEXCOORD0; };
            Interpolators vert(appdata_base v)
            {
                Interpolators o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.pixels = mul(unity_ObjectToWorld, v.vertex).xy * 16.0;
                return o;
            }
            fixed4 frag(Interpolators i) : SV_Target
            {
                float2 uv = i.pixels / _FloorPixels.xy;
                float3 motion = tex2D(_MotionMap, uv).rgb;
                float pulse = 1.0 + motion.r * sin(6.283185 * (motion.g * 16.0 * _PlayerLight.w + motion.b));
                float3 worldLight = saturate(tex2D(_LightMap, uv).rgb * pulse);
                float player = 1.0 - smoothstep(_PlayerLight.z * 0.72, _PlayerLight.z, distance(i.pixels, _PlayerLight.xy));
                return fixed4(lerp(_Ambient.xxx, 1.0, max(worldLight, player)), 1);
            }
            ENDCG
        }
    }
}
