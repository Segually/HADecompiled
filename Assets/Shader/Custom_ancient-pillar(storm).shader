Shader "Custom/ancient-pillar(storm)"
{
	Properties
	{
		_MainTex ("Base (RGB)", 2D) = "white" {}
		_OverlayTex ("Overlay (RGBA)", 2D) = "white" {}
		_Color ("Base Tint", Color) = (1,1,1,1)
	}

	SubShader
	{
		Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
		LOD 150

		Pass
		{
			Tags { "LightMode" = "ForwardBase" }

			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_fwdbase
			#pragma multi_compile _ FOG_LINEAR
			#include "UnityCG.cginc"
			#include "Lighting.cginc"

			sampler2D _MainTex;
			float4 _MainTex_ST;
			sampler2D _OverlayTex;
			fixed4 _Color;

			struct v2f
			{
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
				half3 normal : TEXCOORD1;
				half3 lightDir : TEXCOORD2;
				float fogFactor : TEXCOORD3;
			};

			v2f vert (appdata_base v)
			{
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
				o.normal = UnityObjectToWorldNormal(v.normal);
				float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				o.lightDir = _WorldSpaceLightPos0.w == 0 ? _WorldSpaceLightPos0.xyz : _WorldSpaceLightPos0.xyz - worldPos;
				#if defined(FOG_LINEAR)
				o.fogFactor = o.pos.z * unity_FogParams.z + unity_FogParams.w;
				#else
				o.fogFactor = 1;
				#endif
				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				half ndl = saturate(dot(normalize(i.normal), normalize(i.lightDir)));
				half3 light = ndl * _LightColor0.rgb + UNITY_LIGHTMODEL_AMBIENT.rgb;
				fixed3 base = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
				fixed4 overlay = tex2D(_OverlayTex, i.uv);
				fixed3 col = lerp(base * light, overlay.rgb, overlay.a);
				col = lerp(unity_FogColor.rgb, col, saturate(i.fogFactor));
				return fixed4(col, 1);
			}
			ENDCG
		}
	}

	Fallback "Mobile/Diffuse"
}
