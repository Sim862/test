//#define DEBUG_SIMULATION

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using static KWS.KWS_DynamicWavesSimulationZone;

#if KWS_URP
using UnityEngine.Rendering.Universal;
#endif

#if KWS_HDRP
using UnityEngine.Rendering.HighDefinition;
#endif

namespace KWS
{

    internal class DynamicWavesPass : WaterPass
    {
        private const string FoamParticlesShaderName   = "Hidden/KriptoFX/KWS/KWS_DynamicWavesFoamParticles";
        private const string SplashParticlesShaderName = "Hidden/KriptoFX/KWS/KWS_DynamicWavesSplashParticles";

        private const string FoamComputeShaderKeyword   = "KWS_FOAM_MODE";
        private const string SplashComputeShaderKeyword = "KWS_SPLASH_MODE";


        private static List<KWS_DynamicWavesSimulationEffector>                       _interactScriptsInArea       = new();
        private static List<KWS_DynamicWavesSimulationEffector.DynamicWaveDataStruct> _visibleInteractionSpheres   = new();
        private static List<KWS_DynamicWavesSimulationEffector.DynamicWaveDataStruct> _visibleInteractionCubes     = new();
        private static List<KWS_DynamicWavesSimulationEffector.DynamicWaveDataStruct> _visibleInteractionTriangles = new();

        private static Material      _dynamicWavesMaterial;
        private static ComputeBuffer _computeBufferDynamicWavesMask;
        
        private static ComputeBuffer _defaultComputeBufferFoam;
        private static ComputeBuffer _defaultComputeBufferSplash;


        private static Dictionary<SplashParticlesMaxLimitEnum, float> _normalizedBudget = new()
        {
            { SplashParticlesMaxLimitEnum._50k, 1 },
            { SplashParticlesMaxLimitEnum._25k, 0.75f },
            { SplashParticlesMaxLimitEnum._15k, 0.5f },
            { SplashParticlesMaxLimitEnum._5k, 0 }
        };
        
        private static readonly int KwsDynamicWavesFlowSpeedMultiplier          = Shader.PropertyToID("KWS_DynamicWavesFlowSpeedMultiplier");
        private static readonly int KwsFoamStrengthRiver                        = Shader.PropertyToID("KWS_FoamStrengthRiver");
        private static readonly int KwsFoamStrengthShoreline                    = Shader.PropertyToID("KWS_FoamStrengthShoreline");
        private static readonly int KwsFoamParticlesEmissionRateRiver           = Shader.PropertyToID("KWS_FoamParticlesEmissionRateRiver");
        private static readonly int KwsFoamParticlesEmissionRateShoreline       = Shader.PropertyToID("KWS_FoamParticlesEmissionRateShoreline");
        private static readonly int KwsSplashParticlesEmissionRateRiver         = Shader.PropertyToID("KWS_SplashParticlesEmissionRateRiver");
        private static readonly int KwsSplashParticlesEmissionRateShoreline     = Shader.PropertyToID("KWS_SplashParticlesEmissionRateShoreline");
        private static readonly int KwsWaterfallEmissionRateSplash              = Shader.PropertyToID("KWS_WaterfallEmissionRateSplash");
        private static readonly int KwsDynamicWavesUseWaterIntersection         = Shader.PropertyToID("KWS_DynamicWavesUseWaterIntersection");
        private static readonly int KwsDynamicWavesZoneInteractionType          = Shader.PropertyToID("KWS_DynamicWavesZoneInteractionType");
        private static readonly int KwsCurrentFrame                             = Shader.PropertyToID("KWS_CurrentFrame");
        private static readonly int KwsDynamicWavesZonePosition                 = Shader.PropertyToID("KWS_DynamicWavesZonePosition");
        private static readonly int KwsDynamicWavesZoneSize                     = Shader.PropertyToID("KWS_DynamicWavesZoneSize");
        private static readonly int KwsDynamicWavesZoneRotationMatrix           = Shader.PropertyToID("KWS_DynamicWavesZoneRotationMatrix");
        private static readonly int KwsTilesCount                               = Shader.PropertyToID("KWS_TilesCount");
        private static readonly int KwsCounterBuffer                            = Shader.PropertyToID("KWS_CounterBuffer");
        private static readonly int KwsDispatchIndirectArgs                     = Shader.PropertyToID("KWS_DispatchIndirectArgs");
        private static readonly int KwsParticlesIndirectArgs                    = Shader.PropertyToID("KWS_ParticlesIndirectArgs");
        private static readonly int KwsDeltaTime                                = Shader.PropertyToID("KWS_deltaTime");
        private static readonly int KwsDistancePerPixel                         = Shader.PropertyToID("KWS_DistancePerPixel");
        private static readonly int MaxParticles                                = Shader.PropertyToID("maxParticles");
        private static readonly int KwsWorldSpaceCameraPos                      = Shader.PropertyToID("KWS_WorldSpaceCameraPos");
        private static readonly int KwsCameraForward                            = Shader.PropertyToID("KWS_CameraForward");
        private static readonly int KwsParticlesTimeSlicingFrame                = Shader.PropertyToID("KWS_ParticlesTimeSlicingFrame");
        private static readonly int KwsSplashParticlesBudgetNormalized          = Shader.PropertyToID("KWS_SplashParticlesBudgetNormalized");
        private static readonly int KwsCurrentScreenSize                        = Shader.PropertyToID("KWS_CurrentScreenSize");
        private static readonly int KwsUsePhytoplanktonEmission                 = Shader.PropertyToID("KWS_UsePhytoplanktonEmission");
        private static readonly int KwsTileParticleCount                        = Shader.PropertyToID("KWS_TileParticleCount");
        private static readonly int KwsFoamParticlesBuffer                      = Shader.PropertyToID("KWS_FoamParticlesBuffer");
        private static readonly int KwsParticlesFoamInterpolationTime           = Shader.PropertyToID("KWS_ParticlesFoamInterpolationTime");
        private static readonly int KwsFoamParticlesScale                       = Shader.PropertyToID("KWS_FoamParticlesScale");
        private static readonly int KwsFoamParticlesAlphaMultiplier             = Shader.PropertyToID("KWS_FoamParticlesAlphaMultiplier");
        private static readonly int KwsSplashParticlesBuffer                    = Shader.PropertyToID("KWS_SplashParticlesBuffer");
        private static readonly int KwsSplashParticlesScale                     = Shader.PropertyToID("KWS_SplashParticlesScale");
        private static readonly int KwsParticlesSplashInterpolationTime         = Shader.PropertyToID("KWS_ParticlesSplashInterpolationTime");
        private static readonly int KwsSplashParticlesAlphaMultiplier           = Shader.PropertyToID("KWS_SplashParticlesAlphaMultiplier");
        private static readonly int KwsFoamDisappearSpeedShoreline              = Shader.PropertyToID("KWS_FoamDisappearSpeedShoreline");
        private static readonly int KwsFoamDisappearSpeedRiver                  = Shader.PropertyToID("KWS_FoamDisappearSpeedRiver");
        private static readonly int KwsCurrentAdvectedUVTarget                  = Shader.PropertyToID("KWS_CurrentAdvectedUVTarget");

        private static readonly int KWS_DynamicWavesMaskBuffer                = Shader.PropertyToID("KWS_DynamicWavesMaskBuffer");
        private static readonly int KwsKwsPerlinNoise                         = Shader.PropertyToID("KWS_PerlinNoise");
        private static readonly int KwsKwsDynamicWavesZoneFlowSpeedMultiplier = Shader.PropertyToID("KWS_DynamicWavesZoneFlowSpeedMultiplier");
        private static readonly int KwsKwsDynamicWavesBakingMode              = Shader.PropertyToID("KWS_DynamicWavesBakingMode");


        private CommandBuffer _cmd;
        private CommandBuffer _cmdMap;

        private Mesh       _cubeMesh;
        private Mesh       _sphereMesh;
        private Mesh       _triangleMesh;
        private Mesh       _quadMesh;
        private GameObject _wetDecalObject;
        #if KWS_URP || KWS_HDRP
        private DecalProjector _wetDecalProjector;
        #endif
        
        private Material _wetMaterial;
        private Material _wetMaterialZone;

        private static RTHandle _dynamicWavesMap;
        private static RTHandle _dynamicWavesAdditionalDataMap;
        private static RTHandle _dynamicWavesNormalAndWetMap;
        private static RTHandle _dynamicWavesAdvectedUV;
        private        Vector3  _lastDynamicWavesMapRenderedPosition = Vector3.positiveInfinity;

        private int ID_KWS_FoamParticlesBuffer  = Shader.PropertyToID("KWS_FoamParticlesBuffer");
        private int ID_KWS_FoamParticlesBuffer1 = Shader.PropertyToID("KWS_FoamParticlesBuffer1");
        private int ID_KWS_FoamParticlesBuffer2 = Shader.PropertyToID("KWS_FoamParticlesBuffer2");

        private int ID_KWS_SplashParticlesBuffer  = Shader.PropertyToID("KWS_SplashParticlesBuffer");
        private int ID_KWS_SplashParticlesBuffer1 = Shader.PropertyToID("KWS_SplashParticlesBuffer1");
        private int ID_KWS_SplashParticlesBuffer2 = Shader.PropertyToID("KWS_SplashParticlesBuffer2");

        private const float BakedWetMapOffset = 0.2f;

        public DynamicWavesPass()
        {
            _dynamicWavesMaterial                                =  KWS_CoreUtils.CreateMaterial(KWS_ShaderConstants.ShaderNames.DynamicWavesShaderName);
            SetDefaultBuffers();
        }


        internal override string PassName => "Water.DynamicWavesPass";

