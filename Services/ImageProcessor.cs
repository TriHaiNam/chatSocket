using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SocketWebServer
{
    public static class ImageProcessor
    {
        // Center-crop to targetAspect (e.g., 16:9) then resize to target size
        public static bool ProcessTo16x9(string sourcePath, string destPath, int targetWidth = 1600, int targetHeight = 900)
        {
            try
            {
                using var src = new Bitmap(sourcePath);
                double srcW = src.Width;
                double srcH = src.Height;
                double targetAspect = (double)targetWidth / targetHeight; // 16:9 ~ 1.777...
                double srcAspect = srcW / srcH;

                Rectangle crop;
                if (srcAspect > targetAspect)
                {
                    // source too wide -> crop width
                    int newW = (int)(srcH * targetAspect);
                    int x = (int)((srcW - newW) / 2.0);
                    crop = new Rectangle(x, 0, newW, (int)srcH);
                }
                else
                {
                    // source too tall -> crop height
                    int newH = (int)(srcW / targetAspect);
                    int y = (int)((srcH - newH) / 2.0);
                    crop = new Rectangle(0, y, (int)srcW, newH);
                }

                using var cropped = new Bitmap(crop.Width, crop.Height);
                using (var g = Graphics.FromImage(cropped))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.DrawImage(src, new Rectangle(0, 0, cropped.Width, cropped.Height), crop, GraphicsUnit.Pixel);
                }

                using var dest = new Bitmap(targetWidth, targetHeight);
                using (var g = Graphics.FromImage(dest))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.DrawImage(cropped, new Rectangle(0, 0, targetWidth, targetHeight), new Rectangle(0, 0, cropped.Width, cropped.Height), GraphicsUnit.Pixel);
                }

                var codec = GetJpegCodec();
                if (codec != null)
                {
                    var ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(Encoder.Quality, 85L);
                    dest.Save(destPath, codec, ep);
                }
                else
                {
                    dest.Save(destPath, ImageFormat.Jpeg);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static ImageCodecInfo? GetJpegCodec()
        {
            foreach (var c in ImageCodecInfo.GetImageEncoders())
            {
                if (c.MimeType == "image/jpeg") return c;
            }
            return null;
        }
    }
}
