using System;
using System.Threading.Tasks;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Live preview while editing: one texture and one material, repainted in place; only one job at a time,
    /// and only the latest edit counts. Repainting in place needs the textures' pixels in system memory too (7 MB);
    /// once the editing stops for a moment that copy is let go, and the next edit makes new textures.</summary>
    internal static partial class Painter
    {
        const float PreviewIdleSeconds = 5f;

        static Texture2D previewTex, previewEmis;
        static Material previewMat;
        static Task<Painted> previewJob;
        static Design previewNext;
        static Action<Material> previewDone;
        static float previewPainted;

        public static void Preview(Design d, Action<Material> done)
        {
            if (!Ready || d == null) return;
            previewNext = d.Clone();
            previewDone = done;
        }

        static void PumpPreview()
        {
            if (previewJob == null && previewNext != null)
            {
                var d = previewNext; previewNext = null;
                previewJob = Task.Run(() => Paint(d));
            }
            if (previewJob == null) { RestPreview(); return; }
            if (!previewJob.IsCompleted) return;
            var job = previewJob; previewJob = null;
            if (job.IsFaulted) { Plugin.Log.LogError($"[ST] preview failed: {job.Exception?.GetBaseException()}"); return; }
            if (previewMat == null) previewMat = new Material(template) { name = "SuitTailor preview" };
            if (previewTex == null || !previewTex.isReadable)
            {
                if (previewTex != null) UnityEngine.Object.Destroy(previewTex);
                previewTex = NewTex(Size, TextureName + "preview", keep: true);
                SetAlbedo(previewMat, previewTex);
            }
            if (previewEmis == null || !previewEmis.isReadable)
            {
                if (previewEmis != null) UnityEngine.Object.Destroy(previewEmis);
                previewEmis = NewTex(EmisSize, TextureName + "preview_glow", keep: true);
            }
            var res = job.Result;
            Upload(previewTex, res.Albedo, keep: true);
            if (res.Emis != null) { Upload(previewEmis, res.Emis, keep: true); SetGlow(previewMat, previewEmis); }
            else SetGlow(previewMat, null);
            StartCycling(previewEmis, res.Emis, res.Emis != null ? res.Rainbow : null);
            previewPainted = Time.realtimeSinceStartup;
            try { previewDone?.Invoke(previewMat); } catch (Exception ex) { Plugin.Log.LogError($"[ST] {ex}"); }
        }

        /// <summary>No edit for a while: the preview keeps showing, but its pixels in system memory are let go (a
        /// rainbow glow keeps its own: it is still being recoloured).</summary>
        static void RestPreview()
        {
            if (previewTex == null || !previewTex.isReadable || Time.realtimeSinceStartup - previewPainted < PreviewIdleSeconds) return;
            previewTex.Apply(false, true);
            if (previewEmis != null && previewEmis.isReadable && !cycling.Exists(c => c.Tex == previewEmis)) previewEmis.Apply(false, true);
        }

        /// <summary>Destroys the preview's material and textures (they're made again from the new template).</summary>
        static void DropPreview()
        {
            if (previewMat != null) { UnityEngine.Object.Destroy(previewMat); previewMat = null; }
            if (previewTex != null) { UnityEngine.Object.Destroy(previewTex); previewTex = null; }
            if (previewEmis != null) { UnityEngine.Object.Destroy(previewEmis); previewEmis = null; }
        }
    }
}
