using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using System.Collections.Generic;

namespace Grafics
{
    public class MainWindow : Window
    {
        private DrawingCanvas drawingCanvas;
        private ToolManager toolManager;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Title = "Grafics";
            WindowState = WindowState.Maximized;
            Width = 1200;
            Height = 800;

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Content = grid;

            // Меню
            var menu = CreateMenu();
            grid.Children.Add(menu);
            Grid.SetRow(menu, 0);

            // Холст
            var scrollViewer = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            drawingCanvas = new DrawingCanvas
            {
                Width = 4000,
                Height = 3000,
                Background = Brushes.White
            };

            scrollViewer.Content = drawingCanvas;
            grid.Children.Add(scrollViewer);
            Grid.SetRow(scrollViewer, 1);

            // Инструменты — создаём ПОСЛЕ drawingCanvas
            toolManager = new ToolManager(drawingCanvas, this);
        }

        private Menu CreateMenu()
        {
            var menu = new Menu();

            // Файл
            var file = new MenuItem { Header = "Файл" };

            // ИСПРАВЛЕНО: оборачиваем в лямбду, чтобы избежать ошибки с null-делегатом
            file.Items.Add(Item("Сохранить как...", () => toolManager.SaveImage()));
            file.Items.Add(Item("Открыть...", () => toolManager.OpenImage()));
            file.Items.Add(new Separator());
            file.Items.Add(Item("Выход", () => Close()));

            menu.Items.Add(file);

            // Инструменты
            var tools = new MenuItem { Header = "Инструменты" };

            var draw = new MenuItem { Header = "Рисование" };
            draw.Items.Add(Item("Карандаш", () => toolManager.SetTool("pencil")));
            draw.Items.Add(Item("Кисть", () => toolManager.SetTool("brush")));
            tools.Items.Add(draw);

            var shape = new MenuItem { Header = "Фигуры" };
            string[] names = { "Прямоугольник", "Овал", "Линия", "Треугольник" };
            string[] ids = { "rectangle", "oval", "line", "triangle" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                shape.Items.Add(Item(names[i], () =>
                {
                    toolManager.CurrentShape = ids[idx];
                    toolManager.SetTool("shape");
                }));
            }
            tools.Items.Add(shape);

            tools.Items.Add(Item("Текст", () => toolManager.SetTool("text")));
            menu.Items.Add(tools);

            // Настройки
            var settings = new MenuItem { Header = "Настройки" };

            var color = new MenuItem { Header = "Цвет" };
            var colors = new (string name, Color col)[]
            {
                ("Черный", Colors.Black),
                ("Красный", Colors.Red),
                ("Синий", Colors.Blue),
                ("Зелёный", Colors.Green),
                ("Жёлтый", Colors.Yellow),
                ("Фиолетовый", Colors.Purple),
                ("Оранжевый", Colors.Orange)
            };
            foreach (var (name, col) in colors)
            {
                color.Items.Add(Item(name, () => toolManager.SetColor(col)));
            }
            settings.Items.Add(color);

            var size = new MenuItem { Header = "Размер кисти" };
            for (int i = 1; i <= 30; i++)
            {
                int s = i;
                size.Items.Add(Item(s.ToString(), () => toolManager.SetBrushSize(s)));
            }
            settings.Items.Add(size);

            settings.Items.Add(new Separator());
            settings.Items.Add(Item("Очистить холст", () => drawingCanvas.Clear()));
            menu.Items.Add(settings);

            return menu;
        }

        private MenuItem Item(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (s, e) => action();
            return item;
        }
    }
}
//mainWindow.cs