Shader "CodingRiver/FogOfWar/DynamicVisionFog"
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
[Header(Dissolve)]
			_NoiseTex("Noise Tex", 2D) = "white" {}
			_revealProgress("Reveal Progress", Range(0,1)) = 1
			[HDR]_DissolveColorA("Dissolve Color A", Color) = (0,0,0,0)
			[HDR]_DissolveColorB("Dissolve Color B", Color) = (1,1,1,1)
			_ColorFactorA("ColorFactorA", Range(0,1)) = 0.7
			_ColorFactorB("ColorFactorB", Range(0,1)) = 0.8
[Space(30)]
			_BlurOffset("BlurOffset", Range(0.00,0.02)) = 0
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
		[Header(FogView)]
			_Amount("Amount", Float) = 0.1	
	}

	SubShader
	{
		Tags{ "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent"}
		LOD 300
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
			
			sampler2D _MaskTex;
			float4 _MaskTex_ST;
			sampler2D _MaskTex2;
			float4 _MaskTex2_ST;
			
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
			float _BlurOffset;
			half4 _CloudTint;

            float _Radius;
            float _Amount;
            float _PlayerPosArray[15];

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
				float3 worldPos : TEXCOORD4;
			};

			UNITY_INSTANCING_BUFFER_START(Props)
				UNITY_DEFINE_INSTANCED_PROP(int, _rotate)
				UNITY_DEFINE_INSTANCED_PROP(int, _rotate2)
				UNITY_DEFINE_INSTANCED_PROP(fixed4, _TillingOffset)
				UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
				UNITY_DEFINE_INSTANCED_PROP(fixed, _revealProgress)
			UNITY_INSTANCING_BUFFER_END(Props)

			const fixed  De2Dad = 2 * 3.131592f / 360 ;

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

				o.uv.x += _WindXSpeed * _Time.y;
				o.uv.y += _WindYSpeed * _Time.y;
				
				int rotate2 = UNITY_ACCESS_INSTANCED_PROP(Props, _rotate2);
				float sinX2 = sin(De2Dad * rotate2 * 90);
				float cosX2 = cos(De2Dad * rotate2 * 90);
				float2x2 rotationMatrix2 = float2x2(cosX2, -sinX2, sinX2, cosX2);
				o.uv2.xy = mul(v.uv.xy - 0.5, rotationMatrix2) + 0.5;
				
				o.uv2 = o.uv2 * tiling.xy + tiling.zw;

				o.uv2.x += _WindXSpeed2 * _Time.y;
				o.uv2.y += _WindYSpeed2 * _Time.y;
				o.color = v.color;

				o.maskUV.xy = TRANSFORM_TEX(v.uv, _MaskTex);
				if(_EnableMaskTex2)
				{
				    o.maskUV.zw = TRANSFORM_TEX(v.uv2, _MaskTex2);
				}

				o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				return o;
			}

			fixed4 frag(v2f i) : SV_Target
			{

				UNITY_SETUP_INSTANCE_ID(i);
				fixed progress = UNITY_ACCESS_INSTANCED_PROP(Props, _revealProgress);
				fixed4 col = i.color;

				fixed4 mainColor = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
				fixed4 MainTex = tex2D(_MainTex, i.uv);
                fixed4 MainTex2 = tex2D(_MainTex2, i.uv2);
				
				fixed3 avg = normalize(MainTex.rgb * mainColor + MainTex2.rgb * _FogColor);
				fixed avga = saturate (MainTex.a *_alpha1 + MainTex2.a*_alpha2) ;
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

				float4 maskCol = tex2D(_MaskTex, i.maskUV.xy);

				{
					float4 uv01 = i.maskUV.xyxy + _BlurOffset * float4(0, 1, 0, -1);
					float4 uv10 = i.maskUV.xyxy + _BlurOffset * float4(1, 0, -1, 0);

					fixed4 maskAlpha = fixed4(0, 0, 0, 0);
					float dis1 = 0.1;

					maskAlpha += 0.6 * tex2D(_MaskTex, i.maskUV.xy);
					maskAlpha += dis1 * tex2D(_MaskTex, uv01.xy);
					maskAlpha += dis1 * tex2D(_MaskTex, uv01.zw);
					maskAlpha += dis1 * tex2D(_MaskTex, uv10.xy);
					maskAlpha += dis1 * tex2D(_MaskTex, uv10.zw);

					maskAlpha.a = clamp(maskAlpha.a, 0, 1);

					float colborder = (1-(maskAlpha.a * maskCol.a + (1 - maskCol.a)))*2;
					col.a *= clamp((maskAlpha.a * maskCol.a + colborder), 0 ,1);

				}
				
				if(_EnableMaskTex2)
				{
                    float4 maskColor2 = saturate(tex2D(_MaskTex2, i.maskUV.zw)+_MaskPower);
                    col.a *= maskColor2.a;
				}

                float v=1;
                for(int m=0;m<5;m++)
                {
                    float _x=_PlayerPosArray[m*3+0];
                	float _z=_PlayerPosArray[m*3+1];
                	float _r=_PlayerPosArray[m*3+2];
                    if (_r <= 0) continue;
                    float dist=distance(i.worldPos.xz, float2(_x,_z));
                    float v1=dist/(_r+0.0001);
                    v=min(v,v1);
                }                
                v= smoothstep(_Amount, 1.0, v);
                v=saturate(v);

                col.a*=v;

				return  col ;
			}
		ENDCG
		}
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
			float _BlurOffset;
			half4 _CloudTint;

            float _Radius;
            float _Amount;
            float _PlayerPosArray[15];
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
				float3 worldPos : TEXCOORD4;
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
				if (_EnableMaskTex2)
				{
					o.maskUV.zw = TRANSFORM_TEX(v.uv2, _MaskTex2);
				}

				o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				return o;
			}

			fixed4 frag(v2f i) : SV_Target
			{

				UNITY_SETUP_INSTANCE_ID(i);
			fixed progress = UNITY_ACCESS_INSTANCED_PROP(Props, _revealProgress);
			fixed4 col = i.color;

			fixed4 mainColor = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
			fixed4 MainTex = tex2D(_MainTex, i.uv);
			fixed4 MainTex2 = tex2D(_MainTex2, i.uv2);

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

			float4 maskCol = tex2D(_MaskTex, i.maskUV.xy);

			{

				fixed4 maskAlpha = fixed4(0, 0, 0, 0);

				maskAlpha += tex2D(_MaskTex, i.maskUV.xy);

				maskAlpha.a = clamp(maskAlpha.a, 0, 1);

				float colborder = (1 - (maskAlpha.a * maskCol.a + (1 - maskCol.a))) * 2;
				col.a *= clamp((maskAlpha.a * maskCol.a + colborder), 0 ,1);
			}

			if (_EnableMaskTex2)
			{
				float4 maskColor2 = saturate(tex2D(_MaskTex2, i.maskUV.zw) + _MaskPower);
				col.a *= maskColor2.a;
			}

                float v=1;
				
                for(int m=0;m<5;m++)
                {
                    float _x=_PlayerPosArray[m*3+0];
                	float _z=_PlayerPosArray[m*3+1];
                	float _r=_PlayerPosArray[m*3+2];
                    if (_r <= 0) continue;
                    float dist=distance(i.worldPos.xz, float2(_x,_z));
                    float v1=dist/(_r+0.0001);
                    v=min(v,v1);
                }                
                v= smoothstep(_Amount, 1.0, v);
                v=saturate(v);

                col.a*=v;
				
			return  col;
			}
				ENDCG
		}
	}
}
