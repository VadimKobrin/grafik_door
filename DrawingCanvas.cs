using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Grafics
{
    public class DrawingCanvas : Canvas
    {
        public double ScaleX => scaleX;
        public double ScaleY => scaleY;
        private const int MaxBitmapWidth = 2048;
        private const int MaxBitmapHeight = 2048;
        private WriteableBitmap bitmap;
        public Point? lastPoint;
        private Point startPoint;
        private byte[] buffer;
        private int bufferWidth, bufferHeight;
        private bool bufferDirty = false;
        private Rect dirtyRect = Rect.Empty;
        private ImageBrush imageBrush; // Один раз создаём!
        public double scaleX { get; private set; } = 1.0;
        public double scaleY { get; private set; } = 1.0;

        private Point ScalePoint(Point p) => new Point(p.X * scaleX, p.Y * scaleY);
        private double ScaleSize(double s) => s * (scaleX + scaleY) / 2;

        public DrawingCanvas()
        {
            Width = 4000;
            Height = 3000;
            Background = Brushes.White; // Фон по умолчанию
            Loaded += (OnLoaded);
            SizeChanged += (s, e) => EnsureBitmap();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            EnsureBitmap();
            Loaded -= OnLoaded; // Чтобы не вызывалось дважды
        }

        private void EnsureBitmap()
        {
            int w = Math.Min(MaxBitmapWidth, (int)ActualWidth);
            int h = Math.Min(MaxBitmapHeight, (int)ActualHeight);
            if (bitmap != null && bitmap.PixelWidth == w && bitmap.PixelHeight == h)
                return;
            bufferWidth = w;
            bufferHeight = h;
            buffer = new byte[w * h * 4];
            try
            {
                bitmap = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
            }
            catch
            {
                MessageBox.Show("Ошибка: слишком большой холст. Используется 512x512.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                bufferWidth = bufferHeight = 512;
                buffer = new byte[512 * 512 * 4];
                bitmap = new WriteableBitmap(512, 512, 96, 96, PixelFormats.Bgra32, null);
            }
            ClearBuffer();
            FlushBuffer();

            scaleX = ActualWidth > 0 ? (double)bufferWidth / ActualWidth : 1.0;
            scaleY = ActualHeight > 0 ? (double)bufferHeight / ActualHeight : 1.0;

            // Один раз создаём ImageBrush
            imageBrush = new ImageBrush(bitmap) { Stretch = Stretch.Fill };
            Background = imageBrush;
        }

        private void ClearBuffer()
        {
            Array.Clear(buffer, 0, buffer.Length);
            for (int i = 3; i < buffer.Length; i += 4)
                buffer[i] = 255; // A = 255
            for (int i = 0; i < buffer.Length; i += 4)
            {
                buffer[i] = buffer[i + 1] = buffer[i + 2] = 255; // BGR = white
            }
            bufferDirty = true;
            dirtyRect = new Rect(0, 0, bufferWidth, bufferHeight);
        }

        private void FlushBuffer()
        {
            if (!bufferDirty || dirtyRect.IsEmpty || bitmap == null) return;
            // Обрезаем dirtyRect
            int x = (int)Math.Max(0, Math.Min(dirtyRect.X, bufferWidth - 1));
            int y = (int)Math.Max(0, Math.Min(dirtyRect.Y, bufferHeight - 1));
            int w = (int)Math.Min(dirtyRect.Width, bufferWidth - x);
            int h = (int)Math.Min(dirtyRect.Height, bufferHeight - y);
            if (w <= 0 || h <= 0) return;
            var rect = new Int32Rect(x, y, w, h);
            int sourceIndex = (y * bufferWidth + x) * 4;
            try
            {
                bitmap.WritePixels(rect, buffer, bufferWidth * 4, sourceIndex);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"WritePixels error: {ex.Message}");
            }
            bufferDirty = false;
            dirtyRect = Rect.Empty;
        }

        // ========================================
        // ИНТЕРФЕЙС (КООРДИНАТЫ ОТНОСИТЕЛЬНО КАНВАСА!)
        // ========================================
        public void Start(Point p, string tool, Pen pen, string shape)
        {
            startPoint = p;
            lastPoint = p;
            if (tool == "shape") InvalidateVisual();
        }

        public void Update(Point p, string tool, Pen pen, Brush brush, string shape)
        {
            if (tool == "pencil")
            {
                if (lastPoint.HasValue)
                {
                    Point lastScaled = ScalePoint(lastPoint.Value);
                    Point pScaled = ScalePoint(p);
                    DrawLineToBuffer((int)lastScaled.X, (int)lastScaled.Y, (int)pScaled.X, (int)pScaled.Y,
                        ((SolidColorBrush)pen.Brush).Color, (int)ScaleSize(pen.Thickness));
                }
                lastPoint = p;
                FlushBuffer();
            }
            else if (tool == "brush")
            {
                Point pScaled = ScalePoint(p);
                DrawBrushStroke((int)pScaled.X, (int)pScaled.Y, ((SolidColorBrush)brush).Color, (int)ScaleSize(pen.Thickness));
                if (lastPoint.HasValue)
                {
                    Point lastScaled = ScalePoint(lastPoint.Value);
                    DrawLineToBuffer((int)lastScaled.X, (int)lastScaled.Y, (int)pScaled.X, (int)pScaled.Y,
                        ((SolidColorBrush)brush).Color, (int)ScaleSize(pen.Thickness));
                }
                lastPoint = p;
                FlushBuffer();
            }
            else if (tool == "shape")
            {
                lastPoint = p;
                InvalidateVisual();
            }
        }

        public void Finish(Point p, string tool, Pen pen, string shape)
        {
            if (tool == "shape")
            {
                Point startScaled = ScalePoint(startPoint);
                Point pScaled = ScalePoint(p);
                DrawShapeToBuffer(startScaled, pScaled, ((SolidColorBrush)pen.Brush).Color, (int)ScaleSize(pen.Thickness), shape);
                FlushBuffer();
            }
            lastPoint = null;
        }

        // ========================================
        // РИСОВАНИЕ
        // ========================================
        private void DrawLineToBuffer(int x0, int y0, int x1, int y1, Color color, int thickness)
        {
            int r = thickness / 2;
            int minX = Math.Max(0, Math.Min(x0, x1) - r);
            int maxX = Math.Min(bufferWidth - 1, Math.Max(x0, x1) + r);
            int minY = Math.Max(0, Math.Min(y0, y1) - r);
            int maxY = Math.Min(bufferHeight - 1, Math.Max(y0, y1) + r);
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy, e2;
            while (true)
            {
                FillCircle(x0, y0, r, color);
                if (x0 == x1 && y0 == y1) break;
                e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
            UpdateDirtyRect(minX, minY, maxX, maxY);
        }

        private void FillCircle(int cx, int cy, int r, Color color)
        {
            if (r <= 0) r = 1;
            int r2 = r * r;
            for (int y = -r; y <= r; y++)
            {
                int dy2 = y * y;
                if (dy2 > r2) continue;
                int maxX = (int)Math.Sqrt(r2 - dy2);
                for (int x = -maxX; x <= maxX; x++)
                {
                    int px = cx + x, py = cy + y;
                    if (px >= 0 && px < bufferWidth && py >= 0 && py < bufferHeight)
                        SetPixel(px, py, color);
                }
            }
        }

        private void DrawBrushStroke(int cx, int cy, Color color, int radius)
        {
            if (radius <= 0) radius = 1;
            int r2 = radius * radius;
            int minX = Math.Max(0, cx - radius);
            int maxX = Math.Min(bufferWidth - 1, cx + radius);
            int minY = Math.Max(0, cy - radius);
            int maxY = Math.Min(bufferHeight - 1, cy + radius);
            for (int y = minY; y <= maxY; y++)
            {
                int dy = y - cy, dy2 = dy * dy;
                if (dy2 > r2) continue;
                int maxDx = (int)Math.Sqrt(r2 - dy2);
                for (int dx = -maxDx; dx <= maxDx; dx++)
                {
                    int x = cx + dx;
                    if (x < minX || x > maxX) continue;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    double alpha = 1.0 - dist / radius;
                    if (alpha > 0)
                        BlendPixel(x, y, color, (byte)(alpha * 255));
                }
            }
            UpdateDirtyRect(minX, minY, maxX, maxY);
        }

        private void BlendPixel(int x, int y, Color src, byte alpha)
        {
            int i = (y * bufferWidth + x) * 4;
            byte dstA = buffer[i + 3];
            if (dstA == 0)
            {
                buffer[i] = src.B;
                buffer[i + 1] = src.G;
                buffer[i + 2] = src.R;
                buffer[i + 3] = alpha;
            }
            else
            {
                double a = alpha / 255.0;
                double inv = 1.0 - a;
                buffer[i] = (byte)(src.B * a + buffer[i] * inv);
                buffer[i + 1] = (byte)(src.G * a + buffer[i + 1] * inv);
                buffer[i + 2] = (byte)(src.R * a + buffer[i + 2] * inv);
                buffer[i + 3] = (byte)Math.Min(255, alpha + dstA);
            }
        }

        private void SetPixel(int x, int y, Color color)
        {
            int i = (y * bufferWidth + x) * 4;
            buffer[i] = color.B;
            buffer[i + 1] = color.G;
            buffer[i + 2] = color.R;
            buffer[i + 3] = color.A;
        }

        private void UpdateDirtyRect(int minX, int minY, int maxX, int maxY)
        {
            var rect = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
            dirtyRect = dirtyRect.IsEmpty ? rect : Rect.Union(dirtyRect, rect);
            bufferDirty = true;
        }

        // ========================================
        // ФИГУРЫ
        // ========================================
        private void DrawShapeToBuffer(Point a, Point b, Color color, int thickness, string shape)
        {
            int x0 = (int)Math.Min(a.X, b.X), y0 = (int)Math.Min(a.Y, b.Y);
            int x1 = (int)Math.Max(a.X, b.X), y1 = (int)Math.Max(a.Y, b.Y);
            int r = thickness / 2;
            int minX = Math.Max(0, x0 - r);
            int maxX = Math.Min(bufferWidth - 1, x1 + r);
            int minY = Math.Max(0, y0 - r);
            int maxY = Math.Min(bufferHeight - 1, y1 + r);
            if (shape == "rectangle") DrawRectangle(x0, y0, x1, y1, color, thickness);
            else if (shape == "oval") DrawEllipse(x0, y0, x1, y1, color, thickness);
            else if (shape == "line") DrawLineToBuffer((int)a.X, (int)a.Y, (int)b.X, (int)b.Y, color, thickness);
            else if (shape == "triangle")
            {
                var mid = new Point((a.X + b.X) / 2, Math.Min(a.Y, b.Y));
                DrawLineToBuffer((int)a.X, (int)a.Y, (int)b.X, (int)b.Y, color, thickness);
                DrawLineToBuffer((int)b.X, (int)b.Y, (int)mid.X, (int)mid.Y, color, thickness);
                DrawLineToBuffer((int)mid.X, (int)mid.Y, (int)a.X, (int)a.Y, color, thickness);
            }
            UpdateDirtyRect(minX, minY, maxX, maxY);
        }

        private void DrawRectangle(int x0, int y0, int x1, int y1, Color color, int thickness)
        {
            if (thickness <= 1)
            {
                DrawLineToBuffer(x0, y0, x1, y0, color, 1);
                DrawLineToBuffer(x1, y0, x1, y1, color, 1);
                DrawLineToBuffer(x1, y1, x0, y1, color, 1);
                DrawLineToBuffer(x0, y1, x0, y0, color, 1);
                return;
            }
            for (int t = 0; t < thickness; t++)
            {
                int offset = t;
                DrawLineToBuffer(x0 + offset, y0 + offset, x1 - offset, y0 + offset, color, 1);
                DrawLineToBuffer(x1 - offset, y0 + offset, x1 - offset, y1 - offset, color, 1);
                DrawLineToBuffer(x1 - offset, y1 - offset, x0 + offset, y1 - offset, color, 1);
                DrawLineToBuffer(x0 + offset, y1 - offset, x0 + offset, y0 + offset, color, 1);
            }
        }

        private void DrawEllipse(int x0, int y0, int x1, int y1, Color color, int thickness)
        {
            int cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
            int rx = (x1 - x0) / 2, ry = (y1 - y0) / 2;
            for (int t = 0; t < thickness; t++)
                DrawEllipseBorder(cx, cy, rx - t, ry - t, color);
        }

        private void DrawEllipseBorder(int cx, int cy, int rx, int ry, Color color)
        {
            if (rx <= 0 || ry <= 0) return;
            int x = 0, y = ry;
            int rx2 = rx * rx, ry2 = ry * ry;
            int p = ry2 - rx2 * ry + (rx2 / 4);
            while (x * ry2 <= y * rx2)
            {
                SetPixel(cx + x, cy + y, color);
                SetPixel(cx - x, cy + y, color);
                SetPixel(cx + x, cy - y, color);
                SetPixel(cx - x, cy - y, color);
                if (p < 0) { x++; p += ry2 * (2 * x + 1); }
                else { x++; y--; p += ry2 * (2 * x + 1) - rx2 * (2 * y + 1); }
            }
            p = (int)(ry2 * (x + 0.5) * (x + 0.5) + rx2 * (y - 1) * (y - 1) - rx2 * ry2);
            while (y >= 0)
            {
                SetPixel(cx + x, cy + y, color);
                SetPixel(cx - x, cy + y, color);
                SetPixel(cx + x, cy - y, color);
                SetPixel(cx - x, cy - y, color);
                if (p > 0) { y--; p -= rx2 * (2 * y + 1); }
                else { x++; y--; p += ry2 * (2 * x + 1) - rx2 * (2 * y + 1); }
            }
        }

        // ========================================
        // ПРЕВЬЮ ФИГУР
        // ========================================
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if (lastPoint.HasValue && ToolManager.Instance?.CurrentTool == "shape")
            {
                var pen = new Pen(Brushes.Gray, ToolManager.Instance.BrushSize) { DashStyle = DashStyles.Dash };
                Geometry geo = null;
                var start = startPoint;
                var end = lastPoint.Value;
                switch (ToolManager.Instance.CurrentShape)
                {
                    case "rectangle": geo = new RectangleGeometry(new Rect(start, end)); break;
                    case "oval": geo = new EllipseGeometry(new Rect(start, end)); break;
                    case "line": geo = new LineGeometry(start, end); break;
                    case "triangle": geo = CreateTriangleGeometry(start, end); break;
                }
                if (geo != null) dc.DrawGeometry(null, pen, geo);
            }
        }

        private Geometry CreateTriangleGeometry(Point a, Point b)
        {
            var mid = new Point((a.X + b.X) / 2, Math.Min(a.Y, b.Y));
            var points = new[] { a, b, mid };
            var figure = new PathFigure(points[0], new[] { new PolyLineSegment(points, true) }, true);
            return new PathGeometry(new[] { figure });
        }

        // ========================================
        // ТЕКСТ, ФОН, ОЧИСТКА
        // ========================================
        public void AddText(Point p, string text, FontFamily font, double size, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;

            // НЕ масштабируем позицию! Она уже в логических координатах
            Point pScaled = ScalePoint(p); // ← ОСТАВЬ, это нужно для буфера
            double scaledSize = size;      // ← УБЕРИ ScaleSize! Шрифт уже правильный

            var ft = new FormattedText(
                text,
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                scaledSize,
                new SolidColorBrush(color),
                96
            );

            int w = (int)Math.Ceiling(ft.Width) + 4;
            int h = (int)Math.Ceiling(ft.Height) + 4;

            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawText(ft, new Point(2, 2));
            }

            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);

            var pixels = new byte[w * h * 4];
            rtb.CopyPixels(pixels, w * 4, 0);

            int px = (int)pScaled.X;
            int py = (int)pScaled.Y;

            int srcX = 0, srcY = 0;
            if (px < 0) { srcX = -px; px = 0; }
            if (py < 0) { srcY = -py; py = 0; }

            int copyW = Math.Min(w - srcX, bufferWidth - px);
            int copyH = Math.Min(h - srcY, bufferHeight - py);

            if (copyW > 0 && copyH > 0)
            {
                for (int y = 0; y < copyH; y++)
                {
                    int srcIdx = ((srcY + y) * w + srcX) * 4;
                    int dstIdx = ((py + y) * bufferWidth + px) * 4;
                    for (int x = 0; x < copyW; x++)
                    {
                        int i = srcIdx + x * 4;
                        int j = dstIdx + x * 4;
                        byte a = pixels[i + 3];
                        if (a > 0)
                        {
                            double alpha = a / 255.0;
                            double inv = 1.0 - alpha;
                            buffer[j] = (byte)(pixels[i] * alpha + buffer[j] * inv);
                            buffer[j + 1] = (byte)(pixels[i + 1] * alpha + buffer[j + 1] * inv);
                            buffer[j + 2] = (byte)(pixels[i + 2] * alpha + buffer[j + 2] * inv);
                            buffer[j + 3] = (byte)Math.Min(255, a + buffer[j + 3]);
                        }
                    }
                }
                UpdateDirtyRect(px, py, px + copyW - 1, py + copyH - 1);
                FlushBuffer();
            }
        }

        public void LoadBackground(string path)
        {
            try
            {
                // 1. Загружаем изображение как BitmapImage
                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.UriSource = new Uri(path, UriKind.Absolute);
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                bitmapImage.Freeze(); // Важно!

                // 2. Убеждаемся, что bitmap существует
                if (bitmap == null || bitmap.PixelWidth != bufferWidth || bitmap.PixelHeight != bufferHeight)
                {
                    EnsureBitmap(); // Пересоздаём bitmap с правильным размером
                }

                // 3. Очищаем буфер (белый фон)
                ClearBuffer();

                // 4. Рендерим изображение в буфер через DrawingVisual + RenderTargetBitmap
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                {
                    dc.DrawImage(bitmapImage, new Rect(0, 0, bufferWidth, bufferHeight));
                }

                var rtb = new RenderTargetBitmap(
                    bufferWidth, bufferHeight,
                    96, 96,
                    PixelFormats.Pbgra32  // ← ВОТ ГЛАВНОЕ ИЗМЕНЕНИЕ!
                );
                rtb.Render(visual);

                // 5. Копируем пиксели в наш буфер
                int stride = bufferWidth * 4;
                var pixels = new byte[stride * bufferHeight];
                rtb.CopyPixels(pixels, stride, 0);

                // Копируем в наш буфер (Bgra32)
                Buffer.BlockCopy(pixels, 0, buffer, 0, buffer.Length);

                // 6. Обновляем
                UpdateDirtyRect(0, 0, bufferWidth - 1, bufferHeight - 1);
                FlushBuffer();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить изображение:\n{ex.Message}", "Ошибка загрузки",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void Clear()
        {
            ClearBuffer();
            FlushBuffer();
        }

        public WriteableBitmap GetBitmap() => bitmap;
    }
}
//DrawingCanvas.cs