        public override void Release()
        {
            _computeBufferDynamicWavesMask?.Release();
            _computeBufferDynamicWavesMask = null;
            
            _defaultComputeBufferFoam?.Release();
            _defaultComputeBufferFoam = null;
            
            _defaultComputeBufferSplash?.Release();
            _defaultComputeBufferSplash = null;

            KW_Extensions.SafeDestroy(_dynamicWavesMaterial, _cubeMesh, _sphereMesh, _triangleMesh, _quadMesh, _wetDecalObject);
            _dynamicWavesMaterial = null;
            _wetDecalObject       = null;
            
            _dynamicWavesMap?.Release();
            _dynamicWavesMap = null;
            
            _dynamicWavesAdditionalDataMap?.Release();
            _dynamicWavesAdditionalDataMap = null;
            
            
            _dynamicWavesNormalAndWetMap?.Release();
            _dynamicWavesNormalAndWetMap = null;
            
            _dynamicWavesAdvectedUV?.Release();
            _dynamicWavesAdvectedUV = null;
           
#if !KWS_HDRP && !KWS_URP
            KW_Extensions.SafeDestroy(_wetMaterial, _wetMaterialZone);
            _wetMaterial     = null;
            _wetMaterialZone = null;
#endif
            
#if KWS_HDRP || KWS_URP
            KW_Extensions.SafeDestroy(_wetDecalObject);
            _wetDecalObject = null;
#endif
            
            _lastDynamicWavesMapRenderedPosition = Vector3.positiveInfinity;
            
            this.WaterLog(string.Empty, KW_Extensions.WaterLogMessageType.Release);
        }
        

        internal static void SetDefaultBuffers()
        {
            KWS_CoreUtils.SetFallbackBuffer<KWS_DynamicWavesSimulationEffector.DynamicWaveDataStruct>(ref _computeBufferDynamicWavesMask, KWS_DynamicWavesMaskBuffer);
            KWS_CoreUtils.SetFallbackBuffer<KWS_DynamicWavesHelpers.FoamParticle>(ref _defaultComputeBufferFoam, KwsFoamParticlesBuffer);
            KWS_CoreUtils.SetFallbackBuffer<KWS_DynamicWavesHelpers.SplashParticle>(ref _defaultComputeBufferSplash, KwsSplashParticlesBuffer);
            
        }
        

        void InitializeMapTextures()
        {
            var slices = 4;
            int res    = 1024;
            
            _dynamicWavesMap               = KWS_CoreUtils.RTHandles.Alloc(res, res, name: "_dynamicWavesMap",               colorFormat: GraphicsFormat.R16G16B16A16_SFloat, slices: slices, dimension: TextureDimension.Tex2DArray);
            _dynamicWavesAdditionalDataMap = KWS_CoreUtils.RTHandles.Alloc(res, res, name: "_dynamicWavesAdditionalDataMap", colorFormat: GraphicsFormat.R8G8B8A8_UNorm,      slices: slices, dimension: TextureDimension.Tex2DArray);
            _dynamicWavesNormalAndWetMap         = KWS_CoreUtils.RTHandles.Alloc(res, res, name: "_dynamicWavesNormalMap",         colorFormat: GraphicsFormat.R8G8B8A8_UNorm,      slices: slices, dimension: TextureDimension.Tex2DArray);
            
        }

        void InitializeAdvectedMapTexture()
        {
            var slices = _dynamicWavesMap.rt.volumeDepth;
            var res    = _dynamicWavesMap.rt.width;
            _dynamicWavesAdvectedUV = KWS_CoreUtils.RTHandles.Alloc(res, res, name: "_dynamicWavesAdvectedUVMap", colorFormat: GraphicsFormat.R16G16B16A16_UNorm, slices: slices, dimension: TextureDimension.Tex2DArray);
        }

        public override void ExecutePerFrame(HashSet<Camera> cameras, CustomFixedUpdates fixedUpdates)
        {
            
            var cam = KWS_CoreUtils.GetFixedUpdateCamera(cameras);
            if (cam == null) return;
            
            var useWetEffect = WaterQualityLevelSettings.ResolveQualityOverride(WaterSystem.Instance.WetEffect, WaterSystem.QualitySettings.UseWetEffect);
            if (useWetEffect) UpdateWetDecal(cam);

            if (KWS_TileZoneManager.VisibleDynamicWavesZones.Count == 0) return;

         
            foreach (var iZone in KWS_TileZoneManager.VisibleDynamicWavesZones)
            {
                if (!iZone.IsZoneVisible) continue;

                var zone = (KWS_DynamicWavesSimulationZone)iZone;
                if (zone.UseFoamParticles) zone._simulationData.FoamParticlesData.UpdateInterpolationTime(fixedUpdates.FramesCount_60fps, zone.MaxSkippedFrames, true);
                if (zone.UseSplashParticles) zone._simulationData.SplashParticlesData.UpdateInterpolationTime(fixedUpdates.FramesCount_60fps, zone.MaxSkippedFrames, false);
                
            }
            
            if (fixedUpdates.FramesCount_60fps == 0) return;

#if !DEBUG_SIMULATION
            if (_cmd == null) _cmd = new CommandBuffer { name = PassName };
            _cmd.Clear();

            UpdateSimulation(_cmd, cam, fixedUpdates.FramesCount_60fps, KWS_TileZoneManager.VisibleDynamicWavesZones);

            Graphics.ExecuteCommandBuffer(_cmd);
#endif
        }

        private void UpdateSimulation(CommandBuffer cmd, Camera cam, int frames, List<KWS_TileZoneManager.IWaterZone> simZones)
        {
            var                         isBakeModeActive = KWS_DynamicWavesSimulationZone.IsAnyZoneInBakeMode;
            WaterSystem.GlobalTimeScale = isBakeModeActive ? 20 : 1;
            
            foreach (var iZone in simZones)
            {
                var zone = (KWS_DynamicWavesSimulationZone)iZone;
               
                if (zone.IsBaking)
                {
                    UpdateZone(cmd, cam, frames, zone);
                }
                else
                {
                    if (zone.UpdateAndCheckRender(cam)) UpdateZone(cmd, cam, frames + zone.MaxSkippedFrames, zone);
                }
               
            }
            
        }


        private void UpdateZone(CommandBuffer cmd, Camera cam, int frames, KWS_DynamicWavesSimulationZone zone)
        {
            var timeScale = WaterSystem.GlobalTimeScale;
            frames = (int)(frames * timeScale);
          
            var zoneOffset = Vector3.zero;
            if (zone.ZoneType == SimulationZoneTypeMode.MovableZone)
            {
                zoneOffset = GetMovableZoneOffset(zone);
            }

            if (zone.ZoneType != SimulationZoneTypeMode.BakedSimulation || zone.IsBaking || zone.SavedMesh == null)
            {
                if(zone.ReceiveWaterFlowFromOtherZones) DrawZonesIntersection(cmd, zone);

                UpdateZoneShaderParams(cmd, zone);
                UpdateSimulationShaderParams(cmd, zone);
                
                DrawEffectors(cmd, frames, zone);
                ExecuteDynamicWaves(cmd, frames, zoneOffset, zone);
            }

            if (zone.ZoneType != SimulationZoneTypeMode.BakedSimulation && zone.UseFoamParticles) ExecuteFoamParticles(cmd, cam, frames     + 0, zone);
            if (zone.ZoneType != SimulationZoneTypeMode.BakedSimulation && zone.UseSplashParticles) ExecuteSplashParticles(cmd, cam, frames + 0, zone);

#if KWS_DEBUG
            WaterSharedResources.DynamicWavesRT               = zone._simulationData.GetTarget;
            WaterSharedResources.DynamicWavesAdditionalDataRT = zone._simulationData.GetAdditionalTarget;
            WaterSharedResources.DynamicWavesMaskRT           = zone._simulationData.DynamicWavesMask;

#endif

        }

        
        public override void ExecuteBeforeCameraRendering(Camera cam, ScriptableRenderContext context)
        {
           
#if DEBUG_SIMULATION
            if (_cmd == null) _cmd = new CommandBuffer() { name = PassName };
            _cmd.Clear();

            UpdateSimulation(_cmd, cam, 1, KWS_TileZoneManager.VisibleDynamicWavesZones);

            Graphics.ExecuteCommandBuffer(_cmd);
#endif
            ExecuteParticles(cam);
            UpdateSimulationMap(cam);
        }

        bool IsRequireSimulationMap(Vector3 camPos)
        {
            var distanceToCamera = Vector3.Distance(camPos, _lastDynamicWavesMapRenderedPosition);
            if (distanceToCamera > KWS_Settings.DynamicWaves.UpdateDynamicWavesMapEveryMeters)
            {
                
                _lastDynamicWavesMapRenderedPosition = camPos;
                return true;
            }

            return false;
        }
        
        
        void UpdateSimulationMap(Camera cam)
        {
            if (_dynamicWavesMap == null || _dynamicWavesMap.rt == null) InitializeMapTextures();
            if (_quadMesh == null) _quadMesh = KWS_CoreUtils.CreateQuadXZ();

            if (_cmdMap == null) _cmdMap = new CommandBuffer { name = "Water.DynamicWavesPassMap" };
            _cmdMap.Clear();

            var zones = KWS_TileZoneManager.VisibleDynamicWavesZones;
            var lodSizes = new float[4] { 250, 500, 1500, 5000 };
            
            var camPos = cam.transform.position;

           
            
            Shader.SetGlobalVector("KWS_DynamicWavesMapPos",              camPos);
            Shader.SetGlobalVector("KWS_DynamicWavesMapLodSizes",         new Vector4(lodSizes[0],      lodSizes[1],      lodSizes[2],      lodSizes[3]));
            Shader.SetGlobalVector("KWS_DynamicWavesMapLodSizesInverted", new Vector4(1f / lodSizes[0], 1f / lodSizes[1], 1f / lodSizes[2], 1f / lodSizes[3]));

           // if (!IsRequireSimulationMap(camPos)) return;
            
            
            var isAnyZoneUseAdvectedUV = zones.Cast<KWS_DynamicWavesSimulationZone>().Any(zone => zone.FoamType == FoamTypeEnum.Advected);
           
            for (var lodIndex = 0; lodIndex < lodSizes.Length; lodIndex++)
            {
                var lodSize = lodSizes[lodIndex];
                KWS_CoreUtils.SetOrthoMatrix_VP(_cmdMap, new Vector3(lodSize, 10000, lodSize), camPos, Quaternion.identity);
                
                KWS.CoreUtils.SetRenderTarget(_cmdMap, _dynamicWavesMap,               ClearFlag.All, new Color(-10, -10, 0, 0),   depthSlice: lodIndex);
                KWS.CoreUtils.SetRenderTarget(_cmdMap, _dynamicWavesAdditionalDataMap, ClearFlag.All, Color.clear,                 depthSlice: lodIndex);
                KWS.CoreUtils.SetRenderTarget(_cmdMap, _dynamicWavesNormalAndWetMap,   ClearFlag.All, new Color(0.5f, 0.5f, 0, 0), depthSlice: lodIndex);
                
               
                if (isAnyZoneUseAdvectedUV)
                {
                    if (_dynamicWavesAdvectedUV == null) InitializeAdvectedMapTexture();

                    KWS.CoreUtils.SetRenderTarget(_cmdMap, _dynamicWavesAdvectedUV,   ClearFlag.All, Color.clear, depthSlice: lodIndex);
                    KWS.CoreUtils.SetRenderTarget(_cmdMap, KWS_CoreUtils.GetMrt(_dynamicWavesMap, _dynamicWavesAdditionalDataMap, _dynamicWavesNormalAndWetMap, _dynamicWavesAdvectedUV), _dynamicWavesMap, ClearFlag.None,      Color.clear, depthSlice: lodIndex);
                }
                else
                {
                    KWS.CoreUtils.SetRenderTarget(_cmdMap, KWS_CoreUtils.GetMrt(_dynamicWavesMap, _dynamicWavesAdditionalDataMap, _dynamicWavesNormalAndWetMap), _dynamicWavesMap, ClearFlag.None,      Color.clear, depthSlice: lodIndex);
                }

                foreach (var iZone in zones)
                {
                    var zone = (KWS_DynamicWavesSimulationZone)iZone;
                    if (!zone.IsZoneVisible) continue;
                    if (!zone.IsZoneInitialized) continue;

                    UpdateSimulationShaderParams(_cmdMap, zone);
                    _cmdMap.SetGlobalInteger("KWS_DynamicWavesLodIndex", lodIndex);
                    _cmdMap.SetKeyword("KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV", zone.FoamType == FoamTypeEnum.Advected);
                    _cmdMap.SetKeyword("KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE",      zone.ZoneType == SimulationZoneTypeMode.MovableZone);
                   
                    var matrixTRS = Matrix4x4.TRS(zone.Position, zone.Rotation, zone.Size);
                    _cmdMap.DrawMesh(_quadMesh, matrixTRS, _dynamicWavesMaterial, 0, 4);
                }
            }

            Graphics.ExecuteCommandBuffer(_cmdMap);
           
            Shader.SetGlobalTexture("KWS_DynamicWavesMap",             _dynamicWavesMap);
            Shader.SetGlobalTexture("KWS_DynamicWavesAdditionalMap",   _dynamicWavesAdditionalDataMap);
            Shader.SetGlobalTexture("KWS_DynamicWavesNormalAndWetMap", _dynamicWavesNormalAndWetMap);
            if (isAnyZoneUseAdvectedUV) Shader.SetGlobalTexture("KWS_DynamicWavesAdvectedUVMap",   _dynamicWavesAdvectedUV);

        }
        
