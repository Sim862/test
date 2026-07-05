using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using static KWS.KWS_ShaderConstants;

namespace KWS
{
    internal class WaterPrePass : WaterPass
    {
        internal override string  PassName => "Water.PrePass";

        readonly Vector2 _rtScale = new Vector2(0.35f, 0.35f);
        
        
        private  KW_PyramidBlur _pyramidBlur = new KW_PyramidBlur();
        private  RTHandle       _tempIntersectionTensionRT;
        Material       _prePassMaterial;
        Material       _prePassMaterialCustomMesh;
        Material       _prePassMaterialZoneInstance;
        
        

    
        public WaterPrePass()
        {
            _prePassMaterial = KWS_CoreUtils.CreateMaterial(KWS_ShaderConstants.ShaderNames.WaterPrePassShaderName, useWaterStencilMask: true);
            _prePassMaterialCustomMesh = KWS_CoreUtils.CreateMaterial(KWS_ShaderConstants.ShaderNames.WaterPrePassCustomMeshShaderName, useWaterStencilMask: true);
            _prePassMaterialZoneInstance = KWS_CoreUtils.CreateMaterial(KWS_ShaderConstants.ShaderNames.WaterPrePassZoneInstanceShaderName, useWaterStencilMask: true);
        }

        void InitializePrepassTextures()
        {
            if (WaterSharedResources.WaterPrePassRT0 != null) return;

            WaterSharedResources.WaterPrePassRT0 = KWS_CoreUtils.RTHandleAllocVR(_rtScale, name: "_waterPrePassRT0", colorFormat: GraphicsFormat.R8G8B8A8_UNorm);
            WaterSharedResources.WaterPrePassRT1 = KWS_CoreUtils.RTHandleAllocVR(_rtScale, name: "_waterPrePassRT1", colorFormat: GraphicsFormat.R16G16_SNorm);
            WaterSharedResources.WaterDepthRT    = KWS_CoreUtils.RTHandleAllocVR(_rtScale, name: "_waterDepthRT",    depthBufferBits: DepthBits.Depth24, colorFormat: GraphicsFormat.None);
           
            Shader.SetGlobalTexture(MaskPassID.KWS_WaterPrePassRT0, WaterSharedResources.WaterPrePassRT0);
            Shader.SetGlobalTexture(MaskPassID.KWS_WaterPrePassRT1, WaterSharedResources.WaterPrePassRT1);
            Shader.SetGlobalTexture(MaskPassID.KWS_WaterDepthRT,    WaterSharedResources.WaterDepthRT);

            this.WaterLog(WaterSharedResources.WaterPrePassRT0, WaterSharedResources.WaterPrePassRT1, WaterSharedResources.WaterDepthRT);
        }

        void InitializeIntersectionHalflineTensionTextures()
        {
            if (WaterSharedResources.WaterIntersectionHalfLineTensionMaskRT != null) return;

            WaterSharedResources.WaterIntersectionHalfLineTensionMaskRT = KWS_CoreUtils.RTHandleAllocVR(_rtScale, name: "_waterIntersectionHalfLineTensionMaskRT", colorFormat: GraphicsFormat.R8_UNorm);
            _tempIntersectionTensionRT                                  = KWS_CoreUtils.RTHandleAllocVR(_rtScale, name: "_tempIntersectionTensionRT",              colorFormat: GraphicsFormat.R8_UNorm);
            Shader.SetGlobalTexture(MaskPassID.KWS_WaterIntersectionHalfLineTensionMaskRT, WaterSharedResources.WaterIntersectionHalfLineTensionMaskRT);
        }


        void ReleaseTextures()
        {
            WaterSharedResources.WaterPrePassRT0?.Release();
            WaterSharedResources.WaterPrePassRT1?.Release();
            WaterSharedResources.WaterDepthRT?.Release();
            WaterSharedResources.WaterIntersectionHalfLineTensionMaskRT?.Release();

            WaterSharedResources.WaterBackfacePrePassRT0?.Release();
            WaterSharedResources.WaterBackfacePrePassRT1?.Release();
            WaterSharedResources.WaterBackfaceDepthRT?.Release();

            WaterSharedResources.WaterPrePassRT0                 = WaterSharedResources.WaterPrePassRT1                 = WaterSharedResources.WaterDepthRT = WaterSharedResources.WaterIntersectionHalfLineTensionMaskRT = null;
            WaterSharedResources.WaterBackfacePrePassRT0 = WaterSharedResources.WaterBackfacePrePassRT1 = WaterSharedResources.WaterBackfaceDepthRT = null;

            _tempIntersectionTensionRT?.Release();
            _tempIntersectionTensionRT = null;

            this.WaterLog(string.Empty, KW_Extensions.WaterLogMessageType.ReleaseRT);
        }

        public override void Release()
        {
            ReleaseTextures();
            _pyramidBlur.Release();
            KW_Extensions.SafeDestroy(_prePassMaterial, _prePassMaterialCustomMesh, _prePassMaterialZoneInstance);
            _prePassMaterial             = null;
            _prePassMaterialCustomMesh   = null;
            _prePassMaterialZoneInstance = null;

            this.WaterLog(string.Empty, KW_Extensions.WaterLogMessageType.Release);
        }

