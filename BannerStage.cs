using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Ironfield;

/// The workshop's living standard (docs/pre-demo/BANNERS.md BN4): the whole thing as the field draws it, pole and all, into a texture. A
/// screen asks for it with `Want` while it draws; the host renders it before the next frame's sprites.
static class BannerStage
{
    static Heraldry? want;
    static int w, h;
    static Puppet3D? puppet;
    static readonly Verts<VertexPNCT> verts = new();
    static RenderTarget2D? rt, col, nd;
    public static Texture2D? Texture => rt;

    public static Texture2D? Want(Heraldry arms, int width, int height)
    {
        (want, w, h) = (arms, Math.Max(16, width), Math.Max(16, height));
        return rt is { IsDisposed: false } && rt.Width == w && rt.Height == h ? rt : null;
    }

    public static void Render(GraphicsDevice gd, Shading? shading, MeshKit3D? kit)
    {
        if (want is not { } arms) return;
        want = null;
        if (shading == null || kit == null) return;
        puppet ??= new Puppet3D(kit, verts);
        int px = Math.Max(1, h / 240), lw = Math.Max(8, w / px), lh = Math.Max(8, h / px);
        if (rt == null || rt.Width != w || rt.Height != h)
        {
            rt?.Dispose(); col?.Dispose(); nd?.Dispose();
            rt = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.Depth24);
            col = new RenderTarget2D(gd, lw, lh, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            nd = new RenderTarget2D(gd, lw, lh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        var d = BannerDesign.From(arms);
        var cloth = BannerParts.Cloth(d.Cloth);
        float cx = cloth.Bar ? 0 : cloth.Wide * 0.42f, reach = MathF.Max(cloth.Wide + 0.9f, 3.6f * w / h) / 2;
        float dist = MathF.Max(reach * h / w, 1.75f) / MathF.Tan(0.2f);
        Vector3 target = new(cx, 3.72f, 0), eye = target + new Vector3(dist * 0.22f, -0.25f, dist);
        var view = Matrix.CreateLookAt(eye, target, Vector3.Up);
        var proj = Matrix.CreatePerspectiveFieldOfView(0.4f, lw / (float)lh, 0.1f, 100);
        var keep = gd.GetRenderTargets();
        float now = Ui.Instant ? 2.2f : Ui.Now;
        verts.N = 0;
        puppet.BeginCamera(Matrix.CreateLookAt(new Vector3(cx, 2, 10), new Vector3(cx, 2, 0), Vector3.Up));
        Sky.Set(new Weather(12.5f, 0, 0));
        puppet.Banner(Vector2.Zero, 0, arms, now * 2.2f, 0.35f + 0.2f * MathF.Sin(now * 0.7f));
        gd.SetRenderTarget(nd); gd.Clear(Color.Transparent);
        gd.SetRenderTarget(col); gd.Clear(Color.Transparent);
        gd.SetRenderTargets(col, nd);
        gd.BlendState = BlendState.Opaque;
        gd.DepthStencilState = DepthStencilState.Default;
        gd.RasterizerState = RasterizerState.CullNone;
        shading.Setup(shading.Unit3D, view * proj, eye, now, false, 0.45f);
        shading.Unit3D.Parameters["SunDir"].SetValue(-Vector3.Normalize(new Vector3(-0.4f, 0.5f, 0.8f)));
        shading.Unit3D.Parameters["View"].SetValue(view);
        shading.Unit3D.CurrentTechnique = shading.Unit3D.Techniques["Unit3D"];
        shading.Unit3D.CurrentTechnique.Passes[0].Apply();
        verts.Draw(gd, PrimitiveType.TriangleList, verts.N / 3);
        shading.PixelPostTo(rt, col!, nd!, px, Vector3.One, outlineCfg: new Vector4(0.95f, 0.85f, 0.90f, 1f));
        gd.SetRenderTargets(keep);
    }
}

/// The system clipboard, by SDL (the workshop's share codes).
static class Clipboard
{
    static readonly IntPtr lib = Load();
    static IntPtr Load()
    {
        // DesktopGL4 builds SDL into mgruntime; the other names are the system's own SDL.
        foreach (var n in new[] { "mgruntime", "SDL2","libSDL2-2.0.so.0", "libSDL2-2.0.0.dylib", "SDL2.dll" })
            if (System.Runtime.InteropServices.NativeLibrary.TryLoad(n, typeof(Game).Assembly, null, out var p)) return p;
        return IntPtr.Zero;
    }
    internal static T? Fn<T>(string name) where T : Delegate => lib != IntPtr.Zero && System.Runtime.InteropServices.NativeLibrary.TryGetExport(lib, name, out var p)
        ? System.Runtime.InteropServices.Marshal.GetDelegateForFunctionPointer<T>(p) : null;
    delegate int SetText(byte[] utf8);
    delegate IntPtr GetText();
    delegate void FreeText(IntPtr p);

    public static bool Set(string s)
    {
        if (Fn<SetText>("SDL_SetClipboardText") is { } fn) return fn(System.Text.Encoding.UTF8.GetBytes(s + "\0")) == 0;
        return OperatingSystem.IsWindows() && WinSet(s);
    }

    public static string Get()
    {
        if (Fn<GetText>("SDL_GetClipboardText") is { } fn)
        {
            var p = fn();
            if (p == IntPtr.Zero) return "";
            string s = System.Runtime.InteropServices.Marshal.PtrToStringUTF8(p) ?? "";
            Fn<FreeText>("SDL_free")?.Invoke(p);
            return s;
        }
        return OperatingSystem.IsWindows() ? WinGet() : "";
    }

    const uint CF_UNICODETEXT = 13, GMEM_MOVEABLE = 2;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool CloseClipboard();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool EmptyClipboard();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint fmt);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint fmt, IntPtr mem);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr mem);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr mem);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr mem);

    static bool WinSet(string s)
    {
        if (!OpenClipboard(IntPtr.Zero)) return false;
        try
        {
            EmptyClipboard();
            var chars = (s + "\0").ToCharArray();
            var h = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)(chars.Length * 2));
            if (h == IntPtr.Zero) return false;
            var ptr = GlobalLock(h);
            if (ptr == IntPtr.Zero) { GlobalFree(h); return false; }
            System.Runtime.InteropServices.Marshal.Copy(chars, 0, ptr, chars.Length);
            GlobalUnlock(h);
            if (SetClipboardData(CF_UNICODETEXT, h) == IntPtr.Zero) { GlobalFree(h); return false; }
            return true;
        }
        finally { CloseClipboard(); }
    }

    static string WinGet()
    {
        if (!OpenClipboard(IntPtr.Zero)) return "";
        try
        {
            var h = GetClipboardData(CF_UNICODETEXT);
            if (h == IntPtr.Zero) return "";
            var ptr = GlobalLock(h);
            if (ptr == IntPtr.Zero) return "";
            try { return System.Runtime.InteropServices.Marshal.PtrToStringUni(ptr) ?? ""; }
            finally { GlobalUnlock(h); }
        }
        finally { CloseClipboard(); }
    }
}
