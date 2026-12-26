Shader "Sprites/DefaultFog"
{
	Properties
	{
		_MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Color) = (1,1,1,1)
		[MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
		[HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
		[HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
		[PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
		[PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
	}

	SubShader
	{
		Tags
		{
			"Queue" = "Transparent"
			"IgnoreProjector" = "True"
			"RenderType" = "Transparent"
			"PreviewType" = "Plane"
			"CanUseSpriteAtlas" = "True"
		}

		Cull Off
		Lighting Off
		ZWrite Off
		Blend One OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 2.0
			#pragma multi_compile_local _ PIXELSNAP_ON
			#pragma multi_compile _ ETC1_EXTERNAL_ALPHA
			#pragma multi_compile _ FOG_LINEAR
			#include "UnitySprites.cginc"

			struct v2f_fog
			{
				float4 vertex : SV_POSITION;
				fixed4 color : COLOR;
				float2 texcoord : TEXCOORD0;
				float fog : TEXCOORD1;
			};

			v2f_fog vert (appdata_t IN)
			{
				v2f_fog OUT;
				float4 pos = UnityFlipSprite(IN.vertex, _Flip);
				OUT.vertex = UnityObjectToClipPos(pos);
				#if defined(PIXELSNAP_ON)
				OUT.vertex = UnityPixelSnap(OUT.vertex);
				#endif
				OUT.texcoord = IN.texcoord;
				OUT.color = IN.color * _Color * _RendererColor;
				#if defined(FOG_LINEAR)
				OUT.fog = saturate(OUT.vertex.z * unity_FogParams.z + unity_FogParams.w);
				#else
				OUT.fog = 1;
				#endif
				return OUT;
			}

			fixed4 frag (v2f_fog IN) : SV_Target
			{
				fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;
				float factor = IN.fog;
				fixed3 fogColor = unity_FogColor.rgb * c.a;
				c.rgb = lerp(fogColor, c.rgb * c.a, factor);
				return c;
			}
			ENDCG
		}
	}
}
