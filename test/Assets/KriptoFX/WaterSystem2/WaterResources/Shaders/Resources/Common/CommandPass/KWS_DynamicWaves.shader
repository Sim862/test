Shader "Hidden/KriptoFX/KWS/DynamicWaves"
{
	Properties
	{
		_MainTex ("Base (RGB)", 2D) = "" { }
	}

	HLSLINCLUDE

	#define KWS_USE_DYNAMIC_WAVES
	
	#include "../../Common/KWS_WaterHelpers.cginc"
	Texture2D _SourceRT;
	float4 _SourceRT_TexelSize;
	float4 _SourceRTHandleScale;
	
	struct vertexInputMaskMesh
	{
		float4 vertex : POSITION;
		float3 uv : TEXCOORD0;
	};

	struct vertexInputMap
	{
		float4 vertex : POSITION;
		float2 uv : TEXCOORD0;
	};

	struct v2fMaskMesh
	{
		float4 pos : SV_POSITION;
		float3 worldPos : TEXCOORD0;
	};

	struct v2fMap
	{
		float4 pos : SV_POSITION;
		float2 uv : TEXCOORD0;
		float3 worldPos : TEXCOORD1;
	};


	struct v2fMaskProcedural
	{
		float4 pos : SV_POSITION;
		uint instanceID : TEXCOORD1;
		float3 worldPos : TEXCOORD2;
		nointerpolation float useWaterIntersection : TEXCOORD3;
	};

	struct MaskFragmentOutput
	{
		float4 data : SV_Target0;
		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			float4 color : SV_Target1;
		#endif
	};
	
	struct MapFragmentOutput
	{
		float4 data : SV_Target0;
		float4 additionalData : SV_Target1;
		float4 normalAndWetMap : SV_Target2;
		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV
		float4 advectedUVMap : SV_Target3;
		#endif
	
	};

	Texture2D KWS_PreviousTarget;
	Texture2D KWS_CurrentTarget;
	Texture2D KWS_CurrentAdditionalTarget;
	Texture2D KWS_PreviousAdditionalTarget;
	Texture2D KWS_CurrentNormalTarget;
	Texture2D KWS_CurrentColorTarget;

	Texture2D KWS_CurrentAdvectedUVTarget;
	Texture2D KWS_DynamicWavesIntersection;

	float4 KWS_DynamicWavesIntersection_TexelSize;
	float4 KWS_CurrentTarget_TexelSize;

	float3 KW_AreaOffset;
	float3 KW_LastAreaOffset;
	float KW_InteractiveWavesPixelSpeed;

	float KWS_DynamicWavesRainStrength;
	float KWS_DynamicWavesWaterSurfaceHeight;
	float KWS_DynamicWavesForce;
	float3 KWS_DynamicWavesForceDirection;
	float KWS_ObstacleIntersectionAlphaFade;
	
	float KWS_MeshIntersectionThreshold;
	float KWS_DynamicWavesGlobalForceScale;
	uint KWS_DynamicWavesUseWaterIntersection;
	uint KWS_DynamicWavesZoneInteractionType;

	uint KWS_CurrentFrame;
	uint KWS_DynamicWavesLodIndex;
	float3 KWS_DynamicWavesCurrentLodPos;

	float KWS_FoamStrengthRiver;
	float KWS_FoamStrengthShoreline;
	float KWS_FoamDisappearSpeedShoreline;
	float KWS_FoamDisappearSpeedRiver;
	float KWS_EvaporationRate;

	static const float2 QuadIndex[6] =
	{
		float2(-0.5, -0.5),
		float2(-0.5, 0.5),
		float2(0.5, 0.5),
		float2(0.5, 0.5),
		float2(0.5, -0.5),
		float2(-0.5, -0.5)
	};
	
	float sphIntersect(float3 ro, float3 rd, float4 sph)
	{
		float3 oc = ro - sph.xyz;
		float b = dot(oc, rd);
		float c = dot(oc, oc) - sph.w * sph.w;
		float h = b * b - c;
		if (h < 0.0) return -1.0;
		h = sqrt(h);
		return -b - h;
	}

	#define DYNAMIC_WAVES_MASK_OBSTACLE 1

	v2fMaskMesh vertMaskMesh(vertexInputMaskMesh v)
	{
		v2fMaskMesh o;
		o.pos = LocalPosToToClipPosOrtho(v.vertex.xyz);
		o.worldPos = LocalToWorldPos(v.vertex.xyz);
		return o;
	}

	v2fMaskProcedural vertMaskProcedural(uint instanceID : SV_InstanceID, float4 vertex : POSITION)
	{
		v2fMaskProcedural o;
		KWS_DynamicWavesMask data = KWS_DynamicWavesMaskBuffer[instanceID];
		float3 worldPos = mul(data.matrixTRS, float4(vertex.xyz, 1)).xyz;

		
		o.pos = WorldPosToToClipPosOrtho(worldPos);
		o.worldPos = worldPos;
		o.instanceID = instanceID;
		o.useWaterIntersection = data.useWaterIntersection;

		return o;
	}
	
	v2fMap vertMap(vertexInputMap v)
	{
		v2fMap o;
		o.pos = LocalPosToToClipPosOrtho(v.vertex.xyz);
		o.uv = v.uv;
		o.worldPos = LocalToWorldPos(v.vertex.xyz);
		return o;
	}

	v2fMap vertBakePostprocessing(uint vertexID : SV_VertexID)
	{
		v2fMap o;
		o.pos = GetTriangleVertexPosition(vertexID);
		o.uv = GetTriangleUVScaled(vertexID);
		o.worldPos = 0;
		return o;
	}
	

	MaskFragmentOutput fragDrawMesh(v2fMaskMesh i) 
	{
		MaskFragmentOutput o = (MaskFragmentOutput)0;
		
		float force = clamp(KWS_DynamicWavesForce, -1, 1) * 0.5 + 0.5;
		o.data = float4(force,  0.5,  0.5, KWS_ObstacleIntersectionAlphaFade);
	
		return o;
		
	}


	MaskFragmentOutput fragDrawProcedural(v2fMaskProcedural i) 
	{
		MaskFragmentOutput o = (MaskFragmentOutput)0;

		KWS_DynamicWavesMask data = KWS_DynamicWavesMaskBuffer[i.instanceID];
		float halfSize = KWS_MAX(data.size) * 0.5;
		float intersectionAlpha = 1;

		float2 zoneUV = GetDynamicWavesUV(i.worldPos);
		float4 dynamicWaves = GetDynamicWavesZone(zoneUV);

		//float currentHeight = dynamicWaves.z + dynamicWaves.w + KWS_WaterLevel;

		//if (i.worldPos.y < currentHeight)
		//{
		//	o.data = float4(0.5, 0.5, 0.5, 0);
		//	return o;
		//};
		
		if (i.useWaterIntersection)
		{
			float currentWaterLevel = GetDynamicWavesHeightOffset(i.worldPos, zoneUV, dynamicWaves);
				
			float intersectionMask = (abs(currentWaterLevel - data.position.y)) / halfSize;
			intersectionAlpha *= 1 - intersectionMask;
		}
		
		data.force = clamp(data.force * 10, -1, 1) * 0.5 + 0.5;
		data.forceDirection.xz = clamp(data.forceDirection.xz, -1, 1) * 0.5 + 0.5;
		
		o.data = float4(data.force * saturate(intersectionAlpha * 5), data.forceDirection.xz, intersectionAlpha);
		
		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			if(data.useColor == 1) o.color = data.color;
		#endif

		return o;
	}

	float FadeWithSoftEdges(float dist, float start, float end, float edgeFraction)
	{
	    float length = end - start;
	    float edge = length * edgeFraction;

	    float fadeIn = saturate((dist - start) / edge);
	    float fadeOut = saturate((end - dist) / edge);

	    return min(fadeIn, fadeOut);
	}
		
	MapFragmentOutput fragMap(v2fMap i) 
	{
		MapFragmentOutput o = (MapFragmentOutput)0;

		float distanceToCamera = GetWorldToCameraDistance(i.worldPos);
		float pixelOffsetRelativeToDistance = saturate((distanceToCamera - 50) * 0.0005) * 20;

	
		float fade = GetDynamicWavesBorderFading(i.uv);
		
		o.data = GetDynamicWavesZone(i.uv);
		float4 data1 = GetDynamicWavesZone(i.uv, float2(-1, 0) * pixelOffsetRelativeToDistance);
		float4 data2 = GetDynamicWavesZone(i.uv, float2(1, 0) * pixelOffsetRelativeToDistance);
		float4 data3 = GetDynamicWavesZone(i.uv, float2(0, -1) * pixelOffsetRelativeToDistance);
		float4 data4 = GetDynamicWavesZone(i.uv, float2(0, 1) * pixelOffsetRelativeToDistance);
		
		o.data.z = dot(float4(data1.z, data2.z, data3.z, data4.z), 0.25);
		o.data.w = KWS_MAX(float4(data1.w, data2.w, data3.w, data4.w));

		float4 additionalData = GetDynamicWavesZoneAdditionalData(i.uv);
		o.additionalData = float4(Pack_UintTo_R8_UNorm(KWS_DynamicWavesZoneID), additionalData.y, additionalData.z, fade);

		float3 normal = GetDynamicWavesZoneNormals(i.uv);
		normal.xz = RotateDynamicWavesCoord(normal.xz);
		
		o.normalAndWetMap.xy = normal.xz * 0.5 + 0.5;
		
		o.data.xyz *= fade;
		//o.additionalData.y *= fade;
		o.normalAndWetMap.xy  = lerp(float2(0.5, 0.5), o.normalAndWetMap.xy, fade);
		o.normalAndWetMap.zw = float2(additionalData.x, additionalData.w);

		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV
			o.advectedUVMap = GetDynamicWavesZoneAdvectedUV(i.uv);
		#endif
		
		return o;
	}

	float4 fragPostprocessing(v2fMap i) : SV_Target
	{
		//float4 data = UnpackSimulation(_SourceRT.SampleLevel(sampler_linear_clamp, i.uv, 0));

		float4 data = GaussianBlur5x5(_SourceRT, sampler_linear_clamp, i.uv, _SourceRT_TexelSize.xy);
		data = UnpackSimulation(data);
		
		float borderFade = GetDynamicWavesBorderFading(i.uv);
		data.xyz *= borderFade;
		
		return PackSimulation(data);
	}

	float4 fragIntersections(v2fMap i) : SV_Target
	{
		float fade = GetDynamicWavesBorderFading(i.uv);
		float waterLevel = GetDynamicWavesZone(i.uv).z;
		
		return waterLevel * saturate(fade * 5);
	}

	
	struct vertexInput
	{
		float4 vertex : POSITION;
		float2 uv : TEXCOORD0;
		uint vertexID : SV_VertexID;
	};
	

	struct v2f
	{
		float4 vertex : SV_POSITION;
		float3 worldPos : TEXCOORD0;
		float2 uv : TEXCOORD1;
	};
	
	v2f vert(vertexInput v)
	{
		v2f o;
		
		o.vertex = GetTriangleVertexPosition(v.vertexID);
		o.uv = GetTriangleUVScaled(v.vertexID);
		float2 worldUV = o.uv * KWS_DynamicWavesZoneSize.xz - KWS_DynamicWavesZoneSize.xz * 0.5;
		worldUV = RotateDynamicWavesCoord(worldUV);
		o.worldPos = float3(worldUV.x, 0, worldUV.y) + KWS_DynamicWavesZonePosition.xyz;
		

		o.uv += KW_AreaOffset.xz;
		return o;
	}

	struct SimulationFragmentOutput
	{
		float4 data : SV_Target0;
		float4 additionalData : SV_Target1;

		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			float4 colorData : SV_Target2;
		#endif
	};

	float RainNoise(float2 p, float threshold)
	{
		p = p * 9757.0 + frac(KWS_Time);
		float3 p3 = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
		p3 += dot(p3, p3.yxz + 33.33);
		float3 noise = frac((p3.xxy + p3.yzz) * p3.zyx);
		return (noise.x * noise.y * noise.z) > threshold;
	}


	#define MINIMUM_WATER_HEIGHT  0.001
	#define GRID_CELL_SIZE 1
	#define TIME_STEP 0.063
	#define GRAVITY 10.0
	#define ADVECT_SPEED 1.25
	#define ADVECT_NOISE_SCALE 1.5

	#define OCEAN_RELAX_RATE      0.002   // 0..1, how much excess free-surface height is removed per frame
	
	SimulationFragmentOutput frag1(v2f i)
	{
		SimulationFragmentOutput o = (SimulationFragmentOutput)0;
		float2 border = KWS_CurrentTarget_TexelSize.xy * 3;

		UNITY_BRANCH
		if (KWS_CurrentFrame < 3)
		{
			o.data = PackSimulation(float4(0, 0, 0, 0));
			o.additionalData = float4(0, 1, 0, 0);
			#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
				o.colorData = float4(0, 0, 0, 0);
			#endif
			return o;
		}
		
		float4 center = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv, 0));
		float4 right = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv + float2(KWS_CurrentTarget_TexelSize.x, 0), 0));
		float4 left = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv - float2(KWS_CurrentTarget_TexelSize.x, 0), 0));
		float4 top = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv + float2(0, KWS_CurrentTarget_TexelSize.y), 0));
		float4 down = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv - float2(0, KWS_CurrentTarget_TexelSize.y), 0));

		float borderFade = GetDynamicWavesBorderFading(i.uv);

		float4 dynamicWaveMask = GetDynamicWavesMask(i.uv);
		dynamicWaveMask.yz = RotateDynamicWavesCoordInverse(dynamicWaveMask.yz);
		
		
		#ifdef KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE
			float rawOrthoDepth = -1000;
		#else
			float rawOrthoDepth = GetWaterOrthoDepth(i.uv);
		#endif
		float dynamicWaveMaskDepth = GetDynamicWavesZoneDepthMaskBicubic(i.uv);
		dynamicWaveMaskDepth = lerp(rawOrthoDepth, dynamicWaveMaskDepth, dynamicWaveMask.a);
		
		float orthoDepth = max(rawOrthoDepth, dynamicWaveMaskDepth);
		
		float wetMapDepth = EncodeDynamicWavesHeight(orthoDepth);
		orthoDepth -= KWS_WaterLevel;
		
		float4 additionalData = KWS_CurrentAdditionalTarget.SampleLevel(sampler_linear_clamp, i.uv, 0);
		//float4 lastCenter = KWS_PreviousAdditionalTarget.SampleLevel(sampler_linear_clamp, i.uv, 0);
		
		float heightLeft = (left.x >= 0.0) ?                 left.z : center.z;
		float heightRight = (center.x <= 0.0) ?                 right.z : center.z;
		float heightDown = (down.y >= 0.0) ?                 down.z : center.z;
		float heightTop = (center.y <= 0.0) ?                 top.z : center.z;

	
		#ifdef KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE
			float MAX_DEPTH_LIMIT = 3.0;
			float maxAverageHeight = MAX_DEPTH_LIMIT * GRID_CELL_SIZE / (GRAVITY * TIME_STEP);
			float heightAdjustment = max(-3, (left.z + right.z + down.z + top.z) / 4.0 - maxAverageHeight);
		#else
			float MAX_DEPTH_LIMIT = 2.0;
			float maxAverageHeight = MAX_DEPTH_LIMIT * GRID_CELL_SIZE / (GRAVITY * TIME_STEP);
			float heightAdjustment = max(orthoDepth > 0 ?          0 : -2, (left.z + right.z + down.z + top.z) / 4.0 - maxAverageHeight);
		#endif

		heightLeft -= heightAdjustment;
		heightRight -= heightAdjustment;
		heightDown -= heightAdjustment;
		heightTop -= heightAdjustment;

		float heightChange = - ((heightRight * center.x - heightLeft * left.x) / GRID_CELL_SIZE
		+ (heightTop * center.y - heightDown * down.y) / GRID_CELL_SIZE);

		center.z += heightChange * TIME_STEP;

		

		#ifdef KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE
			float sdfDepth = 1000;
		#else
			float sdfDepth = GetWaterOrthoDepthSDF(i.uv);
		#endif
		
		float orthoDepthWaterMask = (center.z + orthoDepth) < 1;
		float shorelineMaskFade = saturate(smoothstep(3, 20, sdfDepth)) * orthoDepthWaterMask;
		float shorelineMask = saturate(smoothstep(0, 5, sdfDepth)) * orthoDepthWaterMask;


		
		////advection
		float zFade = (orthoDepth - 0.5 > 0) ?  saturate(center.z * 20) : 1;
		
		float dt = -ADVECT_SPEED * TIME_STEP / GRID_CELL_SIZE;
		float2 time = frac(KWS_ScaledTime * 0.001) * 1000;
		float2 noise = float2(SimpleNoise1(i.uv * 100 + center.xy * 0.1 + time * 2.5), SimpleNoise1(i.uv * 100 + center.xy * 0.1 - (time * 2.5 + 40)));
		noise = lerp(noise, noise * length(center.xy), 0.65) * ADVECT_NOISE_SCALE * zFade;
		float2 advectionOffset = ((center.xy * 1.5 + noise *  1.5) * dt) * KWS_CurrentTarget_TexelSize.xy * zFade;
		float2 advectedFlow = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv + advectionOffset, 0)).xy;
		center.xy = lerp(center.xy, advectedFlow, zFade);
		center.xy *= zFade;
		center.xy *= lerp(0.9985, 0.995, saturate(shorelineMaskFade * 20));

		
		//manning formula
		float MANNING_N = 0.002;     // 0.02..0.05
		const float H_EPS     = 0.01; 

		float h = max(max(center.z, 0), H_EPS);
		float U = max(length(center.xy), 1e-6);

		// du/dt = - g n^2 |u| u / h^(4/3)
		float drag = GRAVITY * MANNING_N * MANNING_N * U / pow(h, 4.0/3.0);
		center.xy *= 1.0 / (1.0 + drag * TIME_STEP);
		
	
		float evoporateEachFrame = lerp(100, 1, KWS_EvaporationRate);
		float evaporationRate = (KWS_CurrentFrame % evoporateEachFrame) == 0 ?          MINIMUM_WATER_HEIGHT * 0.25 : 0;
		center.z = max(center.z - evaporationRate, 0);

		// Dynamic wave adjustments
		
		
		#if defined(KWS_USE_OCEAN_RENDERING)
			float3 fftWaveDisplacement = GetFftWavesDisplacementDynamicWaves(i.worldPos);

			float normalizedWind = saturate(KWS_WindSpeed / 30.0);
			float diplacementRelativeToWind = lerp(0.025, 0.01, normalizedWind);
			float diplacementRelativeToDistance = lerp(diplacementRelativeToWind, 0.01, smoothstep(2, 100, sdfDepth));
			fftWaveDisplacement *= diplacementRelativeToDistance;

			noise = float2(SimpleNoise1(i.uv * 30 + center.xy + time * 2.5), SimpleNoise1(i.uv * 30 + center.xy + (time * 2.5 + 40))) * saturate(KWS_WindSpeed * 0.35f);
			fftWaveDisplacement.xz *= lerp(1, 2, noise.xy);
			fftWaveDisplacement.y += fftWaveDisplacement.y * noise.y * 0.125;
			fftWaveDisplacement *= shorelineMaskFade;
			
			if (center.z < 7)
			{
				center.z += (fftWaveDisplacement.y) * lerp(1.2f, 1, saturate(fftWaveDisplacement.y * 100000));
				center.xy += fftWaveDisplacement.xz * 0.5;
			}

		#endif


		float wetMap = 0;
		#if !defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
			//wet mask
			float wetMaskFrameFading = (KWS_CurrentFrame % 15) == 0 ?          1.0 / 128.0 : 0;
			additionalData.x *= lerp(1, 0.992, additionalData.x > 0.9);
			additionalData.x -= wetMaskFrameFading;

			wetMap = saturate((saturate(center.z) - 0.05) * 10);
			wetMap *= lerp(0.0001, 1, saturate(center.z * 4));
			wetMap = saturate(additionalData.x + wetMap);
		#endif
		
		//foam mask
		int foamMaskFrameFadingRelativeToShoreline = (int)(lerp(lerp(10, 1, KWS_FoamDisappearSpeedRiver), lerp(10, 1, KWS_FoamDisappearSpeedShoreline), shorelineMask));
		
		float foamMaskFrameFading = (KWS_CurrentFrame % foamMaskFrameFadingRelativeToShoreline) == 0 ?          1.0 / 128.0 : 0;
		additionalData.z = KWS_CurrentAdditionalTarget.SampleLevel(sampler_linear_clamp, i.uv + 1.5 * ((center.xy + noise) * dt) * KWS_CurrentTarget_TexelSize.xy, 0).z;
		float lastFoamMask = additionalData.z;
		additionalData.z = saturate(additionalData.z - foamMaskFrameFading);
		//additionalData.z *= lerp(0.995, 1.0, saturate(center.z * 4));

		float divergence = length(right.xy - left.xy) + length(top.xy - down.xy);
		float foamHeightThreshold = 1 + noise * 0.25;
		float divergenceStrength = lerp(KWS_FoamStrengthRiver, KWS_FoamStrengthShoreline, saturate(shorelineMask * 10));

		float newFoamValue = saturate(saturate((heightChange - foamHeightThreshold) * 0.25) * divergenceStrength + saturate(divergence * divergence * 0.05) * divergenceStrength);
		newFoamValue = saturate(newFoamValue * lerp(1, 3, lastFoamMask));
		
		float foamMask = saturate(additionalData.z + newFoamValue);

	
