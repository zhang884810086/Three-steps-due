# Draws the UI atlases described in StreamingAssets/Config/ui-sprites-mapping.json.
# Sprites are white shapes. Interface code tints them, so a theme change does not repaint the files.
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class UiAtlasPainter
{
    public static void Write(string dir)
    {
        var buttons = New(512, 128);
        Plate(buttons, 0, 0, 44, 44, 8, 12, 1f);
        Plate(buttons, 50, 0, 44, 44, 8, 12, 1.08f);
        Plate(buttons, 100, 0, 44, 44, 8, 12, 0.78f);
        Plate(buttons, 150, 0, 44, 44, 8, 12, 0.5f);
        Save(buttons, System.IO.Path.Combine(dir, "buttons.png"));

        var panels = New(512, 512);
        Plate(panels, 0, 0, 256, 256, 22, 32, 1f);
        Plate(panels, 260, 0, 128, 128, 14, 20, 1f);
        Plate(panels, 390, 0, 64, 64, 8, 14, 1f);
        Save(panels, System.IO.Path.Combine(dir, "panels.png"));

        var icons = New(512, 128);
        Icon(icons, 0, 0, Arrow);
        Icon(icons, 36, 0, delegate(float x, float y) { return Arrow(x, -y); });
        Icon(icons, 72, 0, delegate(float x, float y) { return Arrow(-y, x); });
        Icon(icons, 108, 0, delegate(float x, float y) { return Arrow(y, -x); });
        Icon(icons, 144, 0, Heart);
        Icon(icons, 180, 0, Star);
        Icon(icons, 216, 0, Gear);
        Icon(icons, 252, 0, Cross);
        Save(icons, System.IO.Path.Combine(dir, "icons.png"));

        var elements = New(512, 256);
        Plate(elements, 0, 0, 200, 4, 2, 2, 0.72f);
        Disc(elements, 0, 8, 24, 0.95f);
        Plate(elements, 0, 36, 200, 16, 8, 8, 1f);
        Plate(elements, 0, 56, 200, 1, 0, 0, 0.85f);
        Save(elements, System.IO.Path.Combine(dir, "elements.png"));
    }

    static Bitmap New(int w, int h)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) g.Clear(Color.Transparent);
        return bmp;
    }

    static void Save(Bitmap bmp, string path)
    {
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    static void Plate(Bitmap bmp, int ox, int oy, int w, int h, float radius, int border, float shade)
    {
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        var bytes = new byte[stride * bmp.Height];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float sdf = Sdf(x + .5f, y + .5f, w, h, radius);
                float cover = Clamp(.5f - sdf, 0, 1);
                if (cover <= 0) continue;
                bool midX = x >= border && x < w - border;
                bool midY = y >= border && y < h - border;
                float light = 1f;
                if (!(midX && midY) && border > 0)
                {
                    float dx = Math.Min(x + .5f, w - (x + .5f));
                    float dy = Math.Min(y + .5f, h - (y + .5f));
                    float tx = Clamp(dx / border, 0, 1);
                    float ty = Clamp(dy / border, 0, 1);
                    if (midX) light = y < border ? Lerp(1.16f, 1f, ty) : Lerp(.76f, 1f, ty);
                    else if (midY) light = Lerp(.9f, 1f, tx);
                    else light = y < h * .5f ? Lerp(1.12f, 1f, Math.Min(tx, ty)) : Lerp(.78f, 1f, Math.Min(tx, ty));
                }
                if (radius > 0 && sdf > -1.7f) light *= .62f;
                int v = (int)Clamp(255f * shade * light, 0, 255);
                Put(bytes, stride, ox + x, oy + y, (int)(cover * 255), v, v, v);
            }
        }
        Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        bmp.UnlockBits(data);
    }

    static void Disc(Bitmap bmp, int ox, int oy, int size, float shade)
    {
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        var bytes = new byte[stride * bmp.Height];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        float c = size * .5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = (float)Math.Sqrt((x + .5f - c) * (x + .5f - c) + (y + .5f - c) * (y + .5f - c)) - (c - 1.2f);
                float cover = Clamp(.5f - d, 0, 1);
                if (cover <= 0) continue;
                float light = y < c ? 1.12f : .86f;
                if (d > -1.5f) light *= .7f;
                int v = (int)Clamp(255f * shade * light, 0, 255);
                Put(bytes, stride, ox + x, oy + y, (int)(cover * 255), v, v, v);
            }
        Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        bmp.UnlockBits(data);
    }

    static void Icon(Bitmap bmp, int ox, int oy, Func<float, float, float> sdf)
    {
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        var bytes = new byte[stride * bmp.Height];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float nx = ((x + .5f) / 32f - .5f) * 2f;
                float ny = (.5f - (y + .5f) / 32f) * 2f;
                float cover = Clamp(.5f - sdf(nx, ny) * 16f, 0, 1);
                if (cover <= 0) continue;
                Put(bytes, stride, ox + x, oy + y, (int)(cover * 255), 255, 255, 255);
            }
        Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        bmp.UnlockBits(data);
    }

    static float Arrow(float x, float y)
    {
        float head = Math.Max(Math.Max(y - .78f, .02f - y), Math.Abs(x) - .92f * (.78f - y));
        float stem = Math.Max(Math.Abs(x) - .15f, Math.Max(-.78f - y, y - .08f));
        return Math.Min(head, stem);
    }

    static float Heart(float x, float y)
    {
        float left = (float)Math.Sqrt((x + .4f) * (x + .4f) + (y - .24f) * (y - .24f)) - .48f;
        float right = (float)Math.Sqrt((x - .4f) * (x - .4f) + (y - .24f) * (y - .24f)) - .48f;
        float tri = Math.Max(Math.Max(y - .22f, -.92f - y), Math.Abs(x) - .9f * (y + .92f) / 1.14f);
        return Math.Min(left, Math.Min(right, tri));
    }

    static float Star(float x, float y)
    {
        double ang = Math.Atan2(y, x) + Math.PI / 2;
        if (ang < 0) ang += Math.PI * 2;
        double local = ang % (Math.PI * 2 / 5);
        double half = Math.PI / 5;
        if (local > half) local = half * 2 - local;
        double limit = .92 - .5 * (local / half);
        double r = Math.Sqrt(x * x + y * y);
        return (float)(r - limit);
    }

    static float Gear(float x, float y)
    {
        double r = Math.Sqrt(x * x + y * y);
        double ang = Math.Atan2(y, x);
        double tooth = .78 + .16 * Math.Max(0, Math.Cos(ang * 8));
        float outer = (float)(r - tooth);
        float hole = (float)(.28 - r);
        return Math.Max(outer, hole);
    }

    static float Cross(float x, float y)
    {
        float a = Segment(x, y, -.55f, -.55f, .55f, .55f) - .13f;
        float b = Segment(x, y, -.55f, .55f, .55f, -.55f) - .13f;
        return Math.Min(a, b);
    }

    static float Segment(float x, float y, float ax, float ay, float bx, float by)
    {
        float vx = bx - ax, vy = by - ay;
        float t = Clamp(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy), 0, 1);
        float dx = x - (ax + vx * t), dy = y - (ay + vy * t);
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    static float Sdf(float x, float y, float w, float h, float rad)
    {
        if (rad <= 0) return -Math.Min(Math.Min(x, w - x), Math.Min(y, h - y));
        float px = x - w * .5f, py = y - h * .5f;
        float qx = Math.Abs(px) - (w * .5f - rad);
        float qy = Math.Abs(py) - (h * .5f - rad);
        float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
        return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - rad;
    }

    static void Put(byte[] bytes, int stride, int x, int y, int a, int r, int g, int b)
    {
        int i = y * stride + x * 4;
        bytes[i] = (byte)b;
        bytes[i + 1] = (byte)g;
        bytes[i + 2] = (byte)r;
        bytes[i + 3] = (byte)a;
    }

    static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
    static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
}
'@

