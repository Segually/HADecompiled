// Fog computed in the shader from unity_FogParams, so it follows the fog mode at runtime
// without needing fog keywords.
float HAFogFactor (float eyeDistance)
{
	float expFog = min(exp2(-eyeDistance * unity_FogParams.y), 1.0);
	float exp2Arg = eyeDistance * unity_FogParams.x;
	float factor = unity_FogParams.x > 0.000001 ? exp2(-exp2Arg * exp2Arg) : 1.0;
	if (unity_FogParams.y > 0.000001) factor = expFog;
	if (abs(unity_FogParams.z) > 0.000001)
		factor = saturate(eyeDistance * unity_FogParams.z + unity_FogParams.w);
	return factor;
}

float HAEyeDistance (float4 objectPos)
{
	float3 worldPos = mul(unity_ObjectToWorld, objectPos).xyz;
	return max(-mul(UNITY_MATRIX_V, float4(worldPos, 1.0)).z, 0.0);
}
