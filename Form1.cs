using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Emgu.CV;
using Emgu.CV.CvEnum;

namespace Multimedia_Project
{
    public partial class Form1 : Form
    {
        // ============================================================
        //                     المتغيرات الأساسية
        // ============================================================

        private Bitmap currentImage = null;  // الصورة المعروضة حالياً
        private Bitmap originalImage = null;  // نسخة أصلية لا نعدل عليها
        private string imagePath = "";    // مسار الصورة على الجهاز
        private string currentColorSystem = "RGB"; // النظام اللوني الحالي

        // ============================================================
        //                      ألوان التصميم
        // ============================================================

        private readonly Color C_BG_DARK = Color.FromArgb(26, 26, 46);  // خلفية داكنة
        private readonly Color C_BG_MID = Color.FromArgb(22, 33, 62);  // خلفية متوسطة (السايدبار)
        private readonly Color C_BG_LIGHT = Color.FromArgb(15, 52, 96);  // خلفية فاتحة (التولبار)
        private readonly Color C_ACCENT = Color.FromArgb(233, 69, 96);  // اللون الأحمر المميز
        private readonly Color C_TEXT = Color.FromArgb(192, 223, 240); // لون النص الأساسي
        private readonly Color C_TEXT_DIM = Color.FromArgb(106, 143, 175); // لون النص الثانوي
        private readonly Color C_BORDER = Color.FromArgb(26, 74, 122); // لون الحدود

        // ============================================================
        //                      عناصر الواجهة
        // ============================================================

        private Panel topBar;      // الشريط العلوي (الأزرار)
        private Panel infoBar;     // شريط معلومات الصورة
        private Panel sidePanel;   // السايدبار الجانبي
        private Panel canvasArea;  // منطقة عرض الصورة
        private Panel bottomBar;   // شريط الحالة السفلي
        private PictureBox pictureBox;  // الصندوق اللي بتنعرض فيه الصورة

        // Labels شريط المعلومات
        private Label lblFileName;    // اسم الملف
        private Label lblDim;         // الأبعاد
        private Label lblSize;        // الحجم
        private Label lblBit;         // عدد البتات
        private Label lblColorSystem; // النظام اللوني الحالي
        private Label lblStatus;      // رسالة الحالة أسفل الشاشة

        // Labels قيم RGB في السايدبار
        private Label valR; // قيمة القناة الحمراء
        private Label valG; // قيمة القناة الخضراء
        private Label valB; // قيمة القناة الزرقاء

        // ============================================================
        //                      الكونستراكتور
        // ============================================================

        public Form1()
        {
            InitializeComponent(); // تهيئة الفورم
            BuildUI();             // بناء الواجهة
        }

        // ============================================================
        //                      بناء الواجهة
        // ============================================================

        private void BuildUI()
        {
            // إعدادات النافذة الرئيسية
            this.Text = "PixelLab — مختبر الصور";
            this.Size = new Size(1000, 680);
            this.MinimumSize = new Size(800, 550);
            this.BackColor = C_BG_DARK;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ForeColor = C_TEXT;

            // بناء كل جزء من الواجهة
            BuildTopBar();    // الشريط العلوي
            BuildInfoBar();   // شريط المعلومات
            BuildBottomBar(); // شريط الحالة
            BuildSidePanel(); // السايدبار
            BuildCanvasArea();// منطقة الصورة
        }

        // ============================================================
        //              1) بناء الشريط العلوي (Toolbar)
        // ============================================================

        private void BuildTopBar()
        {
            // إنشاء الـ Panel العلوي
            topBar = new Panel
            {
                Dock = DockStyle.Top, // يلتصق بالأعلى
                Height = 52,
                BackColor = C_BG_LIGHT
            };
            // رسم خط فاصل تحت التولبار
            topBar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(C_BORDER), 0, 51, topBar.Width, 51);
            this.Controls.Add(topBar);

            // زر "فتح صورة" - اللون الأحمر المميز
            Button btnOpen = MakeButton("  فتح صورة", 15, 9, 145, 34, isAccent: true);
            btnOpen.Click += BtnOpen_Click; // ربطه بحدث الفتح
            topBar.Controls.Add(btnOpen);

            // فاصل عمودي بعد الزر الأحمر
            topBar.Controls.Add(MakeSeparator(170));

            // أزرار الطلبات الأخرى (placeholder للمستقبل)
            topBar.Controls.Add(MakeButton("أنظمة الألوان", 182, 9, 130, 34, isAccent: false));
            Button btnSpace = MakeButton("الفضاء اللوني", 322, 9, 130, 34, isAccent: false);
            btnSpace.Click += (s, e) =>
            {
                if (originalImage == null) return;
                new ColorSpaceViewer(currentImage, currentColorSystem).Show(this);
            };
            topBar.Controls.Add(btnSpace);
            Button btnColorCount = MakeButton("عدد الألوان", 462, 9, 120, 34, isAccent: false);
            btnColorCount.Click += BtnColorCount_Click;
            topBar.Controls.Add(btnColorCount);
            Button btnReset = MakeButton("إعادة ضبط", 582, 9, 110, 34, isAccent: false);
            btnReset.Click += BtnReset_Click;
            topBar.Controls.Add(btnReset);
            Button btnSave = MakeButton("  حفظ", 692, 9, 100, 34, isAccent: false);
            btnSave.Click += BtnSave_Click;
            topBar.Controls.Add(btnSave);
        }

        // ============================================================
        //              2) بناء شريط معلومات الصورة
        // ============================================================