$root = Join-Path $PSScriptRoot "..\..\Unity\Assets\SanBuQi\Art\Resources\UI\Sprites"
New-Item -ItemType Directory -Force -Path $root | Out-Null
[UiAtlasPainter]::Write($root)

function Assert-Pixel($path, $x, $y, $opaque) {
    $bmp = New-Object System.Drawing.Bitmap $path
    $c = $bmp.GetPixel($x, $y)
    $bmp.Dispose()
    $on = $c.A -gt 200
    if ($on -ne $opaque) { throw "$path pixel $x,$y alpha $($c.A), expected opaque=$opaque" }
}

Assert-Pixel (Join-Path $root "buttons.png") 22 22 $true
Assert-Pixel (Join-Path $root "buttons.png") 0 43 $false
Assert-Pixel (Join-Path $root "buttons.png") 500 10 $false
Assert-Pixel (Join-Path $root "panels.png") 128 128 $true
Assert-Pixel (Join-Path $root "panels.png") 0 0 $false
Assert-Pixel (Join-Path $root "icons.png") 16 20 $true
Assert-Pixel (Join-Path $root "icons.png") 400 10 $false
Assert-Pixel (Join-Path $root "elements.png") 12 20 $true
Assert-Pixel (Join-Path $root "elements.png") 100 56 $true
Get-ChildItem $root -Filter *.png | ForEach-Object { "{0} {1}" -f $_.Name, $_.Length }
