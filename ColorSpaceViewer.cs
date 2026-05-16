using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Multimedia_Project
{
    public class ColorSpaceViewer : Form
    {
        private Bitmap sourceImage;
        private string colorSystem;
        private Panel canvas;
        private Panel infoPanel;
        private Label lblSelectedColor;
        private float rotX = 30f, rotY = -45f;
        private Point lastMouse;
        private bool dragging = false;
        private float zoom = 1.0f;
        private List<(float x, float y, float z, Color c, PointF projected)> points = new List<(float, float, float, Color, PointF)>();
        private Color? selectedColor = null;
        private readonly string[][] channelNames =
        {
            new[]{"R","G","B"}, new[]{"C","M","Y"}, new[]{"H","S","V"},
            new[]{"Y","Cb","Cr"}, new[]{"L","A","B"}, new[]{"Y","U","V"}
        };
        private readonly string[] systemOrder =
            {"RGB","CMY","HSV","YCbCr","LAB","YUV"};

        public ColorSpaceViewer(Bitmap image, string system)
        {
            sourceImage = image;
            colorSystem = system;
            Init();
        }

        private void Init()
        {
            Text = $"الفضاء اللوني — {colorSystem}";
            Size = new Size(750, 650);
            BackColor = Color.FromArgb(15, 15, 30);
            StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(new Label
            {
                Text = $"التحول من النظام RGB إلى {colorSystem} — تحويل اللون في الفضاء",
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(233, 69, 96),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(10, 22, 40)
            });
            canvas = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(10, 10, 25) };
            canvas.Paint += (s, e) => Draw(e.Graphics);
            canvas.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { dragging = true; lastMouse = e.Location; } };
            canvas.MouseUp += (s, e) => dragging = false;
            canvas.MouseMove += (s, e) =>
            {
                if (!dragging) return;
                rotY += (e.X - lastMouse.X) * 0.5f;
                rotX += (e.Y - lastMouse.Y) * 0.5f;
                lastMouse = e.Location;
                canvas.Invalidate();
            };
            canvas.MouseClick += Canvas_MouseClick;
            canvas.MouseWheel += (s, e) =>
            {
                zoom = Math.Max(0.3f, Math.Min(3f, zoom + (e.Delta > 0 ? .1f : -.1f)));
                canvas.Invalidate();
            };
            Controls.Add(canvas);
            infoPanel = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.FromArgb(10, 22, 40) };
            lblSelectedColor = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(192, 223, 240),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Text = "انقر على أي نقطة لعرض قيمها",
                TextAlign = ContentAlignment.MiddleCenter
            };
            infoPanel.Controls.Add(lblSelectedColor);
            Controls.Add(infoPanel);
        }

        private void Canvas_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            float minDist = 10f;
            Color? foundColor = null;

            foreach (var pt in points)
            {
                float dx = e.X - pt.projected.X;
                float dy = e.Y - pt.projected.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist < minDist)
                {
                    minDist = dist;
                    foundColor = pt.c;
                }
            }

            if (foundColor.HasValue)
            {
                selectedColor = foundColor.Value;
                float[] v = ToSystem(foundColor.Value);
                int idx = Array.IndexOf(systemOrder, colorSystem);
                string[] names = idx >= 0 ? channelNames[idx] : new[] { "X", "Y", "Z" };
                lblSelectedColor.Text = $"{names[0]}({v[0]:F0}), {names[1]}({v[1]:F0}), {names[2]}({v[2]:F0})";
                canvas.Invalidate();
            }
        }

        private void Draw(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            points.Clear();
            var pts = Sample(30);
            bool is3D = colorSystem == "RGB" || colorSystem == "CMY" || colorSystem == "HSV";
            if (is3D)
            {
                float sc = 170f * zoom;
                int cx = canvas.Width / 2 - (int)(sc * 0.25f);
                int cy = canvas.Height / 2 + (int)(sc * 0.25f);
                float rx = rotX * (float)Math.PI / 180f;
                float ry = rotY * (float)Math.PI / 180f;
                Draw3D(g, cx, cy, sc, rx, ry, pts);
            }
            else
            {
                Draw2D(g, pts);
            }
        }

        private void Draw3D(Graphics g, int cx, int cy, float sc, float rx, float ry, (float x, float y, float z, Color c)[] pts)
        {
            DrawWireframe(g, cx, cy, sc, rx, ry);
            foreach (var pt in pts)
            {
                var (px, py) = Project(pt.x / 255f, pt.y / 255f, pt.z / 255f, cx, cy, sc, rx, ry);
                points.Add((pt.x, pt.y, pt.z, pt.c, new PointF(px, py)));
                bool isSelected = selectedColor.HasValue && pt.c.ToArgb() == selectedColor.Value.ToArgb();
                using (var br = new SolidBrush(Color.FromArgb(isSelected ? 255 : 160, pt.c)))
                    g.FillEllipse(br, px - (isSelected ? 4 : 2), py - (isSelected ? 4 : 2), isSelected ? 8 : 4, isSelected ? 8 : 4);
            }
            DrawAxes(g, cx, cy, sc, rx, ry);
        }
        private void DrawWireframe(Graphics g, int cx, int cy, float sc, float rx, float ry)
        {
            float[,] v =
            {
                {0f,0f,0f},{1f,0f,0f},{1f,1f,0f},{0f,1f,0f},
                {0f,0f,1f},{1f,0f,1f},{1f,1f,1f},{0f,1f,1f}
            };
            int[,] edges = {{0,1},{1,2},{2,3},{3,0},{4,5},{5,6},{6,7},{7,4},
                            {0,4},{1,5},{2,6},{3,7}};
            var p = new PointF[8];
            for (int i = 0; i < 8; i++)
                (p[i].X, p[i].Y) = Project(v[i, 0], v[i, 1], v[i, 2], cx, cy, sc, rx, ry);
            using (var pen = new Pen(Color.FromArgb(40, 100, 160), 1f))
                for (int i = 0; i < edges.GetLength(0); i++)
                    g.DrawLine(pen, p[edges[i, 0]], p[edges[i, 1]]);
        }
        private void DrawAxes(Graphics g, int cx, int cy, float sc, float rx, float ry)
        {
            int idx = Array.IndexOf(systemOrder, colorSystem);
            string[] names = idx >= 0 ? channelNames[idx] : new[] { "X", "Y", "Z" };
            float[][] dirs = { new[] { 1.15f, 0f, 0f }, new[] { 0f, 1.15f, 0f }, new[] { 0f, 0f, 1.15f } };
            Color[] cols = {Color.FromArgb(220,80,80),
                               Color.FromArgb(80,200,80),
                               Color.FromArgb(80,130,220)};
            var (ox, oy) = Project(0f, 0f, 0f, cx, cy, sc, rx, ry);
            using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
            {
                for (int a = 0; a < 3; a++)
                {
                    var (ex, ey) = Project(dirs[a][0], dirs[a][1], dirs[a][2],
                                          cx, cy, sc, rx, ry);
                    using (var pen = new Pen(cols[a], 2f))
                        g.DrawLine(pen, ox, oy, ex, ey);
                    using (var br = new SolidBrush(cols[a]))
                        g.DrawString(names[a], f, br, ex + 4, ey - 10);
                }
            }
        }
        private (float, float) Project(float nx, float ny, float nz, int cx, int cy, float sc, float rx, float ry)
        {
            float mx = nx - 0.5f;
            float my = ny - 0.5f;
            float mz = nz - 0.5f;
            float x1 = mx * (float)Math.Cos(ry) - mz * (float)Math.Sin(ry);
            float z1 = mx * (float)Math.Sin(ry) + mz * (float)Math.Cos(ry);
            float y1 = my * (float)Math.Cos(rx) - z1 * (float)Math.Sin(rx);
            return (cx + x1 * sc, cy - y1 * sc);
        }
        private void Draw2D(Graphics g, (float x, float y, float z, Color c)[] pts)
        {
            int margin = 60;
            int plotSize = Math.Min(canvas.Width, canvas.Height) - margin * 2;
            int originX = margin;
            int originY = canvas.Height - margin;
            using (var ax = new Pen(Color.FromArgb(60, 100, 150), 1f))
            {
                g.DrawLine(ax, originX, originY, originX + plotSize, originY); 
                g.DrawLine(ax, originX, originY, originX, originY - plotSize); 
            }
            int idx = Array.IndexOf(systemOrder, colorSystem);
            string[] names = idx >= 0 ? channelNames[idx] : new[] { "X", "Y", "Z" };
            using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
            using (var br = new SolidBrush(Color.FromArgb(150, 200, 220)))
            {
                g.DrawString(names[1], f, br, originX + plotSize + 4, originY - 8);
                g.DrawString(names[0], f, br, originX - 14, originY - plotSize - 20); 
            }
            foreach (var pt in pts)
            {
                float px2 = originX + (pt.x / 255f) * plotSize;
                float py2 = originY - (pt.y / 255f) * plotSize;
                points.Add((pt.x, pt.y, pt.z, pt.c, new PointF(px2, py2)));
                bool isSelected = selectedColor.HasValue && pt.c.ToArgb() == selectedColor.Value.ToArgb();
                using (var br = new SolidBrush(Color.FromArgb(isSelected ? 255 : 160, pt.c)))
                    g.FillEllipse(br, px2 - (isSelected ? 4 : 2), py2 - (isSelected ? 4 : 2), isSelected ? 8 : 4, isSelected ? 8 : 4);
            }
        }
        private (float, float, float, Color)[] Sample(int step)
        {
            var list = new List<(float, float, float, Color)>();
            for (int y = 0; y < sourceImage.Height; y += step)
                for (int x = 0; x < sourceImage.Width; x += step)
                {
                    Color c = sourceImage.GetPixel(x, y);
                    float[] v = ToSystem(c);
                    list.Add((v[0], v[1], v[2], c));
                }
            return list.ToArray();
        }
        private float[] ToSystem(Color c)
        {
            switch (colorSystem)
            {
                case "CMY": return new float[] { 255 - c.R, 255 - c.G, 255 - c.B };
                case "HSV": return ToHSV(c);
                case "YCbCr": return ToYCbCr(c);
                case "LAB": return ToLAB(c);
                case "YUV": return ToYUV(c);
                default: return new float[] { c.R, c.G, c.B };
            }
        }
        private float[] ToHSV(Color c)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min, h = 0;
            if (d > 0) { if (max == r) h = 60f * (((g - b) / d) % 6); else if (max == g) h = 60f * ((b - r) / d + 2); else h = 60f * ((r - g) / d + 4); if (h < 0) h += 360; }
            return new float[] { h / 360f * 255f, (max == 0 ? 0 : d / max) * 255f, max * 255f };
        }
        private float[] ToYCbCr(Color c)
        {
            float Y = 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;
            float Cb = -0.169f * c.R - 0.331f * c.G + 0.500f * c.B + 128;
            float Cr = 0.500f * c.R - 0.419f * c.G - 0.081f * c.B + 128;
            return new float[] { Y, Cb, Cr };
        }
        private float[] ToYUV(Color c)
        {
            float Y = 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;
            float U = -0.147f * c.R - 0.289f * c.G + 0.436f * c.B + 128;
            float V = 0.615f * c.R - 0.515f * c.G - 0.100f * c.B + 128;
            return new float[] { Y, U, V };
        }
        private float[] ToLAB(Color c)
        {
            float rl = c.R / 255f, gl = c.G / 255f, bl = c.B / 255f;
            rl = rl > 0.04045f ? (float)Math.Pow((rl + 0.055f) / 1.055f, 2.4f) : rl / 12.92f;
            gl = gl > 0.04045f ? (float)Math.Pow((gl + 0.055f) / 1.055f, 2.4f) : gl / 12.92f;
            bl = bl > 0.04045f ? (float)Math.Pow((bl + 0.055f) / 1.055f, 2.4f) : bl / 12.92f;
            float X = (rl * 0.4124f + gl * 0.3576f + bl * 0.1805f) / 0.95047f;
            float Y = (rl * 0.2126f + gl * 0.7152f + bl * 0.0722f) / 1.00000f;
            float Z = (rl * 0.0193f + gl * 0.1192f + bl * 0.9505f) / 1.08883f;
            X = X > 0.008856f ? (float)Math.Pow(X, 1 / 3.0f) : (7.787f * X + 16 / 116f);
            Y = Y > 0.008856f ? (float)Math.Pow(Y, 1 / 3.0f) : (7.787f * Y + 16 / 116f);
            Z = Z > 0.008856f ? (float)Math.Pow(Z, 1 / 3.0f) : (7.787f * Z + 16 / 116f);
            float L = (116f * Y - 16f) * 2.55f;
            float A = (500f * (X - Y)) + 128f;
            float B = (200f * (Y - Z)) + 128f;
            return new float[] { L, A, B };
        }
    }
}