        public override void ExecuteCommandBuffer(WaterPassContext waterContext)
        {
            ExecuteWetMap(waterContext);
        }

        public void DrawMeshInstancedProcedural(CommandBuffer cmd, Mesh mesh, List<KWS_DynamicWavesSimulationEffector.DynamicWaveDataStruct> objects)
        {
            MeshUtils.InitializePropertiesBuffer(cmd, objects, ref _computeBufferDynamicWavesMask, false);

            if (_computeBufferDynamicWavesMask != null && _computeBufferDynamicWavesMask.count > 0)
            {
                cmd.SetGlobalBuffer(KWS_DynamicWavesMaskBuffer, _computeBufferDynamicWavesMask);
                cmd.DrawMeshInstancedProcedural(mesh, 0, _dynamicWavesMaterial, 1, objects.Count);
            }
           
        }


        internal void DrawEffectors(CommandBuffer cmd, int frames, KWS_DynamicWavesSimulationZone zone)
        {
            var simulationData = zone._simulationData;

            var interactScripts = GetInteractScriptsInArea(zone.Position, zone.Size, zone.Rotation);
            KWS_CoreUtils.SetOrthoMatrix_VP(cmd, zone.Size, zone.Position, zone.transform.rotation);

            _visibleInteractionCubes.Clear();
            _visibleInteractionSpheres.Clear();
            _visibleInteractionTriangles.Clear();

            if (!_cubeMesh) _cubeMesh         = MeshUtils.CreateCubeMesh();
            if (!_sphereMesh) _sphereMesh     = MeshUtils.CreateSphereMesh(0.5f, 7, 4);
            if (!_triangleMesh) _triangleMesh = MeshUtils.CreateTriangle(1);

            var currentFrames                  = (zone.IsBaking) ? 1 : frames;

            var isAnyObjectRequireColorRendering = false;
            foreach (var instance in interactScripts)
            {
                instance.CustomUpdate(currentFrames);
                if (instance.UseSourceColor) isAnyObjectRequireColorRendering = true;
            }

            if(isAnyObjectRequireColorRendering && !zone.RequireColorRendering) zone.RequireColorRendering = true;
            
            if (zone.RequireColorRendering)
            {
                if (simulationData.DynamicWavesMaskColor == null || simulationData.DynamicWavesMaskColor.rt == null) simulationData.InitializeSimTexturesColor(cmd);

                CoreUtils.SetRenderTarget(cmd, simulationData.DynamicWavesMaskColor, ClearFlag.Color, Color.clear);

                CoreUtils.SetRenderTarget(cmd, simulationData.DynamicWavesMask,      ClearFlag.Color, new Color(0.5f, 0.5f, 0.5f, 0));
                CoreUtils.SetRenderTarget(cmd, simulationData.DynamicWavesMaskDepth, ClearFlag.Depth, new Color(0.5f, 0.5f, 0.5f, 0));

                CoreUtils.SetRenderTarget(cmd, KWS_CoreUtils.GetMrt(simulationData.DynamicWavesMask, simulationData.DynamicWavesMaskColor), simulationData.DynamicWavesMaskDepth);
            }
            else
            {
                CoreUtils.SetRenderTarget(cmd, simulationData.DynamicWavesMask, simulationData.DynamicWavesMaskDepth, ClearFlag.All, new Color(0.5f, 0.5f, 0.5f, 0));
            }


            foreach (var instance in interactScripts)
            {
                if (instance.InteractionType == KWS_DynamicWavesSimulationEffector.InteractionTypeEnum.ObstacleObject)
                {
                    if (!instance.CurrentMesh) continue;
                    if (!instance.IsObstacleBoundsIntersectWater) continue;
                    
                    cmd.SetGlobalFloat(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesWaterSurfaceHeight, instance.DynamicWaveData.WaterHeight);
                    cmd.SetGlobalFloat(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesForce,              instance.DynamicWaveData.Force);
                    cmd.SetGlobalVector(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesForceDirection,     instance.DynamicWaveData.ForceDirection);
                    cmd.SetGlobalFloat("KWS_ObstacleIntersectionAlphaFade",              instance._obstacleIntersectionAlphaFade);
                    
                    cmd.SetGlobalInteger(KwsDynamicWavesUseWaterIntersection, (int)instance.DynamicWaveData.UseWaterIntersection);
                    cmd.SetGlobalInteger(KwsDynamicWavesZoneInteractionType,  (int)instance.DynamicWaveData.ZoneInteractionType);
                    cmd.DrawMesh(instance.CurrentMesh, instance.DynamicWaveData.MatrixTRS, _dynamicWavesMaterial, 0, 0);
                    
                }
                else
                {
                    switch (instance.ForceType)
                    {
                        case KWS_DynamicWavesSimulationEffector.ForceTypeEnum.Sphere:
                            _visibleInteractionSpheres.Add(instance.DynamicWaveData);
                            break;
                        case KWS_DynamicWavesSimulationEffector.ForceTypeEnum.Box:  
                            _visibleInteractionCubes.Add(instance.DynamicWaveData);
                            break;
                        case KWS_DynamicWavesSimulationEffector.ForceTypeEnum.Triangle: 
                            _visibleInteractionTriangles.Add(instance.DynamicWaveData);
                            break;
                    }
                }
            }
             
            if (_visibleInteractionSpheres.Count   > 0) DrawMeshInstancedProcedural(cmd, _sphereMesh,   _visibleInteractionSpheres);
            if (_visibleInteractionCubes.Count     > 0) DrawMeshInstancedProcedural(cmd, _cubeMesh,     _visibleInteractionCubes);
            if (_visibleInteractionTriangles.Count > 0) DrawMeshInstancedProcedural(cmd, _triangleMesh, _visibleInteractionTriangles);
        }
        
        internal void DrawZonesIntersection(CommandBuffer cmd, KWS_DynamicWavesSimulationZone zone)
        {
            var simulationData = zone._simulationData;

            if (simulationData.DynamicWavesIntersections == null) simulationData.InitializeIntersectionTextures();
            if (_quadMesh                                == null) _quadMesh = KWS_CoreUtils.CreateQuadXZ();
            
            KWS_CoreUtils.SetOrthoMatrix_VP(cmd, zone.Size, zone.Position, zone.transform.rotation);
            KWS.CoreUtils.SetRenderTarget(cmd, simulationData.DynamicWavesIntersections, ClearFlag.Color, Color.clear);
            
            foreach (var intersectedZone in zone._intersectedZones)
            {
                cmd.SetGlobalVector(KwsDynamicWavesZonePosition,       intersectedZone.Position);
                cmd.SetGlobalVector(KwsDynamicWavesZoneSize,           intersectedZone.Size);
                cmd.SetGlobalVector(KwsDynamicWavesZoneRotationMatrix, intersectedZone.RotationMatrix);
                cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWaves,                 intersectedZone._simulationData.GetTarget);
                
                var matrixTRS = Matrix4x4.TRS(intersectedZone.Position, intersectedZone.Rotation, intersectedZone.Size);
                cmd.DrawMesh(_quadMesh, matrixTRS, _dynamicWavesMaterial, 0, 6);
            }
            
        }

        private Vector3 GetMovableZoneOffset(KWS_DynamicWavesSimulationZone zone)
        {
            var areaSize = zone.Size;
            var offset   = Vector3.zero;

            offset                            =  zone.transform.position - zone._lastRenderedDynamicPosition;
            offset.x                          /= areaSize.x;
            offset.z                          /= areaSize.z;
            zone._lastRenderedDynamicPosition =  zone.transform.position;
            
            offset = Quaternion.Inverse(zone.Rotation) * offset;
            return offset;
        }