        private void BuildInfoBar()
        {
            // Panel شريط المعلومات
            infoBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 30,
                BackColor = Color.FromArgb(10, 39, 68)
            };
            infoBar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(C_BORDER), 0, 29, infoBar.Width, 29);
            this.Controls.Add(infoBar);

            // Labels المعلومات - كل واحد بموقع مختلف
            lblFileName = MakeInfoLabel("لا توجد صورة محملة", x: 10);
            lblDim = MakeInfoLabel("", x: 260);
            lblSize = MakeInfoLabel("", x: 410);
            lblBit = MakeInfoLabel("", x: 540);
            lblColorSystem = MakeInfoLabel("نظام: RGB", x: 700);

            infoBar.Controls.AddRange(new Control[]
                { lblFileName, lblDim, lblSize, lblBit, lblColorSystem });
        }

        // ============================================================
        //              3) بناء شريط الحالة السفلي
        // ============================================================

        private void BuildBottomBar()
        {
            bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = Color.FromArgb(10, 22, 40)
            };
            bottomBar.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(C_BORDER), 0, 0, bottomBar.Width, 0);
            this.Controls.Add(bottomBar);

            // النقطة الخضراء (تدل على أن البرنامج شغّال)
            Panel dot = new Panel
            {
                Size = new Size(7, 7),
                Location = new Point(14, 11),
                BackColor = Color.FromArgb(46, 204, 113) // أخضر
            };
            bottomBar.Controls.Add(dot);

            // نص الحالة "جاهز"
            lblStatus = new Label
            {
                Text = "جاهز",
                Location = new Point(26, 6),
                AutoSize = true,
                ForeColor = Color.FromArgb(58, 106, 154),
                Font = new Font("Segoe UI", 9f)
            };
            bottomBar.Controls.Add(lblStatus);

            // تلميح السحب والإفلات
            Label hint = new Label
            {
                Text = "اسحب صورة للمنطقة الرئيسية",
                Location = new Point(750, 6),
                AutoSize = true,
                ForeColor = Color.FromArgb(58, 106, 154),
                Font = new Font("Segoe UI", 9f)
            };
            bottomBar.Controls.Add(hint);
        }

        // ============================================================
        //              4) بناء السايدبار الجانبي
        // ============================================================

        private void BuildSidePanel()
        {
            sidePanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 195,
                BackColor = C_BG_MID
            };
            // خط فاصل على يمين السايدبار
            sidePanel.Paint += (s, e) =>
                e.Graphics.DrawLine(new Pen(C_BORDER), 194, 0, 194, sidePanel.Height);
            this.Controls.Add(sidePanel);

            int y = 12; // متغير لتتبع موقع العناصر رأسياً

            // ----------------------------------------------------------
            //  قسم المركبات اللونية (R - G - B)
            // ----------------------------------------------------------
            sidePanel.Controls.Add(MakeSectionLabel("المركبات اللونية", y));
            y += 22;

            // مركبة Red
            sidePanel.Controls.Add(MakeSwatch(Color.FromArgb(192, 57, 43), 12, y)); // مربع أحمر
            sidePanel.Controls.Add(MakeChLabel("Red", 52, y + 2));                 // اسم القناة
            valR = MakeChValue("—", 155, y + 2);                                      // قيمة القناة
            sidePanel.Controls.Add(valR);
            y += 30;

            // مركبة Green
            sidePanel.Controls.Add(MakeSwatch(Color.FromArgb(39, 174, 96), 12, y));
            sidePanel.Controls.Add(MakeChLabel("Green", 52, y + 2));
            valG = MakeChValue("—", 155, y + 2);
            sidePanel.Controls.Add(valG);
            y += 30;

            // مركبة Blue
            sidePanel.Controls.Add(MakeSwatch(Color.FromArgb(41, 128, 185), 12, y));
            sidePanel.Controls.Add(MakeChLabel("Blue", 52, y + 2));
            valB = MakeChValue("—", 155, y + 2);
            sidePanel.Controls.Add(valB);
            y += 38;

            // خط فاصل بين القسمين
            sidePanel.Controls.Add(MakeHRule(y));
            y += 10;

            // ----------------------------------------------------------
            //  قسم الأنظمة اللونية - الطلب الثاني
            // ----------------------------------------------------------
            sidePanel.Controls.Add(MakeSectionLabel("النظام اللوني", y));
            y += 22;

            // قائمة الأنظمة المدعومة
            string[] systems = { "RGB", "CMY", "HSV", "YCbCr", "LAB", "YUV" };

            foreach (string sys in systems)
            {
                string capSys = sys; // نسخة محلية للـ closure

                // Panel كل نظام لوني
                Panel item = new Panel
                {
                    Location = new Point(10, y),
                    Size = new Size(174, 26),
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand,
                    Tag = sys
                };

                // رسم الخط الأحمر والتظليل للنظام الفعّال
                item.Paint += (s, e) =>
                {
                    Panel p = (Panel)s;
                    if (p.Tag.ToString() == currentColorSystem)
                    {
                        p.BackColor = C_BG_LIGHT;
                        e.Graphics.DrawLine(new Pen(C_ACCENT, 2), 0, 0, 0, p.Height);
                    }
                    else
                    {
                        p.BackColor = Color.Transparent;
                    }
                };

                // عند الضغط على النظام → تحويل الصورة
                item.Click += (s, e) =>
                {
                    ApplyColorSystem(capSys);      // تحويل الصورة
                    sidePanel.Invalidate(true);    // إعادة رسم السايدبار
                };

                // Label اسم النظام
                Label lSys = new Label
                {
                    Text = sys,
                    Location = new Point(10, 5),
                    AutoSize = true,
                    Tag = sys,
                    Font = new Font("Segoe UI", 10f)
                };

                // تغيير لون النص حسب إذا كان النظام فعّالاً أم لا
                lSys.Paint += (s, e) =>
                {
                    Label l = (Label)s;
                    bool isActive = l.Tag.ToString() == currentColorSystem;
                    l.ForeColor = isActive ? C_ACCENT : C_TEXT_DIM;
                    l.Font = new Font("Segoe UI", 10f,
                                     isActive ? FontStyle.Bold : FontStyle.Regular);
                };

                // الضغط على النص يعمل نفس شي
                lSys.Click += (s, e) =>
                {
                    ApplyColorSystem(capSys);
                    sidePanel.Invalidate(true);
                };

                item.Controls.Add(lSys);
                sidePanel.Controls.Add(item);
                y += 28;
            }
        }

        // ============================================================
        //              5) بناء منطقة عرض الصورة
        // ============================================================

        private void BuildCanvasArea()
        {
            canvasArea = new Panel
            {
                Dock = DockStyle.Fill,       // يملأ باقي المساحة
                BackColor = Color.FromArgb(13, 13, 26),
                AllowDrop = true                  // تفعيل السحب والإفلات
            };
            // ربط أحداث Drag & Drop
            canvasArea.DragEnter += CanvasDragEnter;
            canvasArea.DragDrop += CanvasDragDrop;
            canvasArea.Paint += CanvasPaint;
            this.Controls.Add(canvasArea);

            // PictureBox داخل منطقة العرض
            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom, // يحافظ على نسبة الصورة
                BackColor = Color.Transparent,
                Visible = false // مخفي حتى نحمّل صورة
            };
            canvasArea.Controls.Add(pictureBox);
        }

        // ============================================================
        //          الطلب 1 - فتح الصورة عبر الزر
        // ============================================================

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "اختر صورة";
                dlg.Filter = "ملفات الصور|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff";

                if (dlg.ShowDialog() == DialogResult.OK)
                    LoadImage(dlg.FileName); // تحميل الصورة المختارة
            }
        }

        // ============================================================
        //          الطلب 1 - السحب والإفلات (Drag & Drop)
        // ============================================================

        // عند دخول الملف فوق المنطقة - نتحقق إذا كان صورة مدعومة
        private void CanvasDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                string ext = Path.GetExtension(files[0]).ToLower();
                string[] ok = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

                // نقبل الملف إذا كان من الصيغ المدعومة
                e.Effect = Array.Exists(ok, x => x == ext)
                           ? DragDropEffects.Copy
                           : DragDropEffects.None;
            }
        }

        // عند إفلات الملف - نحمّل الصورة
        private void CanvasDragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0)
                LoadImage(files[0]);
        }

        // ============================================================
        //          الدالة الأساسية لتحميل الصورة
        //          تُستخدم من الزر ومن Drag & Drop
        // ============================================================

        private void LoadImage(string path)
        {
            try
            {
                // تحرير الصور القديمة من الذاكرة
                currentImage?.Dispose();
                originalImage?.Dispose();

                // قراءة الصورة كـ Bitmap
                originalImage = new Bitmap(path); // الأصلية لا نمسها
                currentImage = new Bitmap(path); // هاي بنعرضها وبنعدل عليها
                imagePath = path;

                // عرض الصورة
                pictureBox.Image = currentImage;
                pictureBox.Visible = true;

                // تحديث الواجهة
                currentColorSystem = "RGB";
                UpdateInfoBar(path);    // تحديث شريط المعلومات
                UpdateChannels();       // تحديث قيم RGB بالسايدبار
                UpdateStatus("تم تحميل الصورة بنجاح");
                BuildChannelControls();
                SyncSlidersToImage();
                canvasArea.Invalidate();   // إعادة رسم منطقة العرض
                sidePanel.Invalidate(true);// إعادة رسم السايدبار
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في تحميل الصورة:\n" + ex.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ============================================================
        //          الطلب 2 - تطبيق النظام اللوني المختار
        // ============================================================

        private void ApplyColorSystem(string system)
        {
            // لا نكمل إذا ما في صورة محملة
            if (originalImage == null) return;

            currentColorSystem = system;
            lblColorSystem.Text = $"نظام: {system}";

            Bitmap result = null;

            // نختار طريقة التحويل حسب النظام
            switch (system)
            {
                case "RGB":
                    // الصورة الأصلية بدون تحويل
                    result = new Bitmap(originalImage);
                    break;

                case "CMY":
                    // تحويل يدوي بدون مكتبة (من المحاضرة 2)
                    result = ConvertToCMY(originalImage);
                    break;

                case "HSV":
                    // تحويل باستخدام EmguCV (من المحاضرة 2)
                    result = ConvertWithEmgu(originalImage, ColorConversion.Bgr2Hsv);
                    break;

                case "YCbCr":
                    result = ConvertWithEmgu(originalImage, ColorConversion.Bgr2YCrCb);
                    break;

                case "YUV":
                    result = ConvertWithEmgu(originalImage, ColorConversion.Bgr2Yuv);
                    break;

                case "LAB":
                    result = ConvertWithEmgu(originalImage, ColorConversion.Bgr2Lab);
                    break;
            }

            // نعرض الصورة المحوّلة
            if (result != null)
            {
                currentImage?.Dispose();
                currentImage = result;
                pictureBox.Image = currentImage;
                UpdateChannels();
                UpdateStatus($"تم التحويل إلى نظام {system}");
                BuildChannelControls();
                SyncSlidersToImage();
            }
        }

        // ============================================================
        //      تحويل CMY - بدون مكتبة (من المحاضرة 2)
        //      القاعدة: C=255-R , M=255-G , Y=255-B
        // ============================================================

        private Bitmap ConvertToCMY(Bitmap source)
        {
            Bitmap result = new Bitmap(source.Width, source.Height);

            // نمر على كل pixel في الصورة
            for (int y = 0; y < source.Height; y++)
            {
                for (int x = 0; x < source.Width; x++)
                {
                    Color px = source.GetPixel(x, y); // نقرأ لون الـ pixel

                    // نطبق قاعدة CMY من المحاضرة
                    int c = 255 - px.R; // Cyan
                    int m = 255 - px.G; // Magenta
                    int yy = 255 - px.B; // Yellow

                    result.SetPixel(x, y, Color.FromArgb(c, m, yy));
                }
            }
            return result;
        }

        // ============================================================
        //      تحويل باستخدام EmguCV (من المحاضرة 2)
        //      CvInvoke.CvtColor - نفس الكود من المحاضرة
        // ============================================================

        private Bitmap ConvertWithEmgu(Bitmap source, ColorConversion conversion)
        {
            Mat srcMat = BitmapToMat(source); // Bitmap → Mat
            Mat dstMat = new Mat();

            // التحويل - نفس الأمر من المحاضرة
            CvInvoke.CvtColor(srcMat, dstMat, conversion);

            return MatToBitmap(dstMat); // Mat → Bitmap للعرض
        }

        // ============================================================
        //      تحويل Bitmap → Mat
        //      ملاحظة المحاضرة: EmguCV يقرأ BGR مش RGB
        // ============================================================

        private Mat BitmapToMat(Bitmap bmp)
        {
            // نُنشئ Mat فارغة بنفس أبعاد الصورة
            Mat mat = new Mat(bmp.Height, bmp.Width, DepthType.Cv8U, 3);

            // نقفل الـ Bitmap للوصول المباشر للذاكرة
            var data = bmp.LockBits(
                new Rectangle(0, 0, bmp.Width, bmp.Height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            unsafe
            {
                byte* src = (byte*)data.Scan0;      // مؤشر بداية بيانات الـ Bitmap
                byte* dst = (byte*)mat.DataPointer; // مؤشر بداية بيانات الـ Mat

                for (int y = 0; y < bmp.Height; y++)
                {
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        int si = y * data.Stride + x * 3; // موقع pixel بالـ Bitmap
                        int di = y * mat.Step + x * 3; // موقع pixel بالـ Mat

                        // Bitmap: RGB → Mat: BGR (ملاحظة المحاضرة)
                        dst[di] = src[si + 2]; // B
                        dst[di + 1] = src[si + 1]; // G
                        dst[di + 2] = src[si];     // R
                    }
                }
            }

            bmp.UnlockBits(data);
            return mat;
        }

        // ============================================================
        //      تحويل Mat → Bitmap للعرض على الشاشة
        // ============================================================

        private Bitmap MatToBitmap(Mat mat)
        {
            Bitmap bmp = new Bitmap(mat.Width, mat.Height,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            var data = bmp.LockBits(
                new Rectangle(0, 0, bmp.Width, bmp.Height),
                System.Drawing.Imaging.ImageLockMode.WriteOnly,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            unsafe
            {
                byte* src = (byte*)mat.DataPointer;
                byte* dst = (byte*)data.Scan0;

                for (int y = 0; y < mat.Height; y++)
                {
                    for (int x = 0; x < mat.Width; x++)
                    {
                        int si = y * mat.Step + x * 3;
                        int di = y * data.Stride + x * 3;

                        dst[di] = src[si + 2];
                        dst[di + 1] = src[si + 1];
                        dst[di + 2] = src[si];
                    }
                }
            }

            bmp.UnlockBits(data);
            return bmp;
        }

        // ============================================================
        //          تحديث شريط المعلومات (من المحاضرة 3)
        // ============================================================

        private void UpdateInfoBar(string path)
        {
            string name = Path.GetFileName(path);                              // اسم الملف
            string fmt = Path.GetExtension(path).TrimStart('.').ToUpper();    // الصيغة JPG/PNG...
            long bytes = GetImageSize(originalImage);                         // الحجم بالبايت
            string sz = bytes > 1024 * 1024
                           ? $"{bytes / (1024 * 1024.0):F1} MB"
                           : $"{bytes / 1024.0:F1} KB";

            lblFileName.Text = $"  {name}";
            lblDim.Text = $"  {originalImage.Width} × {originalImage.Height} px";
            lblSize.Text = $"  {fmt}  |  {sz}";
            lblBit.Text = $"  {Image.GetPixelFormatSize(originalImage.PixelFormat)} bit/pixel";
        }

        // ============================================================
        //      تحديث قيم RGB بالسايدبار
        //      نأخذ قيم البكسل في منتصف الصورة كمثال
        // ============================================================

        private void UpdateChannels()
        {
            if (currentImage == null) return;

            // نقرأ لون البكسل في المنتصف (من المحاضرة 2)
            Color px = currentImage.GetPixel(
                currentImage.Width / 2,
                currentImage.Height / 2);

            valR.Text = px.R.ToString();
            valG.Text = px.G.ToString();
            valB.Text = px.B.ToString();
        }

        // تحديث رسالة الحالة أسفل الشاشة
        private void UpdateStatus(string msg) => lblStatus.Text = msg;

        // ============================================================
        //      حساب حجم الصورة بالـ Bytes (من المحاضرة 3)
        // ============================================================

        private long GetImageSize(Bitmap image)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                image.Save(ms, image.RawFormat);
                return ms.Length; // الحجم بالـ Bytes
            }
        }

        // ============================================================
        //      رسم رسالة "اسحب صورة هنا" لما ما في صورة
        // ============================================================

        private void CanvasPaint(object sender, PaintEventArgs e)
        {
            if (currentImage != null) return; // ما نرسم الرسالة إذا في صورة

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int cx = canvasArea.Width / 2; // المركز أفقياً
            int cy = canvasArea.Height / 2; // المركز رأسياً

            // مستطيل منقّط في المنتصف
            using (Pen pen = new Pen(Color.FromArgb(30, 74, 122), 1.5f)
            { DashStyle = DashStyle.Dash })
                g.DrawRectangle(pen, cx - 210, cy - 90, 420, 180);

            // النص الرئيسي
            using (Font f1 = new Font("Segoe UI", 16f, FontStyle.Bold))
            using (SolidBrush b1 = new SolidBrush(Color.FromArgb(90, 130, 170)))
            {
                string t1 = "اسحب وأفلت صورة هنا";
                SizeF s1 = g.MeasureString(t1, f1);
                g.DrawString(t1, f1, b1, cx - s1.Width / 2, cy - s1.Height / 2 - 10);
            }

            // النص الثانوي
            using (Font f2 = new Font("Segoe UI", 10f))
            using (SolidBrush b2 = new SolidBrush(Color.FromArgb(46, 80, 120)))
            {
                string t2 = "أو استخدم زر 'فتح صورة'";
                SizeF s2 = g.MeasureString(t2, f2);
                g.DrawString(t2, f2, b2, cx - s2.Width / 2, cy + 16);
            }
        }

        // ============================================================
        //                      Helper Methods
        //          دوال مساعدة لإنشاء عناصر الواجهة بسرعة
        // ============================================================

        // إنشاء زر
        private Button MakeButton(string text, int x, int y, int w, int h, bool isAccent)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, isAccent ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                BackColor = isAccent ? C_ACCENT : Color.Transparent,
                ForeColor = isAccent ? Color.White : C_TEXT_DIM
            };
            btn.FlatAppearance.BorderSize = isAccent ? 0 : 1;
            btn.FlatAppearance.BorderColor = C_BORDER;
            btn.FlatAppearance.MouseOverBackColor = isAccent
                ? Color.FromArgb(200, 55, 80)
                : Color.FromArgb(26, 74, 122);
            return btn;
        }

        // إنشاء فاصل عمودي
        private Panel MakeSeparator(int x) =>
            new Panel { Location = new Point(x, 10), Size = new Size(1, 32), BackColor = C_BORDER };

        // إنشاء Label معلومات
        private Label MakeInfoLabel(string text, int x) =>
            new Label
            {
                Text = text,
                Location = new Point(x, 7),
                AutoSize = true,
                ForeColor = C_TEXT_DIM,
                Font = new Font("Segoe UI", 9f)
            };

        // إنشاء عنوان قسم بالسايدبار
        private Label MakeSectionLabel(string text, int y) =>
            new Label
            {
                Text = text,
                Location = new Point(12, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(74, 106, 138),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

        // إنشاء مربع لون (Swatch)
        private Panel MakeSwatch(Color color, int x, int y) =>
            new Panel { Location = new Point(x, y), Size = new Size(30, 20), BackColor = color };

        // إنشاء Label اسم القناة
        private Label MakeChLabel(string text, int x, int y) =>
            new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = C_TEXT,
                Font = new Font("Segoe UI", 10f)
            };

        // إنشاء Label قيمة القناة
        private Label MakeChValue(string text, int x, int y) =>
            new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = C_TEXT_DIM,
                Font = new Font("Segoe UI", 10f)
            };

        // إنشاء خط فاصل أفقي

        private Panel MakeHRule(int y) =>
                new Panel { Location = new Point(10, y), Size = new Size(174, 1), BackColor = C_BORDER };

        // ══════════════════════════════════════════════════════
        //  الطلب 3 
        // ══════════════════════════════════════════════════════
        private Panel channelControlPanel;
        private TrackBar[] channelSliders;
        private Label[] channelValueLabels;
        private CheckBox[] channelToggles;
        private bool updatingSliders = false;
        private readonly string[][] channelNames =
        {
            new[]{"R","G","B"},
            new[]{"C","M","Y"},
            new[]{"H","S","V"},
            new[]{"Y","Cb","Cr"},
            new[]{"L","A","B"},
            new[]{"Y","U","V"}
        };
        private readonly string[] systemOrder =
            {"RGB","CMY","HSV","YCbCr","LAB","YUV"};

        // ══════════════════════════════════════════════════════
        //  الطلب 3 — بناء السلايدرات
        // ══════════════════════════════════════════════════════
        private Color[] GetSwatchColors(string system)
        {
            switch (system)
            {
                case "RGB":
                    return new[]
                    {
                Color.FromArgb(192, 57,  43),  // أحمر
                Color.FromArgb(39,  174, 96),  // أخضر
                Color.FromArgb(41,  128, 185)  // أزرق
            };
                case "CMY":
                    return new[]
                    {
                Color.FromArgb(0,   188, 212),  // Cyan سماوي
                Color.FromArgb(233, 30,  99),   // Magenta وردي
                Color.FromArgb(255, 235,  59)   // Yellow أصفر
            };
                case "HSV":
                    return new[]
                    {
                Color.FromArgb(255, 152,  0),   // H =  يمثل الدرجة برتقالي
                Color.FromArgb(156,  39, 176),  // S = يمثل التشبع بنفسجي
                Color.FromArgb(255, 255, 255)   // V = يمثل الإضاءة أبيض
            };
                case "YCbCr":
                    return new[]
                    {
                Color.FromArgb(220, 220, 220),  // Y = رمادي فاتح إضاءة
                Color.FromArgb(33,  150, 243),  // Cb = أزرق
                Color.FromArgb(244,  67,  54)   // Cr = أحمر
            };
                case "LAB":
                    return new[]
                    {
                Color.FromArgb(240, 240, 240),  // L = أبيض إضاءة
                Color.FromArgb(76,  175,  80),  // A = أخضر/أحمر
                Color.FromArgb(255, 193,   7)   // B = أزرق/أصفر
            };
                case "YUV":
                    return new[]
                    {
                Color.FromArgb(200, 200, 200),  // Y = رمادي إضاءة
                Color.FromArgb(0,   150, 136),  // U = تيل
                Color.FromArgb(255, 87,   34)   // V = برتقالي
            };
                default:
                    return new[]
                    {
                Color.FromArgb(192, 57,  43),
                Color.FromArgb(39,  174, 96),
                Color.FromArgb(41,  128, 185)
            };
            }
        }
        private void BuildChannelControls()
        {
            if (channelControlPanel != null)
            {
                sidePanel.Controls.Remove(channelControlPanel);
                channelControlPanel.Dispose();
            }
            int sysIdx = Array.IndexOf(systemOrder, currentColorSystem);
            string[] names = sysIdx >= 0 ? channelNames[sysIdx] : new[] { "Ch1", "Ch2", "Ch3" };
            channelControlPanel = new Panel
            {
                Location = new Point(0, 310),
                Size = new Size(195, 230),
                BackColor = Color.Transparent
            };
            sidePanel.Controls.Add(channelControlPanel);
            // خط فاصل
            channelControlPanel.Controls.Add(new Panel
            { Location = new Point(10, 0), Size = new Size(174, 1), BackColor = C_BORDER });
            // عنوان القسم
            channelControlPanel.Controls.Add(new Label
            {
                Text = "التحكم بالمركبات",
                Location = new Point(12, 6),
                AutoSize = true,
                ForeColor = Color.FromArgb(74, 106, 138),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            });
            channelSliders = new TrackBar[3];
            channelValueLabels = new Label[3];
            channelToggles = new CheckBox[3];
            Color[] swatchColors = GetSwatchColors(currentColorSystem);
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                int yOff = 22 + i * 65;
                // مربع اللون
                channelControlPanel.Controls.Add(new Panel
                {
                    Location = new Point(10, yOff),
                    Size = new Size(12, 12),
                    BackColor = swatchColors[i]
                });
                // اسم المركبة
                channelControlPanel.Controls.Add(new Label
                {
                    Text = names[i],
                    Location = new Point(26, yOff - 1),
                    AutoSize = true,
                    ForeColor = C_TEXT,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                });
                // القيمة الرقمية
                channelValueLabels[i] = new Label
                {
                    Text = "128",
                    Location = new Point(100, yOff - 1),
                    Size = new Size(38, 18),
                    ForeColor = C_ACCENT,
                    Font = new Font("Segoe UI", 9f),
                    TextAlign = ContentAlignment.MiddleRight
                };
                channelControlPanel.Controls.Add(channelValueLabels[i]);
                // Checkbox تعطيل/تفعيل القناة
                channelToggles[i] = new CheckBox
                {
                    Checked = true,
                    Location = new Point(143, yOff - 1),
                    Size = new Size(16, 16)
                };
                channelToggles[i].CheckedChanged += (s, e) =>
                { if (!updatingSliders) ApplyChannelAdjustment(); };
                channelControlPanel.Controls.Add(channelToggles[i]);
                // السلايدر
                channelSliders[i] = new TrackBar
                {
                    Location = new Point(8, yOff + 16),
                    Size = new Size(175, 28),
                    Minimum = 0,
                    Maximum = 255,
                    Value = 128,
                    TickFrequency = 51,
                    BackColor = C_BG_MID
                };
                int captured = i;
                channelSliders[i].ValueChanged += (s, e) =>
                {
                    channelValueLabels[captured].Text =
                        channelSliders[captured].Value.ToString();
                    if (!updatingSliders) ApplyChannelAdjustment();
                };
                channelControlPanel.Controls.Add(channelSliders[i]);
            }
        }

        private void SyncSlidersToImage()
        {
            if (originalImage == null || channelSliders == null) return;
            updatingSliders = true;
            Color px = originalImage.GetPixel(
                originalImage.Width / 2, originalImage.Height / 2);
            float[] v = GetChannelValues(px);
            for (int i = 0; i < 3; i++)
            {
                channelSliders[i].Value = Math.Max(0, Math.Min(255, (int)v[i]));
                channelValueLabels[i].Text = channelSliders[i].Value.ToString();
                channelToggles[i].Checked = true;
            }
            updatingSliders = false;
        }

        private float[] GetChannelValues(Color px)
        {
            switch (currentColorSystem)
            {
                case "CMY": return new float[] { 255 - px.R, 255 - px.G, 255 - px.B };
                case "HSV":
                    {
                        float r = px.R / 255f, g = px.G / 255f, b = px.B / 255f;
                        float max = Math.Max(r, Math.Max(g, b));
                        float min = Math.Min(r, Math.Min(g, b));
                        float d = max - min, h = 0;
                        if (d > 0)
                        {
                            if (max == r) h = 60f * (((g - b) / d) % 6);
                            else if (max == g) h = 60f * ((b - r) / d + 2);
                            else h = 60f * ((r - g) / d + 4);
                            if (h < 0) h += 360;
                        }
                        return new float[] { h / 360f * 255f, (max == 0 ? 0 : d / max) * 255f, max * 255f };
                    }
                default: return new float[] { px.R, px.G, px.B };
            }
        }


        private void ApplyChannelAdjustment()
        {
            if (originalImage == null || channelSliders == null) return;
            int s0 = channelToggles[0].Checked ? channelSliders[0].Value : 0;
            int s1 = channelToggles[1].Checked ? channelSliders[1].Value : 0;
            int s2 = channelToggles[2].Checked ? channelSliders[2].Value : 0;
            Bitmap result = new Bitmap(originalImage.Width, originalImage.Height);
            for (int y = 0; y < originalImage.Height; y++)
                for (int x = 0; x < originalImage.Width; x++)
                {
                    Color px = originalImage.GetPixel(x, y);
                    Color newColor;

                    switch (currentColorSystem)
                    {
                        case "RGB":
                            newColor = Color.FromArgb(
                                Clamp((int)(px.R * s0 / 255.0)),
                                Clamp((int)(px.G * s1 / 255.0)),
                                Clamp((int)(px.B * s2 / 255.0)));
                            break;

                        case "CMY":

                            int c = Clamp((int)((255 - px.R) * s0 / 255.0));
                            int m = Clamp((int)((255 - px.G) * s1 / 255.0));
                            int yy = Clamp((int)((255 - px.B) * s2 / 255.0));
                            newColor = Color.FromArgb(255 - c, 255 - m, 255 - yy);
                            break;
                        case "HSV":
                            {
                                float r = px.R / 255f, g = px.G / 255f, b = px.B / 255f;
                                float max = Math.Max(r, Math.Max(g, b));
                                float min = Math.Min(r, Math.Min(g, b));
                                float delta = max - min;
                                float h = 0, sv = max == 0 ? 0 : delta / max, v = max;
                                if (delta > 0)
                                {
                                    if (max == r) h = 60f * (((g - b) / delta) % 6);
                                    else if (max == g) h = 60f * ((b - r) / delta + 2);
                                    else h = 60f * ((r - g) / delta + 4);
                                    if (h < 0) h += 360;
                                }
                                float newH = h;
                                float newS = sv * (s1 / 255f);
                                float newV = v * (s2 / 255f);
                                newColor = HsvToRgb(newH, newS, newV);
                                break;
                            }

                        case "YCbCr":
                            {
                                float Y = 0.299f * px.R + 0.587f * px.G + 0.114f * px.B;
                                float Cb = -0.169f * px.R - 0.331f * px.G + 0.500f * px.B + 128;
                                float Cr = 0.500f * px.R - 0.419f * px.G - 0.081f * px.B + 128;
                                float newY = Y * (s0 / 255f);
                                float newCb = Cb * (s1 / 255f);
                                float newCr = Cr * (s2 / 255f);
                                int nr = Clamp((int)(newY + 1.402f * (newCr - 128)));
                                int ng = Clamp((int)(newY - 0.344f * (newCb - 128) - 0.714f * (newCr - 128)));
                                int nb = Clamp((int)(newY + 1.772f * (newCb - 128)));
                                newColor = Color.FromArgb(nr, ng, nb);
                                break;
                            }

                        case "YUV":
                            {
                                float Yu = 0.299f * px.R + 0.587f * px.G + 0.114f * px.B;
                                float U = -0.147f * px.R - 0.289f * px.G + 0.436f * px.B;
                                float V = 0.615f * px.R - 0.515f * px.G - 0.100f * px.B;
                                float newYu = Yu * (s0 / 255f);
                                float newU = U * (s1 / 255f);
                                float newV = V * (s2 / 255f);
                                int nr = Clamp((int)(newYu + 1.140f * newV));
                                int ng = Clamp((int)(newYu - 0.395f * newU - 0.581f * newV));
                                int nb = Clamp((int)(newYu + 2.032f * newU));
                                newColor = Color.FromArgb(nr, ng, nb);
                                break;
                            }

                        case "LAB":
                            {

                                float rl = px.R / 255f, gl = px.G / 255f, bl = px.B / 255f;
                                rl = rl > 0.04045f ? (float)Math.Pow((rl + 0.055f) / 1.055f, 2.4f) : rl / 12.92f;
                                gl = gl > 0.04045f ? (float)Math.Pow((gl + 0.055f) / 1.055f, 2.4f) : gl / 12.92f;
                                bl = bl > 0.04045f ? (float)Math.Pow((bl + 0.055f) / 1.055f, 2.4f) : bl / 12.92f;
                                float Xl = (rl * 0.4124f + gl * 0.3576f + bl * 0.1805f) / 0.95047f;
                                float Yl = (rl * 0.2126f + gl * 0.7152f + bl * 0.0722f) / 1.00000f;
                                float Zl = (rl * 0.0193f + gl * 0.1192f + bl * 0.9505f) / 1.08883f;
                                Xl = Xl > 0.008856f ? (float)Math.Pow(Xl, 1 / 3.0f) : (7.787f * Xl + 16 / 116f);
                                Yl = Yl > 0.008856f ? (float)Math.Pow(Yl, 1 / 3.0f) : (7.787f * Yl + 16 / 116f);
                                Zl = Zl > 0.008856f ? (float)Math.Pow(Zl, 1 / 3.0f) : (7.787f * Zl + 16 / 116f);
                                float L = 116f * Yl - 16f;
                                float A = 500f * (Xl - Yl);
                                float B = 200f * (Yl - Zl);

                                float newL = L * (s0 / 255f);
                                float newA = A * (s1 / 255f);
                                float newB2 = B * (s2 / 255f);

                                float fy = (newL + 16f) / 116f, fx = newA / 500f + fy, fz = fy - newB2 / 200f;
                                float x3 = fx * fx * fx; float Xr = x3 > 0.008856f ? x3 : (fx - 16 / 116f) / 7.787f;
                                float y3 = fy * fy * fy; float Yr = y3 > 0.008856f ? y3 : (fy - 16 / 116f) / 7.787f;
                                float z3 = fz * fz * fz; float Zr = z3 > 0.008856f ? z3 : (fz - 16 / 116f) / 7.787f;
                                Xr *= 0.95047f; Yr *= 1.00000f; Zr *= 1.08883f;
                                float ro = Xr * 3.2406f - Yr * 1.5372f - Zr * 0.4986f;
                                float go = -Xr * 0.9689f + Yr * 1.8758f + Zr * 0.0415f;
                                float bo = Xr * 0.0557f - Yr * 0.2040f + Zr * 1.0570f;
                                ro = ro > 0.0031308f ? 1.055f * (float)Math.Pow(ro, 1 / 2.4f) - 0.055f : 12.92f * ro;
                                go = go > 0.0031308f ? 1.055f * (float)Math.Pow(go, 1 / 2.4f) - 0.055f : 12.92f * go;
                                bo = bo > 0.0031308f ? 1.055f * (float)Math.Pow(bo, 1 / 2.4f) - 0.055f : 12.92f * bo;
                                newColor = Color.FromArgb(Clamp((int)(ro * 255)),
                                                          Clamp((int)(go * 255)),
                                                          Clamp((int)(bo * 255)));
                                break;
                            }

                        default:
                            newColor = px;
                            break;
                    }
                    result.SetPixel(x, y, newColor);
                }

            currentImage?.Dispose();
            currentImage = result;
            pictureBox.Image = currentImage;
            UpdateChannels();
        }

        private Color AdjustPixel(Color px) => px;

        private Color HsvToRgb(float h, float s, float v)
        {
            if (s == 0) { int g = Clamp((int)(v * 255)); return Color.FromArgb(g, g, g); }
            h /= 60f;
            int i = (int)h;
            float f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
            float r, g2, b;
            switch (i % 6)
            {
                case 0: r = v; g2 = t; b = p; break;
                case 1: r = q; g2 = v; b = p; break;
                case 2: r = p; g2 = v; b = t; break;
                case 3: r = p; g2 = q; b = v; break;
                case 4: r = t; g2 = p; b = v; break;
                default: r = v; g2 = p; b = q; break;
            }
            return Color.FromArgb(Clamp((int)(r * 255)), Clamp((int)(g2 * 255)), Clamp((int)(b * 255)));
        }
        private int Clamp(int v) => Math.Max(0, Math.Min(255, v));


        // ══════════════════════════════════════════════════════
        //  الطلب 7 
        // ══════════════════════════════════════════════════════

        private void BtnColorCount_Click(object sender, EventArgs e)
        {
            if (currentImage == null)
            {
                UpdateStatus("لا يوجد صورة");
                return;
            }

            ColorCountForm dlg = new ColorCountForm();

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                int levels = dlg.SelectedLevels;

                Bitmap reduced = ReduceColors(originalImage, levels);

                currentImage = reduced;
                pictureBox.Image = currentImage;

                UpdateStatus($"تم تقليل عدد الألوان إلى {levels * levels * levels} لون");
            }
        }
        private Bitmap ReduceColors(Bitmap src, int levels)
        {
            Bitmap result = new Bitmap(src.Width, src.Height);

            int step = 256 / levels;

            for (int y = 0; y < src.Height; y++)
            {
                for (int x = 0; x < src.Width; x++)
                {
                    Color px = src.GetPixel(x, y);

                    int r = (px.R / step) * step;
                    int g = (px.G / step) * step;
                    int b = (px.B / step) * step;

                    result.SetPixel(x, y, Color.FromArgb(r, g, b));
                }
            }

            return result;
        }

        // ══════════════════════════════════════════════════════
        //  الطلب 9 
        // ══════════════════════════════════════════════════════
        private void BtnReset_Click(object sender, EventArgs e)
        {
            if (originalImage == null)
            {
                UpdateStatus("لا توجد صورة لإعادة ضبطها");
                return;
            }
            currentImage?.Dispose();
            currentImage = new Bitmap(originalImage);

            pictureBox.Image = currentImage;

            currentColorSystem = "RGB";
            lblColorSystem.Text = "نظام: RGB";
            UpdateChannels();
            canvasArea.Invalidate();
            sidePanel.Invalidate(true);

            UpdateStatus("تمت إعادة ضبط الصورة إلى حالتها الأصلية");
        }

        // ══════════════════════════════════════════════════════
        //  الطلب 10 
        // ══════════════════════════════════════════════════════
        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (currentImage == null)
            {
                UpdateStatus("لا توجد صورة لحفظها");
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = "حفظ الصورة";
            dlg.Filter =
                "JPEG Image (*.jpg)|*.jpg|" +
                "PNG Image (*.png)|*.png|" +
                "Bitmap Image (*.bmp)|*.bmp|" +
                "GIF Image (*.gif)|*.gif|" +
                "TIFF Image (*.tiff)|*.tiff";

            dlg.FileName = "image";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                currentImage.Save(dlg.FileName);
                UpdateStatus("تم حفظ الصورة بنجاح");
            }
        }


    }
}
