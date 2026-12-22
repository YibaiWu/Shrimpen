using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// A small immutable cutout of the original paper. The alpha channel holds
// fractional photo coverage. Replacing the scene never resamples the last scene.
internal sealed class PhotoMatte {
    readonly Rectangle patch;
    readonly byte[] paper;
    readonly float zoom;
    const PixelFormat format=PixelFormat.Format32bppPArgb;
    public PhotoMatte(Bitmap page,float scale){
        zoom=scale;
        patch=Rectangle.FromLTRB((int)(38*scale),(int)(83*scale),(int)Math.Ceiling(353*scale),(int)Math.Ceiling(312*scale));
        int w=patch.Width,h=patch.Height;
        paper=new byte[w*h*4];
        var src=page.LockBits(patch,ImageLockMode.ReadOnly,format);
        try{
            for(int row=0;row<h;row++)Marshal.Copy(IntPtr.Add(src.Scan0,row*src.Stride),paper,row*w*4,w*4);
        }finally{page.UnlockBits(src);}
        using(var path=new GraphicsPath())
        using(var tr=new Matrix(scale,0,0,scale,-patch.Left,-patch.Top)){
            // Slightly rounded print corners, following the roll of the page.
            path.StartFigure();
            path.AddBezier(40.15f,104.5f,40.02f,102.03f,40.85f,101.04f,43.34f,100.92f);
            path.AddLine(43.34f,100.92f,148.8f,95.4f);
            // The photograph goes under the decorative strip and the little flower.
            path.AddLine(148.8f,95.4f,148.17f,101.25f);
            path.AddLine(148.17f,101.25f,251.4f,93.72f);
            path.AddLine(251.4f,93.72f,251.7f,90.02f);
            path.AddLine(251.7f,90.02f,338.25f,85.15f);
            path.AddBezier(338.25f,85.15f,341.06f,85.01f,342.15f,85.89f,342.26f,88.69f);
            path.AddLine(342.26f,88.69f,350.92f,296.05f);
            path.AddBezier(350.92f,296.05f,351.04f,298.68f,350.05f,299.62f,347.49f,299.71f);
            path.AddLine(347.49f,299.71f,83.65f,309.31f);
            path.AddBezier(83.65f,309.31f,84.68f,306.53f,84.59f,304.91f,82.7f,302.63f);
            path.AddBezier(82.7f,302.63f,82.18f,297.23f,74.9f,291.67f,68.26f,299.78f);
            path.AddBezier(68.26f,299.78f,73.47f,294.25f,75.58f,288.81f,69.82f,284.23f);
            path.AddBezier(69.82f,284.23f,65.22f,280.65f,64.68f,284.41f,62.28f,282.55f);
            path.AddBezier(62.28f,282.55f,57.16f,279.63f,53.15f,286.97f,54.98f,292.88f);
            path.AddBezier(54.98f,292.88f,52.45f,290.27f,50.22f,288.82f,47.13f,288.82f);
            path.CloseFigure();
            // Tiny sliver of the photograph between the stem and the paper.
            path.StartFigure();
            path.AddLine(48.95f,305.07f,53.72f,309.62f);
            path.AddLine(53.72f,309.62f,49.42f,309.76f);
            path.CloseFigure();
            path.Flatten(tr,.045f);
            Raster(path.PathPoints,path.PathTypes,w,h);
        }
    }
    // Exact horizontal coverage on 16 subpixel scanlines per row. Only run
    // when the panel opens or changes DPI, never on the animation timer.
    void Raster(PointF[] points,byte[] types,int w,int h){
        const int samples=16;
        float[] spans=new float[points.Length],coverage=new float[w];
        for(int y=0;y<h;y++){
            Array.Clear(coverage,0,w);
            for(int k=0;k<samples;k++){
                float line=y+(k+.5f)/samples;
                int count=0,from=0;
                for(int i=0;i<points.Length;i++){
                    if((types[i]&7)==0)from=i;
                    PointF a=points[i],b=points[(types[i]&128)!=0?from:i+1];
                    if((a.Y>line)==(b.Y>line))continue;
                    spans[count++]=a.X+(b.X-a.X)*(line-a.Y)/(b.Y-a.Y);
                }
                Array.Sort(spans,0,count);
                for(int j=1;j<count;j+=2){
                    float l=Math.Max(0,spans[j-1]),r=Math.Min(w,spans[j]);
                    for(int x=(int)l;x<r;x++)coverage[x]+=Math.Min(x+1,r)-Math.Max(x,l);
                }
            }
            for(int x=0;x<w;x++)paper[(y*w+x)*4+3]=(byte)Math.Min(255,(int)(coverage[x]*(255f/samples)+.5f));
        }
    }
    public unsafe void Paste(Bitmap page,Bitmap sheet,RectangleF tile){
        int w=patch.Width,h=patch.Height;
        using(var photo=new Bitmap(w,h,format)){
            using(var dc=Graphics.FromImage(photo)){
                dc.InterpolationMode=InterpolationMode.HighQualityBicubic;
                dc.PixelOffsetMode=PixelOffsetMode.Half;
                dc.TranslateTransform(-patch.Left,-patch.Top);
                dc.ScaleTransform(zoom,zoom);
                dc.DrawImage(sheet,new[]{new PointF(36,99),new PointF(346,81),new PointF(44,323)},tile,GraphicsUnit.Pixel);
            }
            var src=photo.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,format);
            try{
                var dst=page.LockBits(patch,ImageLockMode.WriteOnly,format);
                try{
                    fixed(byte* basePtr=paper)for(int y=0;y<h;y++){
                        byte* d=(byte*)dst.Scan0+y*dst.Stride;
                        byte* s=(byte*)src.Scan0+y*src.Stride;
                        byte* bg=basePtr+y*w*4;
                        for(int x=0;x<w;x++,d+=4,s+=4,bg+=4){
                            int a=bg[3];
                            if(a==255){*(uint*)d=*(uint*)s;continue;}
                            for(int c=0;c<3;c++)d[c]=(byte)((s[c]*a+bg[c]*(255-a)+127)/255);
                            d[3]=255;
                        }
                    }
                }finally{page.UnlockBits(dst);}
            }finally{photo.UnlockBits(src);}
        }
    }
}
