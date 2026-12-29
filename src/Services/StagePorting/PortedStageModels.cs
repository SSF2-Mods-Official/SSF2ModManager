using System.Collections.Generic;

namespace SSF2ModManager.Services.StagePorting
{
    public enum ExternalStageSourceKind
    {
        Crusade,
        RivalsOfAether,
        Mugen
    }

    public readonly record struct RectD(double X, double Y, double Width, double Height);

    public sealed record PortedSpawnPoint(double X, double Y, bool FaceLeft = false);

    public sealed record PortedLedge(double X, double Y, bool IsRight);

    public sealed class PortedMaskImage
    {
        public string PngPath { get; init; } = "";
        public double X { get; init; }
        public double Y { get; init; }
        public double ScaleX { get; init; } = 1.0;
        public double ScaleY { get; init; } = 1.0;
    }

    public sealed class PortedCameraLayer
    {
        public string PngPath { get; init; } = "";
        public List<string> ExtraStripPngPaths { get; init; } = new();
        public int FrameCount { get; init; } = 1;
        public int FrameWidth { get; init; }
        public int FrameHeight { get; init; }
        public int FramesPerChunk { get; init; } = 1;
        public int TicksPerFrame { get; init; } = 4;
        public double Width { get; init; }
        public double Height { get; init; }
        public double OffsetX { get; init; }
        public double OffsetY { get; init; }
        public double ScaleX { get; init; } = 1.0;
        public double ScaleY { get; init; } = 1.0;
        public double XPanMultiplier { get; init; }
        public double YPanMultiplier { get; init; }
        public double AutoScrollX { get; init; }
        public double AutoScrollY { get; init; }
        public bool HorizontalTile { get; init; }
        public bool Foreground { get; init; }
    }

    public sealed class PortedWorldSprite
    {
        public string PngPath { get; init; } = "";
        public List<string> ExtraStripPngPaths { get; init; } = new();
        public int FrameCount { get; init; } = 1;
        public int FrameWidth { get; init; }
        public int FrameHeight { get; init; }
        public int FramesPerChunk { get; init; } = 1;
        public int TicksPerFrame { get; init; } = 4;
        public double X { get; init; }
        public double Y { get; init; }
        public double ScaleX { get; init; } = 1.0;
        public double ScaleY { get; init; } = 1.0;
        public double Alpha { get; init; } = 1.0;
        public string BlendMode { get; init; } = "normal";
        public double ParallaxX { get; init; }
        public double ParallaxY { get; init; }
        public double AutoScrollX { get; init; }
        public double AutoScrollY { get; init; }
        public double SinAmpX { get; init; }
        public double SinPeriodX { get; init; }
        public double SinPhaseX { get; init; }
        public double SinAmpY { get; init; }
        public double SinPeriodY { get; init; }
        public double SinPhaseY { get; init; }
        public bool TileX { get; init; }
        public bool TileY { get; init; }
        public bool Foreground { get; init; }
        public double DepthOrder { get; init; }
        public bool ManagedByGml { get; init; }
        public int RoaLayerIndex { get; init; }
        public double RoaOffsetX { get; init; }
        public double RoaOffsetY { get; init; }
    }

    public sealed class PortedRoaNamedSprite
    {
        public string Name { get; init; } = "";
        public string PngPath { get; init; } = "";
        public List<string> ExtraStripPngPaths { get; init; } = new();
        public int FrameCount { get; init; } = 1;
        public int FrameWidth { get; init; }
        public int FrameHeight { get; init; }
        public int FramesPerChunk { get; init; } = 1;
        public double OffsetX { get; init; }
        public double OffsetY { get; init; }
        public int TexScale { get; init; } = 1;
    }

    public sealed class PortedRoaDynamicPlatform
    {
        public string Key { get; init; } = "";
        public bool IsSolid { get; init; }
        public int Width { get; init; }
        public int Height { get; init; }
        public double OffsetX { get; init; }
        public double OffsetY { get; init; }
        public int TexScale { get; init; } = 1;
        public string SpriteName { get; init; } = "";
    }

    public sealed class PortedStageSfx
    {
        public string Name { get; init; } = "";
        public byte[] Mp3Bytes { get; init; } = System.Array.Empty<byte>();
    }

    public sealed class PortedStageVisualVariant
    {
        public List<PortedCameraLayer> CameraLayers { get; } = new();
        public List<PortedWorldSprite> WorldSprites { get; } = new();
    }

    public sealed class PortedStageAlternateLayout
    {
        public PortedMaskImage? SolidTerrainMask { get; set; }
        public List<PortedMaskImage> SoftPlatformMasks { get; } = new();
        public List<PortedLedge> Ledges { get; } = new();
        public List<PortedSpawnPoint> Spawns { get; } = new();
        public List<PortedSpawnPoint> Respawns { get; } = new();
        public List<PortedWorldSprite> WorldSprites { get; } = new();
        public uint? BackdropColorRgb { get; set; }
    }

