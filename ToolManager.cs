using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Grafics
{
    public class ToolManager
    {   

        private readonly DrawingCanvas canvas;
        private readonly Window window;
        private string tool = "pencil";
        private Color color = Colors.Black;
        private double size = 3;
        private string shape = "rectangle";
        private TextBox textBox;
        public static ToolManager Instance { get; private set; }
        public string CurrentTool => tool;
        public double BrushSize => size;
        public string CurrentShape
        {
            get => shape;
            set => shape = value;
        }
        public ToolManager(DrawingCanvas c, Window w)
        {
            canvas = c;
            window = w;
            Instance = this;
            SetTool("pencil");
            canvas.MouseDown += (s, e) => { if (e.LeftButton == MouseButtonState.Pressed) OnDown(e.GetPosition(canvas)); };
            canvas.MouseMove += (s, e) => { if (e.LeftButton == MouseButtonState.Pressed) OnMove(e.GetPosition(canvas)); };
            canvas.MouseUp += (s, e) => OnUp(e.GetPosition(canvas));
        }
        private Pen Pen => new Pen(new SolidColorBrush(color), size)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        private Brush Brush => new SolidColorBrush(color);
        private void OnDown(Point p)
        {
            if (tool == "text")
            {
                StartText(p);
                return;
            }

            // Только если НЕ текст — начинаем рисование
            if (tool == "pencil" || tool == "brush" || tool == "shape")
            {
                canvas.Start(p, tool, Pen, shape);
            }
        }

        private void OnMove(Point p)
        {
            // Полностью игнорируем движение мыши в режиме текста
            if (tool == "text") return;

            if (tool == "pencil" || tool == "brush")
            {
                canvas.Update(p, tool, Pen, Brush, shape);
            }
            else if (tool == "shape")
            {
                canvas.lastPoint = p;
                canvas.InvalidateVisual(); // Превью фигуры
            }
        }

        private void OnUp(Point p)
        {
            if (tool == "text") return;

            if (tool == "shape")
            {
                canvas.Finish(p, tool, Pen, shape);
            }
            canvas.lastPoint = null;
        }
        public void SetTool(string t)
        {
            if (textBox != null) FinishText();

            tool = t;
            canvas.lastPoint = null;

            if (t != "text")
            {
                canvas.InvalidateVisual(); // Только для фигур
            }
        }
        public void SetColor(Color c) => color = c;
        public void SetBrushSize(double s) => size = s;
        private void StartText(Point p)
        {
            if (textBox != null) FinishText();

            // Масштаб Canvas
            double scale = (canvas.ScaleX + canvas.ScaleY) / 2.0;

            double fs = Math.Max(12, size * 5) * scale;  // ← МАСШТАБИРУЕМ ШРИФТ!

            textBox = new TextBox
            {
                FontSize = fs,
                Foreground = new SolidColorBrush(color),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 300 * scale,           // ← МАСШТАБИРУЕМ ШИРИНУ
                Height = 2 * fs * scale,    // ← МАСШТАБИРУЕМ ВЫСОТУ
                AcceptsReturn = false,
                Cursor = Cursors.IBeam,
                Padding = new Thickness(2 * scale),
                VerticalContentAlignment = VerticalAlignment.Center
            };

            // Применяем масштаб к TextBox
            textBox.RenderTransform = new ScaleTransform(scale, scale);
            textBox.RenderTransformOrigin = new Point(0, 0);

            // Позиционируем в ЛОГИЧЕСКИХ координатах
            Canvas.SetLeft(textBox, p.X);
            Canvas.SetTop(textBox, p.Y);

            canvas.Children.Add(textBox);

            // Принудительно обновляем
            canvas.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);

            textBox.Focus();
            Keyboard.Focus(textBox);  // ← ВАЖНО!
            textBox.SelectAll();
        }


            private void OnCanvasClickWhileText(object sender, MouseButtonEventArgs e)
        {
            if (textBox != null && !textBox.IsKeyboardFocused)
            {
                FinishText();
                ToolManager.Instance.SetTool("pencil");
            }
            canvas.MouseLeftButtonDown -= OnCanvasClickWhileText;
        }

        private void FinishText()
        {
            if (textBox == null) return;
            string txt = textBox.Text.Trim();
            if (!string.IsNullOrEmpty(txt))
            {
                double left = Canvas.GetLeft(textBox);
                double top = Canvas.GetTop(textBox);
                var p = new Point(left, top);
                canvas.AddText(p, txt, textBox.FontFamily, textBox.FontSize, color);
            }

            if (textBox.Tag is MouseButtonEventHandler handler)
                canvas.MouseLeftButtonDown -= handler;

            canvas.Children.Remove(textBox);
            textBox = null;

        }
        private void CancelText()
        {
            if (textBox == null) return;
            if (textBox.Tag is MouseButtonEventHandler handler)
                canvas.MouseLeftButtonDown -= handler;
            canvas.Children.Remove(textBox);
            textBox = null;

        }


        public void SaveImage()
        {
            var dlg = new SaveFileDialog { Filter = "PNG|*.png" };
            if (dlg.ShowDialog() == true)
                ImageHelper.Save(canvas.GetBitmap(), dlg.FileName);
        }
        public void OpenImage()
        {
            var dlg = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
            if (dlg.ShowDialog() == true)
                canvas.LoadBackground(dlg.FileName);
        }
    }
}
//Toolmanager.cs