        private void ExecuteDynamicWaves(CommandBuffer cmd, int fpsFrames, Vector3 worldOffsetFromTheLastFrame, KWS_DynamicWavesSimulationZone zone)
        {
            var data = zone._simulationData;

            if (zone.FoamType == FoamTypeEnum.Advected && (data.DynamicWavesAdvectedUV1 == null || !data.DynamicWavesAdvectedUV1.rt)) data.InitializeAdvectedUvTextures();
            
            var currentOffset = worldOffsetFromTheLastFrame;

            for (var i = 0; i < fpsFrames; i++)
            {
                cmd.SetGlobalInteger(KwsCurrentFrame, data.CurrentFrame);
                
                cmd.SetGlobalVector(KWS_ShaderConstants.DynamicWaves.KW_AreaOffset, currentOffset);
                cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_CurrentTarget,           data.DynamicWaves2);
                cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_CurrentAdditionalTarget, data.GetAdditionalTarget);
                if (data.DynamicWavesMaskColor != null) cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_CurrentColorTarget, data.GetColorTarget);

                if (data.DynamicWavesColorData1 != null)
                    CoreUtils.SetRenderTarget(cmd, KWS_CoreUtils.GetMrt(data.DynamicWaves1, data.GetAdditionalTargetNext, data.GetColorTargetNext), data.DynamicWaves1);
                else
                    CoreUtils.SetRenderTarget(cmd, KWS_CoreUtils.GetMrt(data.DynamicWaves1, data.GetAdditionalTargetNext), data.DynamicWaves1);
                cmd.BlitTriangle(_dynamicWavesMaterial, 2);

                currentOffset = Vector4.zero;

                cmd.SetGlobalVector(KWS_ShaderConstants.DynamicWaves.KW_AreaOffset, currentOffset);
              
                cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_CurrentTarget, data.DynamicWaves1);

                if (zone.FoamType == FoamTypeEnum.Advected)
                {
                    cmd.SetGlobalTexture(KwsCurrentAdvectedUVTarget, data.GetAdvectedUVTarget);
                    CoreUtils.SetRenderTarget(cmd, KWS_CoreUtils.GetMrt(data.DynamicWaves2, data.DynamicWavesNormals, data.GetAdvectedUVTargetNext), data.DynamicWaves2);
                }
                else
                {
                    CoreUtils.SetRenderTarget(cmd, KWS_CoreUtils.GetMrt(data.DynamicWaves2, data.DynamicWavesNormals), data.DynamicWaves2);
                }
           
                cmd.BlitTriangle(_dynamicWavesMaterial, 3);

                data.SwapSimulationBuffers();
            }
        }   
        

        internal static void UpdateComputeShaderMapTextures(CommandBuffer cmd, ComputeShader cs, int kernelIndex)
        {
           
            cmd.SetComputeTextureParam(cs, kernelIndex, "KWS_DynamicWavesMap",             _dynamicWavesMap.GetSafeArrayTexture());
            cmd.SetComputeTextureParam(cs, kernelIndex, "KWS_DynamicWavesAdditionalMap",   _dynamicWavesAdditionalDataMap.GetSafeArrayTexture());
            cmd.SetComputeTextureParam(cs, kernelIndex, "KWS_DynamicWavesNormalAndWetMap", _dynamicWavesNormalAndWetMap.GetSafeArrayTexture());
            cmd.SetComputeTextureParam(cs, kernelIndex, "KWS_DynamicWavesAdvectedUVMap",   _dynamicWavesAdvectedUV.GetSafeArrayTexture());
        }

        private static void UpdateZoneShaderParams(CommandBuffer cmd, KWS_DynamicWavesSimulationZone zone)
        {
            var isBakeMode = zone.IsBaking || (zone.ZoneType == SimulationZoneTypeMode.BakedSimulation && zone.SavedMesh == null);
            
            cmd.SetKeyword("KWS_DYNAMIC_WAVES_USE_MOVABLE_ZONE",      zone.ZoneType == SimulationZoneTypeMode.MovableZone);
            cmd.SetKeyword("KWS_LOCAL_DYNAMIC_WAVES_USE_COLOR",       zone.RequireColorRendering);
            cmd.SetKeyword("KWS_LOCAL_DYNAMIC_WAVES_USE_ADVECTED_UV", zone.FoamType == FoamTypeEnum.Advected);
            cmd.SetKeyword("KWS_LOCAL_DYNAMIC_WAVES_USE_INTERSECTION", zone.ReceiveWaterFlowFromOtherZones);

            cmd.SetGlobalFloat(KwsFoamStrengthRiver,     zone.FoamStrengthRiver);
            cmd.SetGlobalFloat(KwsFoamStrengthShoreline, zone.FoamStrengthShoreline);
            
            cmd.SetGlobalFloat(KwsFoamDisappearSpeedRiver,     zone.FoamDisappearSpeedRiver);
            cmd.SetGlobalFloat(KwsFoamDisappearSpeedShoreline, zone.FoamDisappearSpeedShoreline);
            
            cmd.SetGlobalFloat(KwsFoamParticlesEmissionRateRiver,       zone.RiverEmissionRateFoam);
            cmd.SetGlobalFloat(KwsFoamParticlesEmissionRateShoreline,   zone.ShorelineEmissionRateFoam);
            cmd.SetGlobalFloat(KwsSplashParticlesEmissionRateRiver,     zone.RiverEmissionRateSplash);
            cmd.SetGlobalFloat(KwsSplashParticlesEmissionRateShoreline, zone.ShorelineEmissionRateSplash);
            cmd.SetGlobalFloat(KwsWaterfallEmissionRateSplash,          zone.WaterfallEmissionRateSplash);
            
            cmd.SetGlobalFloat("KWS_MaxFoamRenderingDistance",   zone.MaxFoamRenderingDistance);
            cmd.SetGlobalFloat("KWS_MaxSplashRenderingDistance", zone.MaxSplashRenderingDistance);
            
            cmd.SetGlobalVector("KWS_DynamicWavesZoneFoamData", new Vector4((int)zone.FoamTextureType, zone.FoamTextureContrast, zone.FoamTextureScaleMultiplier, zone.FoamAlpha));
            cmd.SetGlobalFloat(KwsKwsDynamicWavesBakingMode,              isBakeMode ? 1 : 0);
            cmd.SetGlobalInteger("KWS_DynamicWavesUseFoamTexture", zone.UseFoamTexture ? 1 : 0);
            cmd.SetGlobalInteger("KWS_DynamicWavesUseAdvectedUV",  zone.FoamType == FoamTypeEnum.Advected ? 1 : 0);
            
        }

        private static void UpdateSimulationShaderParams(CommandBuffer cmd, KWS_DynamicWavesSimulationZone zone)
        {
            var simData    = zone._simulationData;
           
            cmd.SetGlobalFloat(KwsKwsDynamicWavesZoneFlowSpeedMultiplier, zone.FlowSpeedMultiplier);
            cmd.SetGlobalFloat("KWS_EvaporationRate",                     zone.EvaporationRate);

            
            cmd.SetGlobalVector(KwsDynamicWavesZonePosition,       zone.Position);
            cmd.SetGlobalVector(KwsDynamicWavesZoneSize,           zone.Size);
            cmd.SetGlobalVector(KwsDynamicWavesZoneRotationMatrix, zone.RotationMatrix);
        
            cmd.SetGlobalInteger("KWS_DynamicWavesZoneID",        ((KWS_TileZoneManager.IWaterZone)zone).ID);
            
            cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesMaskRT,    simData.DynamicWavesMask);
            cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesDepthMask, simData.DynamicWavesMaskDepth);

            cmd.SetGlobalTexture(KWS_ShaderConstants.OrthoDepth.KWS_WaterOrthoDepthRT,  simData.Depth);
            cmd.SetGlobalTexture(KWS_ShaderConstants.OrthoDepth.KWS_WaterOrthoDepthSDF, simData.DepthSDF);

            cmd.SetGlobalVector(KWS_ShaderConstants.OrthoDepth.KWS_OrthoDepthPos,         zone.Position);
            cmd.SetGlobalVector(KWS_ShaderConstants.OrthoDepth.KWS_OrthoDepthNearFarSize, zone.BakedNearFarSizeXZ);

            cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWaves,                 simData.GetTarget);
            cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesNormals,          simData.GetNormals);
            cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesAdditionalDataRT, simData.GetAdditionalTarget);
            
            if(zone.FoamType == FoamTypeEnum.Advected &&  simData.DynamicWavesAdvectedUV1 != null && simData.DynamicWavesAdvectedUV1.rt) cmd.SetGlobalTexture("KWS_DynamicWavesAdvectedUV", simData.GetAdvectedUVTarget);
            if (KWS_TileZoneManager.IsAnyDynamicWavesUseColorMode) cmd.SetGlobalTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesMaskColorRT, simData.DynamicWavesMaskColor.GetSafeTexture());
            cmd.SetGlobalTexture("KWS_DynamicWavesIntersection", simData.DynamicWavesIntersections);
        }

        internal static void UpdateZoneShaderParams(Material mat, KWS_DynamicWavesSimulationZone zone)
        {
            if (mat == null)
            {
                return;
            }
            
            var isPreviewMode = zone.ZoneType == SimulationZoneTypeMode.BakedSimulation && (zone._isBakeMode || zone._isPreviewMode);
            
            mat.SetFloat(KwsFoamStrengthRiver,     zone.FoamStrengthRiver);
            mat.SetFloat(KwsFoamStrengthShoreline, zone.FoamStrengthShoreline);
            
            mat.SetFloat(KwsFoamDisappearSpeedRiver,     zone.FoamDisappearSpeedRiver);
            mat.SetFloat(KwsFoamDisappearSpeedShoreline, zone.FoamDisappearSpeedShoreline);
            
            mat.SetFloat(KwsFoamParticlesEmissionRateRiver,       zone.RiverEmissionRateFoam);
            mat.SetFloat(KwsFoamParticlesEmissionRateShoreline,   zone.ShorelineEmissionRateFoam);
            mat.SetFloat(KwsSplashParticlesEmissionRateRiver,     zone.RiverEmissionRateSplash);
            mat.SetFloat(KwsSplashParticlesEmissionRateShoreline, zone.ShorelineEmissionRateSplash);
            mat.SetFloat(KwsWaterfallEmissionRateSplash,          zone.WaterfallEmissionRateSplash);
            
            mat.SetFloat("KWS_MaxFoamRenderingDistance",   zone.MaxFoamRenderingDistance);
            mat.SetFloat("KWS_MaxSplashRenderingDistance", zone.MaxSplashRenderingDistance);
            
            mat.SetVector("KWS_DynamicWavesZoneFoamData", new Vector3((int)zone.FoamTextureType, zone.FoamTextureContrast, zone.FoamTextureScaleMultiplier));
            mat.SetFloat("KWS_BakedZoneInPreviewMode", isPreviewMode ? 1 : 0);
            mat.SetInteger("KWS_DynamicWavesUseFoamTexture", zone.UseFoamTexture ? 1 : 0);
            mat.SetInteger("KWS_DynamicWavesUseAdvectedUV",  zone.FoamType == FoamTypeEnum.Advected ? 1 : 0);
          
        }
        
        internal static void UpdateSimulationShaderParams(Material mat, KWS_DynamicWavesSimulationZone zone)
        {
            if (mat == null)
            {
                return;
            }
            
            var simData    = zone._simulationData;
            
            mat.SetFloat("KWS_EvaporationRate",                     zone.EvaporationRate);
            mat.SetFloat(KwsKwsDynamicWavesZoneFlowSpeedMultiplier, zone.FlowSpeedMultiplier);
            mat.SetVector(KwsDynamicWavesZonePosition,       zone.Position);
            mat.SetVector(KwsDynamicWavesZoneSize,           zone.Size);
            mat.SetVector(KwsDynamicWavesZoneRotationMatrix, zone.RotationMatrix);

            mat.SetVector(KWS_ShaderConstants.OrthoDepth.KWS_OrthoDepthPos,         zone.Position);
            mat.SetVector(KWS_ShaderConstants.OrthoDepth.KWS_OrthoDepthNearFarSize, zone.BakedNearFarSizeXZ);

            if (zone.ZoneType == SimulationZoneTypeMode.BakedSimulation && zone.SavedDynamicWavesSimulation)
            {
                mat.SetTexture(KWS_ShaderConstants.OrthoDepth.KWS_WaterOrthoDepthRT,  zone.SavedDepth);
                mat.SetTexture(KWS_ShaderConstants.OrthoDepth.KWS_WaterOrthoDepthSDF, zone.SavedDistanceField);

                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWaves,                 zone.SavedDynamicWavesSimulation);
                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesAdditionalDataRT, zone.SavedDynamicWavesAdditionalDataSimulation);
            }
            else
            {
                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesMaskRT,    simData.DynamicWavesMask);
                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesDepthMask, simData.DynamicWavesMaskDepth);

                mat.SetTexture(KWS_ShaderConstants.OrthoDepth.KWS_WaterOrthoDepthRT,  simData.Depth);
                mat.SetTexture(KWS_ShaderConstants.OrthoDepth.KWS_WaterOrthoDepthSDF, simData.DepthSDF);

                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWaves,                                                                                                          simData.GetTarget);
                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesNormals,                                                                                                   simData.GetNormals);
                mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesAdditionalDataRT,                                                                                          simData.GetAdditionalTarget);
                if(zone.FoamType == FoamTypeEnum.Advected &&  simData.DynamicWavesAdvectedUV1 != null && simData.DynamicWavesAdvectedUV1.rt)  mat.SetTexture("KWS_DynamicWavesAdvectedUV", simData.GetAdvectedUVTarget);
                if (KWS_TileZoneManager.IsAnyDynamicWavesUseColorMode) mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesMaskColorRT, simData.DynamicWavesMaskColor.GetSafeTexture());
            }
            
          
        }
     
        private void ExecuteFoamParticles(CommandBuffer cmd, Camera cam, int fpsFrames, KWS_DynamicWavesSimulationZone zone)
        {
            var simData       = zone._simulationData;
            var particlesData = simData.FoamParticlesData;
            var particleCS    = particlesData._particlesComputeShader;
            if (!particleCS) return;

            if (Time.frameCount <= 3) ClearBuffer(cmd, particlesData, particleCS);

            var deltaTime = particlesData.MaxTimeSlices / (60f / (1 + zone.MaxSkippedFrames));
          
            ParticlesInitKernelData(cmd, cam, zone, particlesData, particleCS, deltaTime);

            var firstSliceFrame = 0;
            var lastSliceFrame  = particlesData.MaxTimeSlices - 1;

            if (particlesData.ParticlesTimeSlicingFrame == firstSliceFrame)
            {
                ParticlesKernelSpawn(cmd, particlesData, particleCS, simData, ID_KWS_FoamParticlesBuffer1, ID_KWS_FoamParticlesBuffer2);
                ParticlesKernelInitGPUDispatch(cmd, particlesData, particleCS);
                ParticlesResetPinPongBuffers(cmd, particlesData);
            }


            ParticlesKernelUpdate(cmd, particlesData, particleCS, simData, ID_KWS_FoamParticlesBuffer, ID_KWS_FoamParticlesBuffer2);


            if (particlesData.ParticlesTimeSlicingFrame == lastSliceFrame)
            {
#if UNITY_EDITOR_OSX || UNITY_METAL
                //idk why, but metal API sometimes crashes with indirectArgs using Dispatch
                var args = new uint[4] { 6u, (uint)zone.MaxFoamParticlesBudget - 1, 0, 0 }; //trinagless count, instances count, 0, 0
                particlesData.ParticlesIndirectArgs.SetData(args);
#else
                ParticlesCopyCounters(cmd, particlesData);
                ParticlesKernelComputeIndirectRenderingArgs(cmd, particlesData, particleCS);
#endif
                
                particlesData.SwapParticlesBuffers();

                particlesData.ParticlesInterpolationTime = 0;
            }

            particlesData.IterateSlice();
        }

        private void ExecuteSplashParticles(CommandBuffer cmd, Camera cam, int fpsFrames, KWS_DynamicWavesSimulationZone zone)
        {
            var simData       = zone._simulationData;
            var particlesData = simData.SplashParticlesData;
            var particleCS    = particlesData._particlesComputeShader;
            if (!particleCS) return;

            var tileSize   = 64f;
            var tilesCount = Mathf.CeilToInt(cam.pixelWidth / tileSize * (cam.pixelHeight / tileSize));
            particlesData.TileParticleCountBuffer = KWS_CoreUtils.GetOrUpdateBuffer<uint>(ref particlesData.TileParticleCountBuffer, tilesCount, ComputeBufferType.Structured);
            cmd.SetComputeIntParam(particleCS, KwsTilesCount, tilesCount);

            if (Time.frameCount <= 3) ClearBuffer(cmd, particlesData, particleCS);

            var deltaTime = fpsFrames / 60f;

            KWS_CoreUtils.SetAllVPCameraMatrices(cam, cmd, particleCS);

            ParticlesInitKernelData(cmd, cam, zone, particlesData, particleCS, deltaTime);
            ParticlesKernelSpawn(cmd, particlesData, particleCS, simData, ID_KWS_SplashParticlesBuffer1, ID_KWS_SplashParticlesBuffer2);
            ParticlesKernelInitGPUDispatch(cmd, particlesData, particleCS);
            ParticlesResetPinPongBuffers(cmd, particlesData);
            ParticlesKernelUpdate(cmd, particlesData, particleCS, simData, ID_KWS_SplashParticlesBuffer, ID_KWS_SplashParticlesBuffer2);
            ParticlesCopyCounters(cmd, particlesData);
            ParticlesKernelComputeIndirectRenderingArgs(cmd, particlesData, particleCS);

            particlesData.SwapParticlesBuffers();
            particlesData.ParticlesInterpolationTime = 0;
        }


        private void ClearBuffer(CommandBuffer cmd, ParticlesData particlesData, ComputeShader particleCS)
        {
            cmd.SetBufferCounterValue(particlesData.GetCurrentParticlesBuffer,  0);
            cmd.SetBufferCounterValue(particlesData.GetPreviousParticlesBuffer, 0);
            cmd.SetBufferCounterValue(particlesData.GetPreviousParticlesBuffer, 0);

            cmd.SetComputeBufferParam(particleCS, particlesData._kernelClearAll, KwsCounterBuffer,         particlesData.CounterBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelClearAll, KwsDispatchIndirectArgs,  particlesData.DispatchIndirectArgs);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelClearAll, KwsParticlesIndirectArgs, particlesData.ParticlesIndirectArgs);
            cmd.DispatchCompute(particleCS, particlesData._kernelClearAll, 1, 1, 1);
        }


        private void ParticlesInitKernelData(CommandBuffer cmd, Camera cam, KWS_DynamicWavesSimulationZone zone, ParticlesData particlesData, ComputeShader particleCS, float deltaTime)
        {
            cmd.SetKeyword("KWS_BAKED_ZONE", zone.ZoneType == SimulationZoneTypeMode.BakedSimulation);
            
            cmd.SetComputeFloatParam(particleCS, KwsDynamicWavesFlowSpeedMultiplier, zone.FlowSpeedMultiplier);
            cmd.SetComputeFloatParam(particleCS, KwsFoamStrengthRiver,               zone.FoamStrengthRiver);
            cmd.SetComputeFloatParam(particleCS, KwsFoamStrengthShoreline,           zone.FoamStrengthShoreline);
            
            cmd.SetComputeFloatParam(particleCS, KwsFoamDisappearSpeedRiver,      zone.FoamDisappearSpeedRiver);
            cmd.SetComputeFloatParam(particleCS, KwsFoamDisappearSpeedShoreline, zone.FoamDisappearSpeedShoreline);
            
           
            cmd.SetComputeFloatParam(particleCS,                   KwsDeltaTime, deltaTime * Time.timeScale);
            cmd.SetComputeFloatParam(particleCS,                   "KWS_UnscaledDeltaTime",  (deltaTime * Time.timeScale) /  Mathf.Max(1, WaterSystem.Instance.SimulationFPSMultiplier));

            cmd.SetComputeVectorParam(particleCS, KwsDistancePerPixel, new Vector2(2f * zone.Size.x / zone.TextureSize.x, 2f * zone.Size.z / zone.TextureSize.y));
            cmd.SetComputeIntParam(particleCS, MaxParticles, particlesData.MaxParticlesBudget);
            cmd.SetComputeVectorParam(particleCS, KwsWorldSpaceCameraPos, cam.transform.position);
            cmd.SetComputeVectorParam(particleCS, KwsCameraForward,       cam.transform.forward);
            cmd.SetComputeIntParam(particleCS, KwsParticlesTimeSlicingFrame, particlesData.ParticlesTimeSlicingFrame);
            cmd.SetComputeFloatParam(particleCS, KwsSplashParticlesBudgetNormalized, _normalizedBudget[zone.MaxSplashParticlesBudget]);
            cmd.SetComputeIntParam(particleCS, KwsCurrentFrame, particlesData.CurrentFrame);
            cmd.SetComputeVectorParam(particleCS, KwsCurrentScreenSize, new Vector4(cam.pixelWidth, cam.pixelHeight, 0, 0)); //_ScreenParams doesnt works in editor

            cmd.SetComputeIntParam(particleCS, KwsUsePhytoplanktonEmission, zone.UsePhytoplanktonEmission ? 1 : 0);
        }

        private void ParticlesKernelSpawn(CommandBuffer cmd, ParticlesData particlesData, ComputeShader particleCS, SimulationData simData, int bufferID1, int bufferID2)
        {
            if (KWS_TileZoneManager.IsAnyDynamicWavesUseColorMode) cmd.SetComputeTextureParam(particleCS, particlesData._kernelSpawnParticles, KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesColorDataRT, simData.GetColorTarget);
            var target = simData.GetTarget;

            cmd.SetComputeTextureParam(particleCS, particlesData._kernelSpawnParticles, KWS_ShaderConstants.DynamicWaves.KWS_DynamicWaves,                 target);
            cmd.SetComputeTextureParam(particleCS, particlesData._kernelSpawnParticles, KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesAdditionalDataRT, simData.GetAdditionalTarget);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelSpawnParticles, KwsCounterBuffer, particlesData.CounterBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelSpawnParticles, bufferID1,           particlesData.GetCurrentParticlesBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelSpawnParticles, bufferID2,           particlesData.GetPreviousParticlesBuffer);
            if (particlesData.TileParticleCountBuffer != null) cmd.SetComputeBufferParam(particleCS, particlesData._kernelSpawnParticles, KwsTileParticleCount, particlesData.TileParticleCountBuffer);


            var dispatchSize = new Vector2(Mathf.CeilToInt(target.rt.width / 8f), Mathf.CeilToInt(target.rt.height / 8f));
            cmd.DispatchCompute(particleCS, particlesData._kernelSpawnParticles, (int)dispatchSize.x, (int)dispatchSize.y, 1);
        }


        private void ParticlesKernelInitGPUDispatch(CommandBuffer cmd, ParticlesData particlesData, ComputeShader particleCS)
        {
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelComputeDispatchArgsForUpdateParticles, KwsCounterBuffer,         particlesData.CounterBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelComputeDispatchArgsForUpdateParticles, KwsDispatchIndirectArgs,  particlesData.DispatchIndirectArgs);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelComputeDispatchArgsForUpdateParticles, KwsParticlesIndirectArgs, particlesData.ParticlesIndirectArgs);
            if (particlesData.TileParticleCountBuffer != null) cmd.SetComputeBufferParam(particleCS, particlesData._kernelComputeDispatchArgsForUpdateParticles, KwsTileParticleCount, particlesData.TileParticleCountBuffer);

            cmd.DispatchCompute(particleCS, particlesData._kernelComputeDispatchArgsForUpdateParticles, 1, 1, 1);
        }


        private void ParticlesResetPinPongBuffers(CommandBuffer cmd, ParticlesData particlesData)
        {
            cmd.SetBufferCounterValue(particlesData.GetPreviousParticlesBuffer, 0);
        }

        private void ParticlesKernelUpdate(CommandBuffer cmd, ParticlesData particlesData, ComputeShader particleCS, SimulationData simData, int bufferReadOnlyID, int bufferID2)
        {
            if (KWS_TileZoneManager.IsAnyDynamicWavesUseColorMode) cmd.SetComputeTextureParam(particleCS, particlesData._kernelSpawnParticles, KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesColorDataRT, simData.GetColorTarget);

            cmd.SetComputeTextureParam(particleCS, particlesData._kernelUpdateParticles, KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesAdditionalDataRT, simData.GetAdditionalTarget);
            cmd.SetComputeTextureParam(particleCS, particlesData._kernelUpdateParticles, KWS_ShaderConstants.DynamicWaves.KWS_DynamicWaves,                 simData.GetTarget);
            cmd.SetComputeTextureParam(particleCS, particlesData._kernelUpdateParticles, KwsKwsPerlinNoise,                                                 WaterSharedResources.KWS_PerlinNoise.GetSafeTexture());
            
            
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelUpdateParticles, KwsCounterBuffer, particlesData.CounterBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelUpdateParticles, bufferReadOnlyID,    particlesData.GetCurrentParticlesBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelUpdateParticles, bufferID2,           particlesData.GetPreviousParticlesBuffer);
            if (particlesData.TileParticleCountBuffer != null) cmd.SetComputeBufferParam(particleCS, particlesData._kernelUpdateParticles, KwsTileParticleCount, particlesData.TileParticleCountBuffer);
            
            
            cmd.DispatchCompute(particleCS, particlesData._kernelUpdateParticles, particlesData.DispatchIndirectArgs, 0);
        }

        private void ParticlesCopyCounters(CommandBuffer cmd, ParticlesData particlesData)
        {
            cmd.CopyCounterValue(particlesData.GetPreviousParticlesBuffer, particlesData.CounterBuffer, 0);
        }


        private void ParticlesKernelComputeIndirectRenderingArgs(CommandBuffer cmd, ParticlesData particlesData, ComputeShader particleCS)
        {
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelComputeDispatchArgsForInstancedRenderingParticles, KwsCounterBuffer,         particlesData.CounterBuffer);
            cmd.SetComputeBufferParam(particleCS, particlesData._kernelComputeDispatchArgsForInstancedRenderingParticles, KwsParticlesIndirectArgs, particlesData.ParticlesIndirectArgs);
            cmd.DispatchCompute(particleCS, particlesData._kernelComputeDispatchArgsForInstancedRenderingParticles, 1, 1, 1);
        }
        
       
        private void ExecuteParticles(Camera cam)
        {
            var simZones = KWS_TileZoneManager.VisibleDynamicWavesZones;
            foreach (var iZone in simZones)
            {
                var zone = (KWS_DynamicWavesSimulationZone)iZone;

                if(!zone.IsZoneVisible || !zone.IsZoneInitialized || zone.ZoneType == SimulationZoneTypeMode.BakedSimulation) continue;
                
                if (zone.UseFoamParticles)
                {
                    var particlesData = zone._simulationData.FoamParticlesData;
                    var mat           = particlesData._particlesMaterial;

                    if (particlesData.GetCurrentParticlesBuffer != null &&
                        particlesData.GetCurrentParticlesBuffer.count > 0)
                    {
                        mat.SetBuffer(KwsFoamParticlesBuffer, particlesData.GetCurrentParticlesBuffer);
                        mat.SetFloat(KwsParticlesFoamInterpolationTime, particlesData.ParticlesInterpolationTime);
                        mat.SetFloat(KwsFoamParticlesScale,             zone.FoamParticlesScale);
                        mat.SetFloat(KwsFoamParticlesAlphaMultiplier,   zone.FoamParticlesAlphaMultiplier);
                        mat.SetKeyword("KWS_USE_PHYTOPLANKTON_EMISSION",       zone.UsePhytoplanktonEmission);
                    
                        UpdateSimulationShaderParams(mat, zone);

                        var renderParams = particlesData._particlesRenderParams;
                        renderParams.camera      = cam;
                        renderParams.worldBounds = zone.Bounds;
                        Graphics.RenderPrimitivesIndirect(renderParams, MeshTopology.Triangles, particlesData.ParticlesIndirectArgs);
                    }
                  
                }

                if (zone.UseSplashParticles)
                {
                    var particlesData = zone._simulationData.SplashParticlesData;
                    var mat           = particlesData._particlesMaterial;

                    if (particlesData.GetCurrentParticlesBuffer != null &&
                        particlesData.GetCurrentParticlesBuffer.count > 0)
                    {
                        mat.SetTexture(KWS_ShaderConstants.DynamicWaves.KWS_DynamicWavesColorDataRT,
                            zone._simulationData.GetColorTarget);
                        mat.SetBuffer(KwsSplashParticlesBuffer, particlesData.GetCurrentParticlesBuffer);
                        mat.SetFloat(KwsParticlesSplashInterpolationTime, particlesData.ParticlesInterpolationTime);
                        mat.SetFloat(KwsSplashParticlesScale, zone.SplashParticlesScale);
                        mat.SetFloat(KwsSplashParticlesAlphaMultiplier, zone.SplashParticlesAlphaMultiplier);

                        var isVertexShadow = zone.ReceiveShadowMode is SplashReceiveShadowModeEnum.DirectionalLowQuality
                            or SplashReceiveShadowModeEnum.AllShadowsLowQuality;
                        var isDirShadowOnly =
                            zone.ReceiveShadowMode is SplashReceiveShadowModeEnum.DirectionalLowQuality
                                or SplashReceiveShadowModeEnum.DirectionalHighQuality;
                        var isAllShadows = zone.ReceiveShadowMode is SplashReceiveShadowModeEnum.AllShadowsLowQuality
                            or SplashReceiveShadowModeEnum.AllShadowsHighQuality;

                        mat.SetKeyword("KWS_USE_PER_VERTEX_SHADOWS", isVertexShadow);
                        mat.SetKeyword("KWS_USE_DIR_SHADOW", isDirShadowOnly);
                        mat.SetKeyword("KWS_USE_ALL_SHADOWS", isAllShadows);
                        mat.SetKeyword("KWS_USE_SPLASH_SHADOW_CAST_FAST",
                            zone.CastShadowMode == SplashCasticShadowModeEnum.LowQuality);

                        UpdateSimulationShaderParams(mat, zone);

                        var renderParams = particlesData._particlesRenderParams;
                        renderParams.camera = cam;
                        renderParams.worldBounds = zone.Bounds;
                        renderParams.shadowCastingMode = zone.CastShadowMode == SplashCasticShadowModeEnum.Disabled
                            ? ShadowCastingMode.Off
                            : ShadowCastingMode.On;

                        Graphics.RenderPrimitivesIndirect(renderParams, MeshTopology.Triangles,
                            particlesData.ParticlesIndirectArgs);
                    }
                }
            }
        }


        private static void UpdateWetDecalPositon(Camera cam, out Vector3 decalSize, out Vector3 decalPos)
        {
            var waterInstance = WaterSystem.Instance;
            var farDistance   = cam.farClipPlane * 0.5f;
            
            decalSize  = waterInstance.WorldSpaceBounds.size;
            decalPos   = cam.transform.position;
            decalPos.y = waterInstance.OceanLevel + Mathf.Max(waterInstance.WetnessHeightAboveWater, waterInstance.CurrentMaxHeightOffsetRelativeToWater);

            farDistance = Mathf.Min(farDistance, WaterSystem.QualitySettings.MeshDetailingFarDistance);
            decalSize.x = Mathf.Min(decalSize.x, farDistance);
            decalSize.y = Mathf.Min(decalSize.y, farDistance);
            decalSize.z = Mathf.Min(decalSize.z, farDistance);
            
            decalPos.y -= decalSize.y * 0.5f;
     
        }
        

        void UpdateWetDecal(Camera cam)
        {
#if KWS_URP || KWS_HDRP
            if (!_wetDecalProjector) return;
            
            UpdateWetDecalPositon(cam, out var decalSize, out var decalPos);
            var rotatedSize = new Vector3(decalSize.x, decalSize.z, decalSize.y);
            _wetDecalProjector.size               = rotatedSize;
            _wetDecalProjector.transform.position = decalPos;
            
            
#if UNITY_6000_0_OR_NEWER && (KWS_URP)
           _wetDecalProjector.renderingLayerMask = WaterSystem.Instance.WetDecalLayerMask;
#endif
            
#endif
        }

        
        private void ExecuteWetMap(WaterPassContext waterContext)
        {
            var useWetEffect = WaterQualityLevelSettings.ResolveQualityOverride(WaterSystem.Instance.WetEffect, WaterSystem.QualitySettings.UseWetEffect);
            
            if (!useWetEffect)
            {
                if (_wetDecalObject)
                {
                    KW_Extensions.SafeDestroy(_wetDecalObject);
                    _wetDecalObject = null;
                }

                return;
            }
            
            var cam           = waterContext.cam;
          

#if KWS_BUILTIN
            if (!_cubeMesh) _cubeMesh               = MeshUtils.CreateCubeMesh();
            if (!_wetMaterial) _wetMaterial         = KWS_CoreUtils.CreateMaterial("Hidden/KriptoFX/KWS/KWS_DynamicWavesWetDecal");
            if (!_wetMaterialZone) _wetMaterialZone = KWS_CoreUtils.CreateMaterial("Hidden/KriptoFX/KWS/KWS_DynamicWavesWetDecalZoneInstance");
            
            UpdateWetDecalPositon(cam, out var decalSize, out var decalPos);
            var decalTRS = Matrix4x4.TRS(decalPos, Quaternion.identity, decalSize);

            waterContext.cmd.SetRenderTarget(KWS_CoreUtils.GetMrt(BuiltinRenderTextureType.GBuffer0, BuiltinRenderTextureType.GBuffer1, waterContext.cameraColor), waterContext.cameraColor);
            waterContext.cmd.DrawMesh(_cubeMesh, decalTRS, _wetMaterial, 0, 0);

            foreach (var zone in KWS_TileZoneManager.VisibleBakedDynamicWavesZones)
            {
                if (zone.ZoneType == SimulationZoneTypeMode.BakedSimulation && zone.SavedMesh && zone.IsZoneInitialized)
                {
                    var pos = zone.Position;
                    pos.y = zone.bakedWaterLevel + BakedWetMapOffset;
                    var trs = Matrix4x4.TRS(pos, zone.Rotation, zone.Size);
                    UpdateSimulationShaderParams(_wetMaterialZone, zone);
                    waterContext.cmd.DrawMesh(zone.SavedMesh, trs, _wetMaterialZone, 0, 0);
                }
            }
#endif

#if KWS_URP || KWS_HDRP

            if (!_wetMaterial)
            {
               _wetMaterial = Resources.Load<Material>("PlatformSpecific/WetDecal");
            }
            
            if (!_wetDecalObject)
            {
                _wetDecalObject                    = new GameObject("WetnessDecal");
                #if KWS_DEBUG
                    _wetDecalObject.hideFlags          = HideFlags.DontSave;
                #else
                    _wetDecalObject.hideFlags          = HideFlags.HideAndDontSave;
                #endif
                //_wetDecalObject.transform.SetParent(WaterSystem.UpdateManagerObject.transform);
                _wetDecalObject.transform.rotation = Quaternion.Euler(90, 0, 0);
                _wetDecalProjector                 = _wetDecalObject.AddComponent<DecalProjector>();
                _wetDecalProjector.material        = _wetMaterial;
            }
#endif
        }

     
        private List<KWS_DynamicWavesSimulationEffector> GetInteractScriptsInArea(Vector3 pos, Vector3 size, Quaternion rotation)
        {
            _interactScriptsInArea.Clear();

            var halfSize   = new Vector2(size.x * 0.5f, size.z * 0.5f);
            var inverseRot = Quaternion.Inverse(rotation);

            foreach (var instance in KWS_TileZoneManager.DynamicWavesObjects)
            {
                var instancePos = instance.transform.position;
                var relative    = instancePos - pos;

                var local   = inverseRot * relative;
                var local2D = new Vector2(local.x, local.z);

                if (Mathf.Abs(local2D.x) <= halfSize.x && Mathf.Abs(local2D.y) <= halfSize.y) _interactScriptsInArea.Add(instance);
            }

            return _interactScriptsInArea;
        }

        internal class ParticlesData
        {
            public readonly int MaxTimeSlices = 4;

            internal int _kernelClearAll;
            internal int _kernelComputeDispatchArgsForInstancedRenderingParticles;
            internal int _kernelComputeDispatchArgsForUpdateParticles;
            internal int _kernelSpawnParticles;
            internal int _kernelUpdateParticles;

            private  ComputeBuffer _ParticlesBuffer1;
            private  ComputeBuffer _ParticlesBuffer2;
            internal ComputeShader _particlesComputeShader;

            internal Material      _particlesMaterial;
            internal RenderParams  _particlesRenderParams;
            internal ComputeBuffer CounterBuffer;
            public   int           CurrentFrame;

            internal ComputeBuffer DispatchIndirectArgs;
            public   int           MaxParticlesBudget;

            internal GraphicsBuffer ParticlesIndirectArgs;
            internal float          ParticlesInterpolationTime;

            internal int ParticlesTimeSlicingFrame;

            internal LocalKeyword  ShaderKeyword;
            internal ComputeBuffer TileParticleCountBuffer;
            public   ComputeBuffer GetCurrentParticlesBuffer  => CurrentFrame % 2 == 0 ? _ParticlesBuffer1 : _ParticlesBuffer2;
            public   ComputeBuffer GetPreviousParticlesBuffer => CurrentFrame % 2 == 0 ? _ParticlesBuffer2 : _ParticlesBuffer1;

            public void InitializeParticlesBuffers<T>(int maxParticles, string particlesShaderName, string shaderKeyword, bool isTriangle) where T : struct
            {
                if (_ParticlesBuffer1 == null || _ParticlesBuffer1.count != maxParticles)
                {
                    ReleaseParticlesBuffers();

                    MaxParticlesBudget = maxParticles;

                    _ParticlesBuffer1 = KWS_CoreUtils.GetOrUpdateBuffer<T>(ref _ParticlesBuffer1, maxParticles, ComputeBufferType.Append);
                    _ParticlesBuffer1.SetCounterValue(0);

                    _ParticlesBuffer2 = KWS_CoreUtils.GetOrUpdateBuffer<T>(ref _ParticlesBuffer2, maxParticles, ComputeBufferType.Append);
                    _ParticlesBuffer2.SetCounterValue(0);

                    CounterBuffer = new ComputeBuffer(1, sizeof(int), ComputeBufferType.IndirectArguments);
                    CounterBuffer.SetCounterValue(0);

                    ParticlesIndirectArgs = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, 4, sizeof(uint));
                    var args = new uint[4] { isTriangle ? 3u : 6u, 1, 0, 0 }; //trinagless count, instances count, 0, 0
                    ParticlesIndirectArgs.SetData(args);
                }

                if (!_particlesComputeShader)
                {
                    _particlesComputeShader = KWS_CoreUtils.LoadComputeShader("Common/CommandPass/KWS_DynamicWavesFoamParticlesCompute");

                    _kernelClearAll                                          = _particlesComputeShader.FindKernel("ClearAll");
                    _kernelUpdateParticles                                   = _particlesComputeShader.FindKernel("UpdateParticles");
                    _kernelComputeDispatchArgsForUpdateParticles             = _particlesComputeShader.FindKernel("ComputeDispatchArgsForUpdateParticles");
                    _kernelSpawnParticles                                    = _particlesComputeShader.FindKernel("SpawnParticles");
                    _kernelComputeDispatchArgsForInstancedRenderingParticles = _particlesComputeShader.FindKernel("ComputeDispatchArgsForInstancedRenderingParticles");
                }

                if (DispatchIndirectArgs == null)
                {
                    DispatchIndirectArgs = new ComputeBuffer(3, sizeof(int), ComputeBufferType.IndirectArguments);
                    var args = new uint[3] {1, 1, 1};
                    DispatchIndirectArgs.SetData(args);
                }

                if (_particlesMaterial == null) _particlesMaterial = KWS_CoreUtils.CreateMaterial(particlesShaderName, useWaterStencilMask: true);
                _particlesRenderParams = new RenderParams(_particlesMaterial);
                ShaderKeyword          = new LocalKeyword(_particlesComputeShader, shaderKeyword);

                _particlesComputeShader.SetKeyword(ShaderKeyword, true);
            }

            public void ReleaseParticlesBuffers()
            {
                KWS_CoreUtils.ReleaseComputeBuffers(_ParticlesBuffer1, _ParticlesBuffer2, CounterBuffer, DispatchIndirectArgs, TileParticleCountBuffer);
                _ParticlesBuffer1 = _ParticlesBuffer2 = CounterBuffer = DispatchIndirectArgs = TileParticleCountBuffer = null;

                ParticlesIndirectArgs?.Release();
                ParticlesIndirectArgs = null;

                KW_Extensions.SafeDestroy(_particlesComputeShader, _particlesMaterial);
                _particlesMaterial      = null;
                _particlesComputeShader = null;

                ParticlesTimeSlicingFrame  = 0;
                ParticlesInterpolationTime = 0;


                CurrentFrame = 0;

                this.WaterLog(string.Empty, KW_Extensions.WaterLogMessageType.Release);
            }

            public void SwapParticlesBuffers()
            {
                CurrentFrame++;
            }

            public void IterateSlice()
            {
                ParticlesTimeSlicingFrame++;
                if (ParticlesTimeSlicingFrame >= MaxTimeSlices) ParticlesTimeSlicingFrame = 0;
            }


            public void UpdateInterpolationTime(int framesCount60Fps, int skippedFrames, bool useSlices)
            {
                var timeSlices  = useSlices ? MaxTimeSlices : 1;
                var currentFPS  = 60f                                          / Mathf.Max(1, framesCount60Fps);
                var slicedDelta = WaterSystem.Instance.SimulationFPSMultiplier * KW_Extensions.DeltaTime() * (currentFPS / (1 + skippedFrames) / timeSlices);

                ParticlesInterpolationTime += slicedDelta;
            }
        }

        internal class SimulationData
        {
            //public Vector3 ZonePos;
            //public Vector3 ZoneSize;
            //public Vector4 NearFarSizeXZ;
            //public Vector2Int TextureSize;

            public int CurrentFrame;

            public Texture  Depth;
            public Texture  DepthSDF;
            public RTHandle DynamicWaves1;
            public RTHandle DynamicWaves2;
            public RTHandle DynamicWavesAdditionalData1;
            public RTHandle DynamicWavesAdditionalData2;
            public RTHandle DynamicWavesColorData1;
            public RTHandle DynamicWavesColorData2;
            public RTHandle DynamicWavesMask;

            public RTHandle DynamicWavesMaskColor;
            public RTHandle DynamicWavesMaskDepth;
            public RTHandle DynamicWavesNormals;

            public RTHandle DynamicWavesAdvectedUV1;
            public RTHandle DynamicWavesAdvectedUV2;
            
            public RTHandle DynamicWavesIntersections;


            internal ParticlesData FoamParticlesData   = new();
            internal ParticlesData SplashParticlesData = new();

            public RTHandle GetTarget               => DynamicWaves2;
            public RTHandle GetAdditionalTarget     => CurrentFrame % 2 == 0 ? DynamicWavesAdditionalData2 : DynamicWavesAdditionalData1;
            public RTHandle GetAdditionalTargetNext => CurrentFrame % 2 == 0 ? DynamicWavesAdditionalData1 : DynamicWavesAdditionalData2;
            public RTHandle GetNormals              => DynamicWavesNormals;
            
            public RTHandle GetAdvectedUVTarget     => CurrentFrame % 2 == 0 ? DynamicWavesAdvectedUV2 : DynamicWavesAdvectedUV1;
            public RTHandle GetAdvectedUVTargetNext => CurrentFrame % 2 == 0 ? DynamicWavesAdvectedUV1 : DynamicWavesAdvectedUV2;
            


            public RenderTexture GetColorTarget
            {
                get
                {
                    return (CurrentFrame % 2 == 0 ? DynamicWavesColorData2 : DynamicWavesColorData1).GetSafeTexture();
                }
            }

            public RTHandle GetColorTargetNext => CurrentFrame % 2 == 0 ? DynamicWavesColorData1 : DynamicWavesColorData2;


            public void InitializeSimTextures(int width, int height)
            {
                DynamicWaves1 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesRT1", colorFormat: GraphicsFormat.R16G16B16A16_UNorm);
                DynamicWaves2 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesRT2", colorFormat: GraphicsFormat.R16G16B16A16_UNorm);

                DynamicWavesAdditionalData1 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesAdditionalData1", colorFormat: GraphicsFormat.R8G8B8A8_UNorm);
                DynamicWavesAdditionalData2 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesAdditionalData2", colorFormat: GraphicsFormat.R8G8B8A8_UNorm);

                DynamicWavesNormals = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesNormals", colorFormat: GraphicsFormat.R8G8B8A8_SNorm);

                DynamicWavesMask      = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesMaskRT",      colorFormat: GraphicsFormat.R8G8B8A8_UNorm);
                DynamicWavesMaskDepth = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesMaskDepthRT", depthBufferBits: DepthBits.Depth16, colorFormat: GraphicsFormat.None);
             
               // "ShorelineWavesPass".WaterLog(DynamicWaves1, DynamicWavesAdditionalData1, DynamicWavesNormals, DynamicWavesMask, DynamicWavesMaskDepth);

                this.WaterLog(DynamicWaves1);
            }

            public void InitializeAdvectedUvTextures()
            {
                var width  = DynamicWaves1.rt.width;
                var height = DynamicWaves1.rt.height;
                
                DynamicWavesAdvectedUV1 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesAdvectedUV1", colorFormat: GraphicsFormat.R16G16B16A16_UNorm);
                DynamicWavesAdvectedUV2 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesAdvectedUV2", colorFormat: GraphicsFormat.R16G16B16A16_UNorm);

            }

            public void InitializeSimTexturesColor(CommandBuffer cmd)
            {
                var width  = DynamicWaves1.rt.width;
                var height = DynamicWaves1.rt.height;

                DynamicWavesMaskColor  = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesMaskColor",  colorFormat: GraphicsFormat.R8G8B8A8_UNorm);
                DynamicWavesColorData1 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesColorData1", colorFormat: GraphicsFormat.R8G8B8A8_UNorm);
                DynamicWavesColorData2 = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesColorData2", colorFormat: GraphicsFormat.R8G8B8A8_UNorm);
                
                CoreUtils.SetRenderTarget(cmd, DynamicWavesMaskColor,  ClearFlag.Color, Color.clear);
                CoreUtils.SetRenderTarget(cmd, DynamicWavesColorData1, ClearFlag.Color, Color.clear);
                CoreUtils.SetRenderTarget(cmd, DynamicWavesColorData2, ClearFlag.Color, Color.clear);


                "ShorelineWavesPass".WaterLog(DynamicWavesMaskColor, DynamicWavesColorData1);
            }

            public void InitializeIntersectionTextures()
            {
                var width  = DynamicWaves1.rt.width;
                var height = DynamicWaves1.rt.height;
                DynamicWavesIntersections = KWS_CoreUtils.RTHandles.Alloc(width, height, name: "_dynamicWavesIntersections",  colorFormat: GraphicsFormat.R16_SFloat);
            }
            

            public void InitializePrebakedDepth(Texture depth, Texture depthSDF, Vector3 zonePos, Vector3 zoneSize)
            {
                Depth    = depth;
                DepthSDF = depthSDF;
                //ZonePos = zonePos;
                // ZoneSize = zoneSize;

                // NearFarSizeXZ = new Vector4(zonePos.y + zoneSize.y * 0.5f, zoneSize.y, zoneSize.x, zoneSize.z);
                //TextureSize = new Vector2Int(Depth.width, Depth.height);
            }

            public void InitializePrebakedSimData(Texture dynamicWaves)
            {
                var cmd = new CommandBuffer();
                cmd.Blit(dynamicWaves, DynamicWaves1);
                cmd.Blit(dynamicWaves, DynamicWaves2);
                Graphics.ExecuteCommandBuffer(cmd);

                CurrentFrame = 3;
                this.WaterLog("InitializePrebakedSimData");
            }
            
            public void PostprocessPrebakedSimData(KWS_DynamicWavesSimulationZone zone)
            {
                var cmd    = new CommandBuffer();

                var target = GetTarget.rt;
                var tempRT = Shader.PropertyToID("KWS_PrebakedTempRT");
                cmd.GetTemporaryRT(tempRT, target.width, target.height, 0, FilterMode.Bilinear, target.graphicsFormat);
                
                UpdateSimulationShaderParams(cmd, zone);
                cmd.BlitTriangle(target, tempRT, _dynamicWavesMaterial, 5);
                cmd.Blit(tempRT, target);
                
                cmd.ReleaseTemporaryRT(tempRT);
                Graphics.ExecuteCommandBuffer(cmd);

            }

            public void InitializeParticlesBuffers(bool useFoamParticles, int maxFoamParticles, bool useSplashParticles, int maxSplashParticles)
            {
                if (useFoamParticles)
                {
                    FoamParticlesData.ReleaseParticlesBuffers();
                    FoamParticlesData.InitializeParticlesBuffers<KWS_DynamicWavesHelpers.FoamParticle>(maxFoamParticles, FoamParticlesShaderName, FoamComputeShaderKeyword, isTriangle: false);
                }

                if (useSplashParticles)
                {
                    SplashParticlesData.ReleaseParticlesBuffers();
                    SplashParticlesData.InitializeParticlesBuffers<KWS_DynamicWavesHelpers.SplashParticle>(maxSplashParticles, SplashParticlesShaderName, SplashComputeShaderKeyword, isTriangle: true);
                }
            }


            public void InitializeWetDecalData()
            {
            }

            public void SwapSimulationBuffers()
            {
                CurrentFrame++;
            }


            public void Release()
            {
                DynamicWaves1?.Release();
                DynamicWaves2?.Release();
                DynamicWavesAdditionalData1?.Release();
                DynamicWavesAdditionalData2?.Release();
                DynamicWavesNormals?.Release();
                DynamicWavesMask?.Release();
                DynamicWavesMaskDepth?.Release();

                DynamicWavesColorData1?.Release();
                DynamicWavesColorData2?.Release();
                DynamicWavesMaskColor?.Release();
                
                DynamicWavesAdvectedUV1?.Release();
                DynamicWavesAdvectedUV2?.Release();
                
                DynamicWavesIntersections?.Release();
              
                DynamicWaves1           = DynamicWaves2           = DynamicWavesAdditionalData1 = DynamicWavesAdditionalData2 = DynamicWavesNormals = DynamicWavesMask = DynamicWavesMaskDepth = null;
                DynamicWavesAdvectedUV1 = DynamicWavesAdvectedUV2 = null;
              
                DynamicWavesColorData1    = DynamicWavesColorData2 = DynamicWavesMaskColor = null;
                DynamicWavesIntersections = null;

                FoamParticlesData.ReleaseParticlesBuffers();
                SplashParticlesData.ReleaseParticlesBuffers();


                CurrentFrame = 0;

                this.WaterLog(string.Empty, KW_Extensions.WaterLogMessageType.ReleaseRT);
            }
        }
    }
}