    public sealed class PortedAudioTrack
    {
        public string FilePath { get; init; } = "";
        public string Title { get; init; } = "";
        public int LoopStartMs { get; init; }
        public int LoopEndMs { get; init; }
        public long LoopStartSamples { get; init; }
        public long LoopEndSamples { get; init; }
        public string? IntroFilePath { get; init; }
    }

    public sealed class PortedMugenCamera
    {
        public double BoundLeft { get; init; }
        public double BoundRight { get; init; }
        public double BoundHigh { get; init; }
        public double BoundLow { get; init; }
        public double FloorY { get; init; }
        public double FloorTension { get; init; } = 60.0;
        public double VerticalFollow { get; init; } = 0.5;
        public double ZoomIn { get; init; } = 1.0;
        public double ZoomOut { get; init; } = 1.0;
        public double BaseWidth { get; init; } = 640.0;
        public double BaseHeight { get; init; } = 360.0;
        public double WallLeft { get; init; }
        public double WallRight { get; init; }
    }

    public sealed class PortedMoving3DPlatform
    {
        public int NodeIndex { get; init; }
        public int PlatformIndex { get; init; }
        public double AmplitudeSsf2 { get; init; }
        public double SpeedRad { get; init; } = 0.65;
        public double PhaseRad { get; init; }
        public double UnitsPerPx { get; init; } = 0.031895;
    }

    public sealed class PortedGlbModel
    {
        public string SourcePath { get; init; } = "";
        public double OffsetX { get; init; }
        public double OffsetY { get; init; }
        public double OffsetZ { get; init; }
        public double ScaleX { get; init; } = 1.0;
        public double ScaleY { get; init; } = 1.0;
        public double ScaleZ { get; init; } = 1.0;
        public double FovDeg { get; init; } = 45.0;
        public double CamY { get; init; } = 0.25;
        public double CamZ { get; init; } = 3.2;
        public double FloorY { get; set; }
        public double PlatformCenterX { get; set; }
        public double PlatformWidth { get; set; }
        public double EyeLiftFactor { get; set; } = 0.65;
        public bool Animated { get; set; }
        public bool StudioMode { get; set; }
        public bool StageBuilderRuntime { get; set; }
        public List<PortedMoving3DPlatform> MovingPlatforms { get; } = new();
    }

    public sealed class PortedStageSpec
    {
        public string SourceId { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string? Author { get; init; }
        public string? Description { get; init; }
        public string? Series { get; init; }
        public ExternalStageSourceKind SourceKind { get; init; }
        public RectD CameraBounds { get; set; } = new(-320, -180, 640, 360);
        public RectD DeathBounds { get; set; } = new(-540, -400, 1080, 800);
        public RectD? SmashBallBounds { get; set; }
        public double CameraCenterY { get; set; }
        public double MinZoomHeight { get; set; } = 360.0;
        public bool LockCameraZoom { get; set; }
        public double FixedCameraWidth { get; set; } = 640.0;
        public double FixedCameraHeight { get; set; } = 360.0;
        public PortedMugenCamera? MugenCamera { get; set; }
        public PortedGlbModel? GlbModel { get; set; }
        public string? BackgroundVideoPath { get; set; }
        public string? PictoHazardsJson { get; set; }
        public bool ForceAetherMode { get; set; }
        public PortedStageAlternateLayout? AetherLayout { get; set; }
        public List<PortedRoaNamedSprite> RoaNamedSprites { get; } = new();
        public List<PortedRoaDynamicPlatform> RoaDynamicPlatforms { get; } = new();
        public List<PortedStageSfx> StageSfx { get; } = new();
        public Newtonsoft.Json.Linq.JObject? RoaGmlProgram { get; set; }
        public List<PortedSpawnPoint> Spawns { get; } = new();
        public List<PortedSpawnPoint> Respawns { get; } = new();
        public List<PortedLedge> Ledges { get; } = new();
        public PortedMaskImage? SolidTerrainMask { get; set; }
        public List<PortedMaskImage> SoftPlatformMasks { get; } = new();
        public List<PortedCameraLayer> CameraLayers { get; } = new();
        public List<PortedWorldSprite> WorldSprites { get; } = new();
        public List<PortedStageVisualVariant> VisualVariants { get; } = new();
        public string? PreviewImagePath { get; set; }
        public uint? BackdropColorRgb { get; set; }
        public bool EnableReflection { get; set; }
        public List<PortedAudioTrack> MusicTracks { get; } = new();
    }

    public sealed class DetectedExternalStage
    {
        public ExternalStageSourceKind Kind { get; init; }
        public string SourceId { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public bool HasExplicitName { get; init; }
        public string RootPath { get; init; } = "";
        public string? PreviewPath { get; init; }
        public string? Author { get; init; }
        public string? Description { get; init; }
    }
}
