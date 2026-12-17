Shader "CodingRiver/FogOfWar/FogRevealDissolve"
{
	Properties
	{
		[Header(General)]
			_CloudTint ("Cloud Tint", Color) = (1,1,1,1)
			_BGColor ("BGColor", Color) = (0.2649222,0.3700036,0.5147059,1)
			_Color("Main Color", Color) = (1,1,1,1)
			_FogColor("Fog Color", Color) = (1,1,1,1)
			_LightingIntensity("Lighting Intensity (float)", float) = 1
			_MainTex("Main Texture", 2D) = "white" {}
			_MainTex2("Main Texture2", 2D) = "white" {}
			_TillingOffset("Tilling & Offset", Vector) = (1,1,0,0)
			_MaskTex("_MaskTex", 2D) = "white" { }
			_MaskTex2("_MaskTex2", 2D) = "white" { }
			[Toggle]_EnableMaskTex2("_EnableMaskTex2", Float) = 0
			_MaskPower("MaskPower", Range(0,1)) = 1
            [HideInInspector] _DissolveBefore ("Previous coverage", 2D) = "white" {}
            [HideInInspector] _DissolveAfter ("Current coverage", 2D) = "black" {}
[Header(Dissolve)]
			_NoiseTex("Noise Tex", 2D) = "white" {}
			_revealProgress("Reveal Progress", Range(0,1)) = 1
			[HDR]_DissolveColorA("Dissolve Color A", Color) = (0,0,0,0)
			[HDR]_DissolveColorB("Dissolve Color B", Color) = (1,1,1,1)
			_ColorFactorA("ColorFactorA", Range(0,1)) = 0.7
			_ColorFactorB("ColorFactorB", Range(0,1)) = 0.8
			
			_DissolveColor("DissolveColor", Color) = (1,0,0,1)                         
		    _AddColor("AddColor", Color) = (1,1,0,1)
	    	_DissSize("Value", Range(0,1)) = 0.1
		
[Space(30)]
			_CloudSoftness("Cloud Density", Range(0,1)) = 1
			_alpha1("alpha1", Range(0,1)) = 1	
			_alpha2("alpha2",Range(0,1)) = 1	
			_rotate("rotate", int) = 1			
			_rotate2("rotate2", int) = 2			

		[Header(Shadow)]
			[Toggle]_EnableShadow("EnableShadow", Float) = 0
			_ShadowColor("Shadow Color", Color) = (1,1,1,1)
			_ShadowThrehold("ShadowThrehold (float)", Range(0, 10)) = 0
		[Header(Waves)]
			_WindXSpeed("Wind Speed X", Float) = 1
			_WindYSpeed("Wind Speed Y", Float) = 1
			_WindXSpeed2("Wind Speed X 2", Float) = 1
			_WindYSpeed2("Wind Speed Y 2", Float) = 1
	}

	SubShader
	{
		Tags{ "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
		LOD 200
		pass
		{
			Zwrite off
			Ztest off
			Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
			Cull back

			CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
#include "UnityLightingCommon.cginc"	

			fixed4 _BGColor;
			fixed4 _FogColor;
			fixed _LightingIntensity;
			fixed _alpha1;
			fixed _alpha2;
			sampler2D _MainTex;
			fixed4 _MainTex_ST;
			sampler2D _MainTex2;

			sampler2D _NoiseTex;
			fixed4 _NoiseTex_ST;
			float _ColorFactorA;
			float _ColorFactorB;
			fixed4 _DissolveColorA;
			fixed4 _DissolveColorB;
			half _DissSize;
			half4 _DissolveColor;
			half4 _AddColor;

			sampler2D _MaskTex;
			fixed4 _MaskTex_ST;
			sampler2D _MaskTex2;
			fixed4 _MaskTex2_ST;
			fixed _EnableMaskTex2;
			fixed _CloudSoftness;
			fixed _MaskPower;

			fixed4 _ShadowColor;
			fixed _EnableShadow;
			fixed _ShadowThrehold;

			fixed _WindXSpeed;
			fixed _WindYSpeed;
			fixed _WindXSpeed2;
			fixed _WindYSpeed2;
			half4 _CloudTint;
            float4 _DissolveRect;
            sampler2D _DissolveBefore;
            sampler2D _DissolveAfter;
            float4 _DissolveAfter_TexelSize;

			struct appdata_t
			{
				UNITY_VERTEX_INPUT_INSTANCE_ID
					float4 vertex : POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
				float2 uv2 : TEXCOORD3;
			};

			struct v2f
			{
				UNITY_VERTEX_INPUT_INSTANCE_ID
					float4 vertex : SV_POSITION;
				half4 color : COLOR;
				float2 uv : TEXCOORD0;
				float2 uv2 : TEXCOORD1;
				float4 maskUV : TEXCOORD2;
				float2 noiseUV : TEXCOORD3;
			};

			UNITY_INSTANCING_BUFFER_START(Props)
				UNITY_DEFINE_INSTANCED_PROP(int, _rotate)
				UNITY_DEFINE_INSTANCED_PROP(int, _rotate2)
				UNITY_DEFINE_INSTANCED_PROP(fixed4, _TillingOffset)
				UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
				UNITY_DEFINE_INSTANCED_PROP(fixed, _revealProgress)
				UNITY_INSTANCING_BUFFER_END(Props)

				const fixed  De2Dad = 2 * 3.131592f / 360;

			v2f vert(appdata_t v)
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_TRANSFER_INSTANCE_ID(v, o);
				fixed4 tiling = UNITY_ACCESS_INSTANCED_PROP(Props, _TillingOffset);
				int rotate = UNITY_ACCESS_INSTANCED_PROP(Props, _rotate);

				o.vertex = UnityObjectToClipPos(v.vertex);
				o.noiseUV = TRANSFORM_TEX(v.uv, _NoiseTex);

				float sinX = sin(De2Dad * rotate * 90);
				float cosX = cos(De2Dad * rotate * 90);
				float2x2 rotationMatrix = float2x2(cosX, -sinX, sinX, cosX);
				o.uv.xy = mul(v.uv.xy - 0.5, rotationMatrix) + 0.5;

				o.uv = o.uv * tiling.xy + tiling.zw;

				int rotate2 = UNITY_ACCESS_INSTANCED_PROP(Props, _rotate2);
				float sinX2 = sin(De2Dad * rotate2 * 90);
				float cosX2 = cos(De2Dad * rotate2 * 90);
				float2x2 rotationMatrix2 = float2x2(cosX2, -sinX2, sinX2, cosX2);
				o.uv2.xy = mul(v.uv.xy - 0.5, rotationMatrix2) + 0.5;

				o.uv2 = o.uv2 * tiling.xy + tiling.zw;

				o.color = v.color;

				o.maskUV.xy = TRANSFORM_TEX(v.uv, _MaskTex);
                o.maskUV.zw = TRANSFORM_TEX(v.uv2, _MaskTex2);
				return o;
			}

			fixed4 frag(v2f i) : SV_Target
			{

				UNITY_SETUP_INSTANCE_ID(i);
				
                float2 fromMin = i.maskUV.xy - _DissolveRect.xy;
                float2 fromMax = _DissolveRect.zw - i.maskUV.xy;
                // A softened neighbour and the bilinear footprint extend beyond the logical block.
                float2 extent = min(fromMin, fromMax) + 1.5 * _DissolveAfter_TexelSize.xy;
                clip(min(extent.x, extent.y));
                float before = tex2D(_DissolveBefore, i.maskUV.xy).a;
                float after = tex2D(_DissolveAfter, i.maskUV.xy).a;
                clip(before - after - 0.00001);
                fixed progress = UNITY_ACCESS_INSTANCED_PROP(Props, _revealProgress);
				fixed4 col = i.color;

				fixed4 mainColor = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
				fixed4 MainTex = tex2D(_MainTex, i.uv);
				fixed4 MainTex2 = tex2D(_MainTex2, i.uv2);

                // Two samples of the same cloud cancel its high DC offset. This keeps
                // the transition distributed over time even with a pale noise texture.
                float2 localUV = fromMin / max(_DissolveRect.zw - _DissolveRect.xy, 0.0001);
                float noise = tex2D(_NoiseTex, localUV).r - tex2D(_NoiseTex, 1.0 - localUV).r;
                float radial = length(localUV - 0.5) * 1.41421356;
                float threshold = saturate(lerp(0.5, radial, 0.35) + 2.5 * noise);
                // Keep the soft perimeter covered until the cloud front reaches it.
                float2 edge = min(localUV, 1.0 - localUV);
                float interior = smoothstep(0.0, 0.2, min(edge.x, edge.y));
                threshold = lerp(0.5 + 0.5 * threshold, threshold, interior);
                float front = lerp(-0.1, 1.1, saturate(progress));
                float coverage = smoothstep(front - 0.1, front + 0.1, threshold);

				fixed3 avg = normalize(MainTex.rgb * mainColor + MainTex2.rgb * _FogColor);
				fixed avga = saturate(MainTex.a *_alpha1 + MainTex2.a*_alpha2);
				MainTex = fixed4(avg - _BGColor.rgb,avga);
				fixed4 useRgb;

				if (_EnableShadow)
				{
					fixed texAlpha = MainTex.a * _ShadowThrehold;
					useRgb = _ShadowColor * (1 - texAlpha) + texAlpha * MainTex * _FogColor;
				}
				else
				{
					useRgb = MainTex * _FogColor;
				}
				col.rgb *= useRgb.rgb;
				col.a *= pow(useRgb.a, 1 - _CloudSoftness);
				col.rgb *= (_CloudTint.rgb * _LightingIntensity);

				fixed4 maskAlpha = fixed4(0, 0, 0, 0);

				maskAlpha += tex2D(_MaskTex, i.maskUV.xy);

				maskAlpha.a = clamp(maskAlpha.a, 0, 1);

				col.a *= maskAlpha.a;

                if (_EnableMaskTex2)
                {
                    float mask = saturate(tex2D(_MaskTex2, i.maskUV.zw).r + _MaskPower);
                    col.a *= 1.0 - mask;
                }
                // Match the base fog's varying opacity. With source-over blending:
                // oldAlpha = overlayAlpha + (1 - overlayAlpha) * newAlpha.
                float opacity = saturate(col.a);
                float newAlpha = opacity * after;
                float restore = opacity * (before - after) / max(1.0 - newAlpha, 0.00001);
                col.a = saturate(restore) * coverage;
				return  col;
			}
			ENDCG
		}
	}
}