        public override void ExecuteCommandBuffer(WaterPass.WaterPassContext waterContext)
        {
            var useUnderwaterEffect     = WaterQualityLevelSettings.ResolveQualityOverride(WaterSystem.Instance.UnderwaterEffect, WaterSystem.QualitySettings.UseUnderwaterEffect);
            var useIntersectionHalfline = useUnderwaterEffect && WaterSystem.Instance.UseUnderwaterHalfLineTensionEffect        && WaterSystem.IsCameraPartialUnderwater;
            var useOceanUnderwater      = useUnderwaterEffect && WaterSystem.IsCameraPartialUnderwater;
            
            InitializePrepassTextures();
            if (useIntersectionHalfline) InitializeIntersectionHalflineTensionTextures();
            waterContext.cmd.SetGlobalVector(MaskPassID.KWS_WaterPrePass_RTHandleScale, WaterSharedResources.WaterPrePassRT0.rtHandleProperties.rtHandleScale);
           
            CoreUtils.SetRenderTarget(waterContext.cmd, KWS_CoreUtils.GetMrt(WaterSharedResources.WaterPrePassRT0, WaterSharedResources.WaterPrePassRT1), WaterSharedResources.WaterDepthRT, 
                                      ClearFlag.All, Color.clear);
            
            
            #if KWS_HD_MODULE_INSTALLED
                if (useOceanUnderwater)
                {  
                    DrawOceanUnderwaterFarPlane(waterContext.cmd, _prePassMaterial);//draw far plane volume underwater mask for the ocean
                }
                DrawInstancedQuadTree(waterContext.cam, waterContext.cmd, _prePassMaterial, shaderPass: 0);
            #endif

            
            CoreUtils.SetRenderTarget(waterContext.cmd, KWS_CoreUtils.GetMrt(WaterSharedResources.WaterPrePassRT0, WaterSharedResources.WaterPrePassRT1), WaterSharedResources.WaterDepthRT, 
                                      ClearFlag.None, Color.clear);
            
            ExecuteCustomMeshes(waterContext.cam, waterContext.cmd, _prePassMaterialCustomMesh, 0);
            ExecuteBakedZoneMeshes(waterContext.cam, waterContext.cmd, _prePassMaterialZoneInstance, 0);
            
            if (useIntersectionHalfline)
            {
                waterContext.cmd.BlitTriangleRTHandle(WaterSharedResources.WaterPrePassRT0, _tempIntersectionTensionRT, _prePassMaterial, ClearFlag.Color, Color.clear, pass: 3);
                var scale = WaterSystem.Instance.UnderwaterHalfLineTensionScale;
                scale = Mathf.Lerp(1f, 3f, scale);
                _pyramidBlur.ComputeBlurPyramid(scale, _tempIntersectionTensionRT, WaterSharedResources.WaterIntersectionHalfLineTensionMaskRT, waterContext.cmd, _rtScale);
            }
        }

        void ExecuteCustomMeshes(Camera cam, CommandBuffer cmd,  Material mat, int shaderPass)
        {
            var meshZones = KWS_TileZoneManager.VisibleCustomMeshZones;
            foreach (var zone in meshZones)
            {
                if (zone.OverrideMesh && zone.CustomMesh)
                {
                    cmd.DrawMesh(zone.CustomMesh, zone.CachedFittedMatrix, mat, 0, shaderPass);
                }
            }
        } 
        
        void ExecuteBakedZoneMeshes(Camera cam, CommandBuffer cmd,  Material mat, int shaderPass)
        {
            foreach (var zone in KWS_TileZoneManager.VisibleBakedDynamicWavesZones)
            {
                if (zone.ZoneType == KWS_DynamicWavesSimulationZone.SimulationZoneTypeMode.BakedSimulation && zone.SavedMesh && zone.IsZoneInitialized)
                {
                    var pos = zone.Position;
                    pos.y = zone.bakedWaterLevel;
                    var trs = Matrix4x4.TRS(pos, zone.Rotation, zone.Size);
                    
                    DynamicWavesPass.UpdateSimulationShaderParams(mat, zone);
                    cmd.DrawMesh(zone.SavedMesh, trs, mat, 0, shaderPass);
                }
            }

        }

#if KWS_HD_MODULE_INSTALLED
        void DrawOceanUnderwaterFarPlane( CommandBuffer cmd, Material mat)
        {
            cmd.SetGlobalFloat(KWS_ShaderConstants.PrePass.KWS_OceanLevel, WaterSystem.Instance.WaterLevel);
            CoreUtils.SetRenderTarget(cmd, WaterSharedResources.WaterPrePassRT0, ClearFlag.None, Color.clear);
            cmd.BlitTriangle(mat, pass: 2);
        }
        
        void DrawInstancedQuadTree(Camera cam, CommandBuffer cmd, Material mat, int shaderPass)
        {
            var isFastMode = WaterSystem.IsCameraPartialUnderwater == false && KWS_TileZoneManager.VisibleLocalWaterZones.Count == 0;

            if (!OceanRenderPass._meshQuadTree.TryGetRenderingContext(cam, isFastMode, out var context)) return;

            if (context.chunkInstance == null || mat == null || context.visibleChunksArgs == null)
            {
                Debug.LogError($"Water PrePass.DrawInstancedQuadTree error: {context.chunkInstance}, {mat},  {context.visibleChunksArgs}");
                return;
            }

            if (context.visibleChunksComputeBuffer != null)
            {
                CoreUtils.SetRenderTarget(cmd,
                    KWS_CoreUtils.GetMrt(WaterSharedResources.WaterPrePassRT0, WaterSharedResources.WaterPrePassRT1),
                    WaterSharedResources.WaterDepthRT,
                    ClearFlag.None, Color.clear);

                cmd.SetGlobalBuffer(KWS_ShaderConstants.StructuredBuffers.InstancedMeshData,
                    context.visibleChunksComputeBuffer);
                cmd.DrawMeshInstancedIndirect(context.chunkInstance, 0, mat, shaderPass, context.visibleChunksArgs);
            }
        }

#endif
     
    }
}