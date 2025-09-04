using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace VALHUB
{
    public static class CrosshairCreator
    {
        public static void CreateCrosshairImage(string filePath)
        {
            const int size = 200;
            const int centerX = size / 2;
            const int centerY = size / 2;
            const int crosshairLength = 40;
            const int crosshairThickness = 4;
            const int gap = 8;

            using (var bitmap = new Bitmap(size, size))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);

                // Create crosshair color (bright green for visibility)
                Color crosshairColor = Color.FromArgb(255, 0, 255, 0);
                using (var brush = new SolidBrush(crosshairColor))
                {
                    // Top line
                    graphics.FillRectangle(brush, 
                        centerX - crosshairThickness/2, 
                        centerY - gap - crosshairLength, 
                        crosshairThickness, 
                        crosshairLength);

                    // Bottom line
                    graphics.FillRectangle(brush, 
                        centerX - crosshairThickness/2, 
                        centerY + gap, 
                        crosshairThickness, 
                        crosshairLength);

                    // Left line
                    graphics.FillRectangle(brush, 
                        centerX - gap - crosshairLength, 
                        centerY - crosshairThickness/2, 
                        crosshairLength, 
                        crosshairThickness);

                    // Right line
                    graphics.FillRectangle(brush, 
                        centerX + gap, 
                        centerY - crosshairThickness/2, 
                        crosshairLength, 
                        crosshairThickness);

                    // Center dot
                    graphics.FillEllipse(brush, 
                        centerX - 2, 
                        centerY - 2, 
                        4, 
                        4);
                }

                bitmap.Save(filePath, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
