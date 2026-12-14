using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// Growable vertex array reused every frame, backed by a 4-slot ring of DynamicVertexBuffers using Discard
/// orphaning (MonoGame Native DesktopGL4 only exposes a bool discard flag; NoOverwrite falls back to synchronous
/// glBufferSubData, which stalls on Windows NVIDIA OpenGL drivers).
sealed class Verts<T> : IDisposable where T : struct, IVertexType
{
    const int Chunk = 60000;
    const int RingCount = 4;
    public T[] A = new T[1024];
    public int N;
    readonly DynamicVertexBuffer?[] vbs = new DynamicVertexBuffer?[RingCount];
    int ringIdx;

    public void Reserve(int extra)
    {
        int need = N + extra;
        if (need <= A.Length) return;
        int cap = A.Length;
        while (cap < need) cap *= 2;
        Array.Resize(ref A, cap);
    }

    public void Add(T v)
    {
        if (N == A.Length) Array.Resize(ref A, N * 2);
        A[N++] = v;
    }

    public void Draw(GraphicsDevice gd, PrimitiveType type, int primitiveCount)
    {
        if (primitiveCount <= 0) return;
        int stride = type == PrimitiveType.LineList ? 2 : 3;
        int count = primitiveCount * stride;
        int slot = ringIdx++ % RingCount;
        var vb = vbs[slot];
        if (vb == null || vb.IsDisposed || vb.VertexCount < count)
        {
            vb?.Dispose();
            int cap = 4096;
            while (cap < count) cap *= 2;
            vbs[slot] = vb = new DynamicVertexBuffer(gd, typeof(T), cap, BufferUsage.WriteOnly);
        }
        vb.SetData(A, 0, count, SetDataOptions.Discard);
        gd.SetVertexBuffer(vb);
        for (int s = 0; s < primitiveCount; s += Chunk)
            gd.DrawPrimitives(type, s * stride, Math.Min(Chunk, primitiveCount - s));
    }

    public void Dispose()
    {
        for (int i = 0; i < RingCount; i++) { vbs[i]?.Dispose(); vbs[i] = null; }
        ringIdx = 0;
    }
}
