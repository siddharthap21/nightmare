using System;
using System.Runtime.InteropServices;

namespace Nightmare
{
    /// <summary>
    /// Dims every monitor by applying a colour matrix in the Windows compositor
    /// (Magnification API), so notifications, menus and the cursor dim too.
    /// </summary>
    public sealed class ScreenDimmer : IDisposable
    {
        private static ScreenDimmer _active;
        private bool _ready;

        public ScreenDimmer()
        {
            _ready = MagInitialize();
            _active = this;
        }

        /// <summary>
        /// Applies a dim level from 0 (normal) to 95 (darkest). Returns false if Windows refused it.
        /// </summary>
        public bool SetDim(double percent)
        {
            if (!_ready) return false;

            float level = (float)(1.0 - Math.Max(0, Math.Min(95, percent)) / 100.0);
            var effect = new ColorEffect { Matrix = new float[25] };
            effect.Matrix[0] = effect.Matrix[6] = effect.Matrix[12] = level; // R, G, B
            effect.Matrix[18] = effect.Matrix[24] = 1f;                      // alpha, constant
            return MagSetFullscreenColorEffect(ref effect);
        }

        public void Dispose()
        {
            if (!_ready) return;
            SetDim(0);
            MagUninitialize();
            _ready = false;
            _active = null;
        }

        /// <summary>
        /// Restores normal brightness from any exit path.
        /// </summary>
        public static void RestoreActive()
        {
            var dimmer = _active;
            if (dimmer != null) dimmer.Dispose();
        }

        // 5x5 matrix, row by row.
        [StructLayout(LayoutKind.Sequential)]
        private struct ColorEffect
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 25)]
            public float[] Matrix;
        }

        [DllImport("Magnification.dll")]
        private static extern bool MagInitialize();

        [DllImport("Magnification.dll")]
        private static extern bool MagUninitialize();

        [DllImport("Magnification.dll")]
        private static extern bool MagSetFullscreenColorEffect(ref ColorEffect effect);
    }
}