#if !defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
		
		//ocean drain 
		float removeAmount = OCEAN_RELAX_RATE * shorelineMask;
		center.z -= removeAmount;

		if (orthoDepth < 0.00001)
		{
				if (orthoDepth < KWS_WaterLevel)
				{
					center.z = max(center.z, MINIMUM_WATER_HEIGHT);
				}
			
			orthoDepth = 0;
			wetMap = 1;
		}

		
#endif

//#if !defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
		if (dynamicWaveMaskDepth > -99999)
		{
			float currentWorldHeight = center.z + center.w + KWS_WaterLevel;
			if (currentWorldHeight - 0.01 < dynamicWaveMaskDepth && center.z > MINIMUM_WATER_HEIGHT) center.z -= MINIMUM_WATER_HEIGHT;
			if (dynamicWaveMask.x > 0.001 && dynamicWaveMaskDepth - lerp(0.25, 4, saturate(dynamicWaveMask.x * 0.5)) > rawOrthoDepth)
			{
				float reversedDynMask = 1-dynamicWaveMask.x * 0.25;
				center.xyz *= reversedDynMask;
	
				foamMask *= reversedDynMask;
				wetMap *= reversedDynMask;
				dynamicWaveMask.x *= reversedDynMask;
			}
			dynamicWaveMask.x = 0.0;
		}
