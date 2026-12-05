using System;
using System.Threading.Tasks;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Live preview while editing: one texture and one material, repainted in place; only one job at a time,
    /// and only the latest edit counts.</summary>
    internal static partial class Painter
    {
        static Texture2D previewTex, previewEmis;
        static Material previewMat;
        static Task<Painted> previewJob;
        static Design previewNext;
        static Action<Material> previewDone;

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
            if (previewJob == null || !previewJob.IsCompleted) return;
            var job = previewJob; previewJob = null;
            if (job.IsFaulted) { Plugin.Log.LogError($"[ST] preview failed: {job.Exception?.GetBaseException()}"); return; }
            if (previewTex == null)
            {
                previewTex = NewTex(Size, "SuitTailor_preview");
                previewEmis = NewTex(EmisSize, "SuitTailor_preview_glow");
                previewMat = new Material(template) { name = "SuitTailor preview" };
                SetAlbedo(previewMat, previewTex);
            }
            var res = job.Result;
            Upload(previewTex, res.Albedo, Size, false);
            if (res.Emis != null) { Upload(previewEmis, res.Emis, EmisSize, false); SetGlow(previewMat, previewEmis); }
            else SetGlow(previewMat, null);
            StartCycling(previewEmis, res.Emis, res.Emis != null ? res.Rainbow : null);
            try { previewDone?.Invoke(previewMat); } catch (Exception ex) { Plugin.Log.LogError($"[ST] {ex}"); }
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