//#endif
		
		center.xy -=  dynamicWaveMask.yz * 3;
		if (center.z < 10) center.z += dynamicWaveMask.x * 0.1;
		center.w = orthoDepth;

#if !defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
		center.xy *= lerp(0.2f, 1, saturate(center.z * 10 + wetMap * 2));
#endif


		
		center.xy *= saturate(borderFade * 10);
		foamMask *= saturate(borderFade * 4);
		#if defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
			center.z *= saturate(borderFade * 4);
		#endif

		o.data = PackSimulation(center);
		o.additionalData = float4(wetMap, shorelineMaskFade, foamMask, wetMapDepth);

		
		//color mask
		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			float4 dynamicWaveMaskColor = GetDynamicWavesMaskColor(i.uv);
			
			float4 colorData = KWS_CurrentColorTarget.SampleLevel(sampler_linear_clamp, i.uv, 0);
			float4 colorDataAdvected = KWS_CurrentColorTarget.SampleLevel(sampler_linear_clamp, i.uv + (center.xy * dt * 1.5) * KWS_CurrentTarget_TexelSize.xy, 0);
			float4 colorDataAdvected2 = KWS_CurrentColorTarget.SampleLevel(sampler_linear_clamp, i.uv - (center.xy * dt * 0.5) * KWS_CurrentTarget_TexelSize.xy, 0);
			colorDataAdvected = max(colorDataAdvected, colorDataAdvected2);

			float shorelineColorFading = (shorelineMaskFade > 0.01) ?      0.95 : 1;
			colorData.a *= shorelineColorFading;
			
			float4 finalColor = 0;
			finalColor.rgb = max(max(colorData.rgb, colorDataAdvected.rgb * (1 + 1.0 / 128.0)), dynamicWaveMaskColor.rgb);
			finalColor.a = max(max(colorData.a, colorDataAdvected.a), dynamicWaveMaskColor.a);
			
			o.colorData = finalColor * saturate(borderFade * 10);
		#endif


		return o;
	}


	struct SimulationFragment2Output
	{
		float4 data : SV_Target0;
		float3 normal : SV_Target1;
		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV
			float4 uvAdvected : SV_Target2;
		#endif
	};

	SimulationFragment2Output frag2(v2f i)
	{
		SimulationFragment2Output o = (SimulationFragment2Output)0;
		
		float4 center = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv, 0));
		float4 right = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv + float2(KWS_CurrentTarget_TexelSize.x, 0), 0));
		float4 left = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv - float2(KWS_CurrentTarget_TexelSize.x, 0), 0));
		float4 top = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv + float2(0, KWS_CurrentTarget_TexelSize.y), 0));
		float4 down = UnpackSimulation(KWS_CurrentTarget.SampleLevel(sampler_linear_clamp, i.uv - float2(0, KWS_CurrentTarget_TexelSize.y), 0));

		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_INTERSECTION

			float borderFade = GetDynamicWavesBorderFading(i.uv);
			float waterLevel = Texture2DSampleLevelBicubic(KWS_DynamicWavesIntersection, sampler_linear_clamp, i.uv, KWS_DynamicWavesIntersection_TexelSize, 0).x;
			center.z = max(center.z, waterLevel * 0.45);
			center.z *= saturate(borderFade * 100 + 0.997);
			
		#endif

		
		float currentHeight = center.z + center.w;
		float rightHeight = right.z + right.w;
		float topHeight = top.z + top.w;

	    float2 velocityChange;
	    velocityChange.x = -GRAVITY / GRID_CELL_SIZE * (rightHeight - currentHeight);
	    velocityChange.y = -GRAVITY / GRID_CELL_SIZE * (topHeight   - currentHeight);
		center.xy += velocityChange * TIME_STEP;

		//#if !defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
			
			if (((center.z <= MINIMUM_WATER_HEIGHT * GRID_CELL_SIZE) && (center.w > rightHeight)) ||
			((right.z <= MINIMUM_WATER_HEIGHT * GRID_CELL_SIZE) && (right.w > currentHeight)))
			{
				center.x *= 0.0;
			}

			if (((center.z <= MINIMUM_WATER_HEIGHT * GRID_CELL_SIZE) && (center.w > topHeight)) ||
			((top.z <= MINIMUM_WATER_HEIGHT * GRID_CELL_SIZE) && (top.w > currentHeight)))
			{
				center.y *= 0.0;
			}

		//#endif

		
		float velocityLength = length(center.xy);
		if (velocityLength > 0.0)
		{
			float VELOCITY_LIMIT_FACTOR = 0.5;
			center.xy /= velocityLength;
			velocityLength = min(velocityLength, GRID_CELL_SIZE / TIME_STEP * VELOCITY_LIMIT_FACTOR);
			center.xy *= velocityLength;
		}
		
		#if !defined(KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE)
			if (center.z < MINIMUM_WATER_HEIGHT * 5)
			{
				center.w = 0;
				center.z *= 0.75;
				if (right.z > MINIMUM_WATER_HEIGHT * 5 || top.z > MINIMUM_WATER_HEIGHT * 5
				|| left.z > MINIMUM_WATER_HEIGHT * 5 || down.z > MINIMUM_WATER_HEIGHT * 5) center.w = min(top.w, min(down.w, min(left.w, right.w)));
			}
			
		#endif
		
		
		o.data = PackSimulation(center);

		
		float dHeightX = ((right.z + right.w) - (left.z + left.w)) / (2.0 * KWS_CurrentTarget_TexelSize.x);
		float dHeightZ = ((top.z + top.w) - (down.z + down.w)) / (2.0 * KWS_CurrentTarget_TexelSize.y);
		float3 normal = normalize(float3(dHeightX, max(KWS_DynamicWavesZoneSize.x, KWS_DynamicWavesZoneSize.z), dHeightZ));

		o.normal = float3(-normal.x, normal.y, -normal.z);
		

		#ifdef KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV

			if (KWS_CurrentFrame < 3)
			{
				o.uvAdvected = float4(i.uv, i.uv);
			}
			else
			{
				float dt = -ADVECT_SPEED * TIME_STEP / GRID_CELL_SIZE;

				float t = KWS_ScaledTime % KWS_ADVECTED_UV_REPEAT_TIME;
				float4 advectedUV = KWS_CurrentAdvectedUVTarget.SampleLevel(sampler_linear_repeat, i.uv + 2.0 * (center.xy) * dt * KWS_CurrentTarget_TexelSize.xy, 0);
				
				if (t < 0.05) advectedUV.xy = i.uv;
				o.uvAdvected.xy = advectedUV.xy;
				
				if (abs(t - KWS_ADVECTED_UV_REPEAT_TIME * 0.5) < 0.05) advectedUV.zw = i.uv;
				o.uvAdvected.zw = advectedUV.zw;
			}
		#endif
		
		return o;
		
	}


	ENDHLSL

	Subshader
	{

		//0 draw mesh mask
		Pass
		{
			ZTest LEqual
			Cull Back
			ZWrite On
			//Blend SrcAlpha OneMinusSrcAlpha

			HLSLPROGRAM
			#pragma vertex vertMaskMesh
			#pragma fragment fragDrawMesh
			#pragma target 4.6
			#pragma editor_sync_compilation

			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV
			#pragma multi_compile_fragment _ KWS_USE_OCEAN_RENDERING

			ENDHLSL
		}

		//1 draw procedural mask
		Pass
		{
			ZTest Always
			Cull Off
			ZWrite Off

			Blend 0 SrcAlpha OneMinusSrcAlpha

			HLSLPROGRAM
			#pragma vertex vertMaskProcedural
			#pragma fragment fragDrawProcedural

			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV
			#pragma multi_compile_fragment _ KWS_USE_OCEAN_RENDERING
			
			#pragma editor_sync_compilation

			#pragma target 4.6
			ENDHLSL
		}
		
		//2
		Pass
		{
			ZTest Always
			Cull Off
			ZWrite Off

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag1

			#pragma shader_feature _ KWS_DYNAMIC_WAVES_BAKE_MODE
			
			#pragma multi_compile_fragment _ KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE
			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR
			#pragma multi_compile_fragment _ KWS_USE_OCEAN_RENDERING

			
			#pragma editor_sync_compilation

			#pragma target 4.6
			ENDHLSL
		}
		
		//3
		Pass
		{
			ZTest Always
			Cull Off
			ZWrite Off

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag2

			#pragma shader_feature _ KWS_DYNAMIC_WAVES_BAKE_MODE
			
			#pragma multi_compile_fragment _ KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE
			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV
			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_INTERSECTION
			
			#pragma editor_sync_compilation

			#pragma target 4.6
			ENDHLSL
		}

		//4 draw map
		Pass
		{
			ZTest LEqual
			Cull Back
			ZWrite On
			
			BlendOp Max
			
			HLSLPROGRAM
			#pragma vertex vertMap
			#pragma fragment fragMap
			#pragma target 4.6
			#pragma editor_sync_compilation

			#pragma multi_compile_fragment _ KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV

			ENDHLSL
		}

		//5 bake postprocessing
		Pass
		{
			ZTest Always
			Cull Off
			ZWrite Off

			HLSLPROGRAM
			#pragma vertex vertBakePostprocessing
			#pragma fragment fragPostprocessing
			#pragma target 4.6
			#pragma editor_sync_compilation


			ENDHLSL
		}

		//6 draw intersections
		Pass
		{
			ZTest Always
			Cull Back
			ZWrite On
			
			BlendOp Max
			
			HLSLPROGRAM
			#pragma vertex vertMap
			#pragma fragment fragIntersections
			#pragma target 4.6
			#pragma editor_sync_compilation

			ENDHLSL
		}
	}
}