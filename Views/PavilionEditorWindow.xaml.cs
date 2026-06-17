using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.EntityFrameworkCore;
using ExpoPlanner.Models;
using ExpoPlanner.Data;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using System.IO;
using netDxf;
using System.Windows.Media.Imaging;

namespace ExpoPlanner.Views
{
    public partial class PavilionEditorWindow : Window
    {
        private AppDbContext _context;
        private Pavilion _currentPavilion;
        private User _currentUser;

        private List<Rectangle> standRectangles = new List<Rectangle>();
        private List<Rectangle> columnRectangles = new List<Rectangle>();
        private List<Rectangle> exitRectangles = new List<Rectangle>();
        private List<Rectangle> facilityRectangles = new List<Rectangle>();
        private List<Ellipse> connectionPointEllipses = new List<Ellipse>();

        private List<Stand> stands = new List<Stand>();
        private List<Column> columns = new List<Column>();
        private List<Exit> exits = new List<Exit>();
        private List<ConnectionPoint> connectionPoints = new List<ConnectionPoint>();
        private List<FacilityElement> facilityElements = new List<FacilityElement>();

        private Rectangle selectedRectangle = null;
        private Ellipse selectedEllipse = null;
        private Stand selectedStand = null;
        private Column selectedColumn = null;
        private Exit selectedExit = null;
        private ConnectionPoint selectedConnectionPoint = null;
        private FacilityElement selectedFacility = null;

        private bool isDragging = false;
        private bool isDraggingPoint = false;
        private Point dragStartPoint;
        private double dragStartX, dragStartY;

        private double zoom = 1.0;
        private double minZoom = 1.0;
        private double maxZoom = 2.5;
        private const double MetersToPixels = 10.0;

        // Для интерактивного изменения размера и поворота
        private bool isResizing = false;
        private bool isRotating = false;
        private string resizeDirection = "";
        private Point resizeStartPoint;
        private double originalLeft, originalTop, originalWidth, originalHeight;
        private decimal originalRotation;
        private FrameworkElement resizeAdorner = null;
        private Ellipse rotateHandle = null;
        private List<Rectangle> resizeHandles = new List<Rectangle>();
        private double currentRotateAngle = 0;

        public PavilionEditorWindow(Pavilion pavilion, AppDbContext context, User user)
        {
            InitializeComponent();
            _currentPavilion = pavilion;
            _context = context;
            _currentUser = user;

            Title = $"Редактор павильона - {pavilion.Name}";

            LoadData();
            LoadParticipantsToComboBox();
            InitializeColorComboBox();
            InitializeConnectionPointTypeComboBox();
            DrawAllObjects();
            UpdateZoomDisplay();

            // Центрируем содержимое после загрузки
            Loaded += (s, e) => ZoomFit_Click(null, null);
        }

        private void LoadData()
        {
            stands = _context.Stands
                .Where(s => s.PavilionId == _currentPavilion.PavilionId)
                .ToList();

            columns = _context.Columns
                .Where(c => c.PavilionId == _currentPavilion.PavilionId)
                .ToList();

            exits = _context.Exits
                .Where(e => e.PavilionId == _currentPavilion.PavilionId)
                .ToList();

            connectionPoints = _context.ConnectionPoints
                .Where(cp => cp.PavilionId == _currentPavilion.PavilionId)
                .ToList();

            facilityElements = _context.FacilityElements
                .Where(f => f.PavilionId == _currentPavilion.PavilionId)
                .ToList();
        }

        private void LoadParticipantsToComboBox()
        {
            var participants = _context.Participants.ToList();
            cmbParticipant.Items.Clear();

            cmbParticipant.Items.Add(new ComboBoxItem { Content = "(не выбран)", Tag = null });

            foreach (var p in participants)
            {
                cmbParticipant.Items.Add(p);
            }

            cmbParticipant.DisplayMemberPath = "Name";
            cmbParticipant.SelectedValuePath = "ParticipantId";

            cmbParticipant.KeyUp += (s, e) =>
            {
                var combo = s as ComboBox;
                if (combo == null) return;

                var text = combo.Text;
                combo.Items.Clear();

                combo.Items.Add(new ComboBoxItem { Content = "(не выбран)", Tag = null });

                var filtered = _context.Participants
                    .Where(p => p.Name.Contains(text) || string.IsNullOrEmpty(text))
                    .ToList();

                foreach (var p in filtered)
                {
                    combo.Items.Add(p);
                }

                combo.IsDropDownOpen = true;
            };
        }

        private void InitializeColorComboBox()
        {
            cmbFacilityColor.Items.Clear();
            var colors = new Dictionary<string, string>
            {
                { "Синий", "#3498DB" },
                { "Оранжевый", "#E67E22" },
                { "Серый", "#95A5A6" },
                { "Зелёный", "#27AE60" },
                { "Красный", "#E74C3C" },
                { "Фиолетовый", "#9B59B6" },
                { "Голубой", "#1ABC9C" },
                { "Розовый", "#E84393" }
            };
            foreach (var color in colors)
            {
                var item = new ComboBoxItem { Content = color.Key, Tag = color.Value };
                cmbFacilityColor.Items.Add(item);
            }
            cmbFacilityColor.SelectedIndex = 0;
        }

        private void InitializeConnectionPointTypeComboBox()
        {
            cmbConnectionPointType.Items.Clear();
            cmbConnectionPointType.Items.Add(new ComboBoxItem { Content = "⚡ Электричество", Tag = "Electricity" });
            cmbConnectionPointType.Items.Add(new ComboBoxItem { Content = "💧 Вода", Tag = "Water" });
            cmbConnectionPointType.Items.Add(new ComboBoxItem { Content = "🌐 Интернет", Tag = "Internet" });
            cmbConnectionPointType.SelectedIndex = 0;
        }

        private void DrawAllObjects()
        {
            mainCanvas.Children.Clear();
            standRectangles.Clear();
            columnRectangles.Clear();
            exitRectangles.Clear();
            facilityRectangles.Clear();
            connectionPointEllipses.Clear();

            DrawGrid();
            DrawPavilionBorder();

            foreach (var column in columns) DrawColumn(column);
            foreach (var exit in exits) DrawExit(exit);
            foreach (var point in connectionPoints) DrawConnectionPoint(point);
            foreach (var facility in facilityElements) DrawFacilityElement(facility);
            foreach (var stand in stands) DrawStand(stand);

            HideSelectionAdorner();
        }

        private void DrawGrid()
        {
            double pavilionWidth = (double)_currentPavilion.Width * MetersToPixels;
            double pavilionHeight = (double)_currentPavilion.Height * MetersToPixels;

            for (double x = 0; x <= pavilionWidth; x += MetersToPixels)
            {
                Line line = new Line { X1 = x, Y1 = 0, X2 = x, Y2 = pavilionHeight, Stroke = Brushes.LightGray, StrokeThickness = 0.5 };
                mainCanvas.Children.Add(line);
            }

            for (double y = 0; y <= pavilionHeight; y += MetersToPixels)
            {
                Line line = new Line { X1 = 0, Y1 = y, X2 = pavilionWidth, Y2 = y, Stroke = Brushes.LightGray, StrokeThickness = 0.5 };
                mainCanvas.Children.Add(line);
            }
        }

        private void DrawPavilionBorder()
        {
            double width = (double)_currentPavilion.Width * MetersToPixels;
            double height = (double)_currentPavilion.Height * MetersToPixels;

            Rectangle border = new Rectangle { Width = width, Height = height, Stroke = Brushes.Black, StrokeThickness = 2, Fill = Brushes.Transparent };
            Canvas.SetLeft(border, 0);
            Canvas.SetTop(border, 0);
            mainCanvas.Children.Add(border);

            mainCanvas.Width = width;
            mainCanvas.Height = height;
        }

        private void DrawStand(Stand stand)
        {
            double width = (double)stand.Width * MetersToPixels;
            double height = (double)stand.Height * MetersToPixels;
            double left = (double)stand.X * MetersToPixels;
            double top = (double)stand.Y * MetersToPixels;

            bool overlapsColumn = DoesElementOverlapColumns(left, top, width, height);

            Brush fillBrush;
            if (overlapsColumn)
                fillBrush = Brushes.LightCoral;
            else if (stand.ParticipantId.HasValue)
                fillBrush = Brushes.LightGreen;
            else
                fillBrush = Brushes.LightBlue;

            Rectangle rect = new Rectangle
            {
                Width = width,
                Height = height,
                Fill = fillBrush,
                Stroke = overlapsColumn ? Brushes.Red : Brushes.DarkBlue,
                StrokeThickness = overlapsColumn ? 2 : 1.5,
                Tag = stand,
                Cursor = Cursors.Hand
            };

            Canvas.SetLeft(rect, left);
            Canvas.SetTop(rect, top);
            rect.RenderTransformOrigin = new Point(0.5, 0.5);
            rect.RenderTransform = new RotateTransform((double)stand.Rotation);

            mainCanvas.Children.Add(rect);
            standRectangles.Add(rect);

            double textWidth = 0;
            double textHeight = 0;

            if (stand.ParticipantId.HasValue)
            {
                var participant = _context.Participants.FirstOrDefault(p => p.ParticipantId == stand.ParticipantId);
                if (participant != null)
                {
                    TextBlock text = new TextBlock
                    {
                        Text = participant.Name.Length > 15 ? participant.Name.Substring(0, 12) + "..." : participant.Name,
                        FontSize = 10,
                        Foreground = Brushes.Black,
                        Background = Brushes.WhiteSmoke,
                        Padding = new Thickness(2)
                    };

                    text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    textWidth = text.DesiredSize.Width;
                    textHeight = text.DesiredSize.Height;

                    Canvas.SetLeft(text, left + width / 2 - textWidth / 2);
                    Canvas.SetTop(text, top + height / 2 - textHeight / 2);
                    mainCanvas.Children.Add(text);
                }
            }

            double iconSize = 12;
            double iconsTotalWidth = 0;
            if (stand.NeedElectricity) iconsTotalWidth += iconSize + 2;
            if (stand.NeedWater) iconsTotalWidth += iconSize + 2;
            if (stand.NeedInternet) iconsTotalWidth += iconSize + 2;
            if (iconsTotalWidth > 0) iconsTotalWidth -= 2;

            double startX = left + width / 2 - iconsTotalWidth / 2;
            double startY;

            if (stand.ParticipantId.HasValue && textHeight > 0)
            {
                startY = top + height / 2 - textHeight / 2 + textHeight + 2;
            }
            else
            {
                startY = top + height / 2 - iconSize / 2;
            }

            if (stand.NeedElectricity)
            {
                Ellipse icon = new Ellipse { Width = iconSize, Height = iconSize, Fill = Brushes.Gold, Stroke = Brushes.Orange, StrokeThickness = 1 };
                Canvas.SetLeft(icon, startX);
                Canvas.SetTop(icon, startY);
                mainCanvas.Children.Add(icon);

                TextBlock iconText = new TextBlock { Text = "⚡", FontSize = 8, Foreground = Brushes.Black, FontWeight = FontWeights.Bold };
                Canvas.SetLeft(iconText, startX + 2);
                Canvas.SetTop(iconText, startY + 2);
                mainCanvas.Children.Add(iconText);

                startX += iconSize + 2;
            }
            if (stand.NeedWater)
            {
                Ellipse icon = new Ellipse { Width = iconSize, Height = iconSize, Fill = Brushes.DodgerBlue, Stroke = Brushes.DarkBlue, StrokeThickness = 1 };
                Canvas.SetLeft(icon, startX);
                Canvas.SetTop(icon, startY);
                mainCanvas.Children.Add(icon);

                TextBlock iconText = new TextBlock { Text = "💧", FontSize = 8, Foreground = Brushes.Black, FontWeight = FontWeights.Bold };
                Canvas.SetLeft(iconText, startX + 2);
                Canvas.SetTop(iconText, startY + 2);
                mainCanvas.Children.Add(iconText);

                startX += iconSize + 2;
            }
            if (stand.NeedInternet)
            {
                Ellipse icon = new Ellipse { Width = iconSize, Height = iconSize, Fill = Brushes.LimeGreen, Stroke = Brushes.DarkGreen, StrokeThickness = 1 };
                Canvas.SetLeft(icon, startX);
                Canvas.SetTop(icon, startY);
                mainCanvas.Children.Add(icon);

                TextBlock iconText = new TextBlock { Text = "🌐", FontSize = 8, Foreground = Brushes.Black, FontWeight = FontWeights.Bold };
                Canvas.SetLeft(iconText, startX + 2);
                Canvas.SetTop(iconText, startY + 2);
                mainCanvas.Children.Add(iconText);
            }
        }

        private void DrawColumn(Column column)
        {
            double width = (double)column.Width * MetersToPixels;
            double height = (double)column.Height * MetersToPixels;
            double left = (double)column.X * MetersToPixels;
            double top = (double)column.Y * MetersToPixels;

            Rectangle rect = new Rectangle
            {
                Width = width,
                Height = height,
                Fill = new SolidColorBrush(Color.FromRgb(150, 150, 150)),
                Stroke = Brushes.DarkGray,
                StrokeThickness = 1,
                Tag = column,
                Cursor = Cursors.Hand
            };

            Canvas.SetLeft(rect, left);
            Canvas.SetTop(rect, top);
            mainCanvas.Children.Add(rect);
            columnRectangles.Add(rect);
        }

        private void DrawExit(Exit exit)
        {
            double width = (double)exit.Width * MetersToPixels;
            double height = (double)exit.Height * MetersToPixels;
            double left = (double)exit.X * MetersToPixels;
            double top = (double)exit.Y * MetersToPixels;

            Brush fillBrush;
            Brush strokeBrush;

            if (exit.Type == "FireExit")
            {
                fillBrush = Brushes.LightGreen;
                strokeBrush = Brushes.Green;
            }
            else
            {
                fillBrush = Brushes.LightCyan;
                strokeBrush = Brushes.Teal;
            }

            Rectangle rect = new Rectangle
            {
                Width = width,
                Height = height,
                Fill = fillBrush,
                Stroke = strokeBrush,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 },
                Tag = exit,
                Cursor = Cursors.Hand
            };

            Canvas.SetLeft(rect, left);
            Canvas.SetTop(rect, top);
            rect.RenderTransformOrigin = new Point(0.5, 0.5);
            rect.RenderTransform = new RotateTransform((double)exit.Rotation);

            mainCanvas.Children.Add(rect);
            exitRectangles.Add(rect);
        }

        private void DrawConnectionPoint(ConnectionPoint point)
        {
            double size = 14;
            double left = (double)point.X * MetersToPixels - size / 2;
            double top = (double)point.Y * MetersToPixels - size / 2;

            Brush fillBrush;
            string iconText = "";

            switch (point.Type)
            {
                case "Electricity":
                    fillBrush = Brushes.Gold;
                    iconText = "⚡";
                    break;
                case "Water":
                    fillBrush = Brushes.DodgerBlue;
                    iconText = "💧";
                    break;
                case "Internet":
                    fillBrush = Brushes.LimeGreen;
                    iconText = "🌐";
                    break;
                default:
                    fillBrush = Brushes.Gray;
                    iconText = "?";
                    break;
            }

            Ellipse ellipse = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = fillBrush,
                Stroke = Brushes.Black,
                StrokeThickness = 1.5,
                Tag = point,
                Cursor = Cursors.Hand
            };

            Canvas.SetLeft(ellipse, left);
            Canvas.SetTop(ellipse, top);
            mainCanvas.Children.Add(ellipse);
            connectionPointEllipses.Add(ellipse);

            TextBlock icon = new TextBlock
            {
                Text = iconText,
                FontSize = 9,
                Foreground = Brushes.Black,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(icon, left + 2);
            Canvas.SetTop(icon, top + 2);
            mainCanvas.Children.Add(icon);
        }

        private void DrawFacilityElement(FacilityElement facility)
        {
            double width = (double)facility.Width * MetersToPixels;
            double height = (double)facility.Height * MetersToPixels;
            double left = (double)facility.X * MetersToPixels;
            double top = (double)facility.Y * MetersToPixels;
            double rotation = (double)facility.Rotation;

            Brush fillBrush;
            try
            {
                fillBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(facility.Color));
            }
            catch
            {
                fillBrush = Brushes.LightGray;
            }

            Rectangle rect = new Rectangle
            {
                Width = width,
                Height = height,
                Fill = fillBrush,
                Stroke = Brushes.DarkGray,
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 3, 2 },
                Tag = facility,
                Cursor = Cursors.Hand
            };

            Canvas.SetLeft(rect, left);
            Canvas.SetTop(rect, top);
            rect.RenderTransformOrigin = new Point(0.5, 0.5);
            rect.RenderTransform = new RotateTransform(rotation);

            mainCanvas.Children.Add(rect);
            facilityRectangles.Add(rect);

            TextBlock text = new TextBlock
            {
                Text = facility.Name,
                FontSize = 9,
                Foreground = Brushes.Black,
                Background = Brushes.WhiteSmoke,
                Padding = new Thickness(2)
            };

            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double textWidth = text.DesiredSize.Width;
            double textHeight = text.DesiredSize.Height;

            Canvas.SetLeft(text, left + width / 2 - textWidth / 2);
            Canvas.SetTop(text, top + height / 2 - textHeight / 2);
            mainCanvas.Children.Add(text);
        }

        private bool DoesElementOverlapColumns(double left, double top, double width, double height)
        {
            foreach (var column in columns)
            {
                double colLeft = (double)column.X * MetersToPixels;
                double colTop = (double)column.Y * MetersToPixels;
                double colWidth = (double)column.Width * MetersToPixels;
                double colHeight = (double)column.Height * MetersToPixels;

                if (left < colLeft + colWidth && left + width > colLeft && top < colTop + colHeight && top + height > colTop)
                    return true;
            }
            return false;
        }

        private void HighlightSelectedObject()
        {
            foreach (var rect in standRectangles)
            {
                rect.StrokeThickness = 1.5;
                rect.Stroke = Brushes.DarkBlue;
            }
            foreach (var rect in columnRectangles)
            {
                rect.StrokeThickness = 1;
                rect.Stroke = Brushes.DarkGray;
            }
            foreach (var rect in exitRectangles)
            {
                rect.StrokeThickness = 2;
                if (rect.Tag is Exit exit)
                {
                    rect.Stroke = exit.Type == "FireExit" ? Brushes.Green : Brushes.Teal;
                }
            }
            foreach (var rect in facilityRectangles)
            {
                rect.StrokeThickness = 1.5;
                rect.Stroke = Brushes.DarkGray;
            }
            foreach (var ellipse in connectionPointEllipses)
            {
                ellipse.StrokeThickness = 1.5;
                ellipse.Stroke = Brushes.Black;
            }

            // Показываем маркеры только для стендов, колонн и элементов (не для проходов и точек подключения)
            if (selectedRectangle != null && selectedExit == null && selectedConnectionPoint == null)
            {
                selectedRectangle.StrokeThickness = 3;
                selectedRectangle.Stroke = Brushes.Orange;
                ShowSelectionAdorner();
            }
            if (selectedEllipse != null)
            {
                selectedEllipse.StrokeThickness = 3;
                selectedEllipse.Stroke = Brushes.Orange;
            }
        }

        private void UpdatePropertiesPanel()
        {
            standProperties.Visibility = Visibility.Collapsed;
            columnProperties.Visibility = Visibility.Collapsed;
            exitProperties.Visibility = Visibility.Collapsed;
            facilityProperties.Visibility = Visibility.Collapsed;
            connectionPointProperties.Visibility = Visibility.Collapsed;
            btnApplyProperties.IsEnabled = false;

            if (selectedStand != null)
            {
                standProperties.Visibility = Visibility.Visible;
                txtStandWidth.Text = Math.Round(selectedStand.Width, 1).ToString();
                txtStandHeight.Text = Math.Round(selectedStand.Height, 1).ToString();
                txtStandRotation.Text = Math.Round(selectedStand.Rotation, 1).ToString();

                chkElectricity.IsChecked = selectedStand.NeedElectricity;
                chkWater.IsChecked = selectedStand.NeedWater;
                chkInternet.IsChecked = selectedStand.NeedInternet;

                if (selectedStand.ParticipantId.HasValue)
                {
                    foreach (var item in cmbParticipant.Items)
                    {
                        if (item is Participant p && p.ParticipantId == selectedStand.ParticipantId.Value)
                        {
                            cmbParticipant.SelectedItem = item;
                            break;
                        }
                    }
                }
                else
                {
                    cmbParticipant.SelectedIndex = 0;
                }

                txtSelectedInfo.Text = $"Стенд\nРазмер: {Math.Round(selectedStand.Width, 1)}×{Math.Round(selectedStand.Height, 1)} м\nПоворот: {Math.Round(selectedStand.Rotation, 1)}°";
                btnApplyProperties.IsEnabled = true;
            }
            else if (selectedColumn != null)
            {
                columnProperties.Visibility = Visibility.Visible;
                txtColumnWidth.Text = Math.Round(selectedColumn.Width, 1).ToString();
                txtColumnHeight.Text = Math.Round(selectedColumn.Height, 1).ToString();
                txtSelectedInfo.Text = $"Колонна\nРазмер: {Math.Round(selectedColumn.Width, 1)}×{Math.Round(selectedColumn.Height, 1)} м";
                btnApplyProperties.IsEnabled = true;
            }
            else if (selectedExit != null)
            {
                exitProperties.Visibility = Visibility.Visible;

                foreach (ComboBoxItem item in cmbExitType.Items)
                {
                    if (item.Tag.ToString() == selectedExit.Type)
                    {
                        cmbExitType.SelectedItem = item;
                        break;
                    }
                }

                txtExitRotation.Text = Math.Round(selectedExit.Rotation, 1).ToString();

                txtSelectedInfo.Text = selectedExit.Type == "FireExit" ? "Пожарный выход" : "Обычный проход";
                btnApplyProperties.IsEnabled = true;
            }
            else if (selectedConnectionPoint != null)
            {
                connectionPointProperties.Visibility = Visibility.Visible;

                foreach (ComboBoxItem item in cmbConnectionPointType.Items)
                {
                    if (item.Tag.ToString() == selectedConnectionPoint.Type)
                    {
                        cmbConnectionPointType.SelectedItem = item;
                        break;
                    }
                }

                txtSelectedInfo.Text = $"Точка подключения\nТип: {GetPointTypeName(selectedConnectionPoint.Type)}";
                btnApplyProperties.IsEnabled = true;
            }
            else if (selectedFacility != null)
            {
                facilityProperties.Visibility = Visibility.Visible;
                txtFacilityName.Text = selectedFacility.Name;
                txtFacilityWidth.Text = Math.Round(selectedFacility.Width, 1).ToString();
                txtFacilityHeight.Text = Math.Round(selectedFacility.Height, 1).ToString();
                txtFacilityRotation.Text = Math.Round(selectedFacility.Rotation, 1).ToString();

                foreach (ComboBoxItem item in cmbFacilityColor.Items)
                {
                    if (item.Tag.ToString() == selectedFacility.Color)
                    {
                        cmbFacilityColor.SelectedItem = item;
                        break;
                    }
                }

                txtSelectedInfo.Text = $"Элемент: {selectedFacility.Name}\nРазмер: {Math.Round(selectedFacility.Width, 1)}×{Math.Round(selectedFacility.Height, 1)} м\nПоворот: {Math.Round(selectedFacility.Rotation, 1)}°";
                btnApplyProperties.IsEnabled = true;
            }
            else
            {
                txtSelectedInfo.Text = "Ничего не выбрано\nКликните на объект для редактирования";
            }
        }

        private string GetPointTypeName(string type)
        {
            switch (type)
            {
                case "Electricity": return "Электричество";
                case "Water": return "Вода";
                case "Internet": return "Интернет";
                default: return type;
            }
        }

        private void ClearSelection()
        {
            selectedRectangle = null;
            selectedEllipse = null;
            selectedStand = null;
            selectedColumn = null;
            selectedExit = null;
            selectedConnectionPoint = null;
            selectedFacility = null;
            HideSelectionAdorner();
            HighlightSelectedObject();
            UpdatePropertiesPanel();
        }

        private void ApplyProperties_Click(object sender, RoutedEventArgs e)
        {
            if (selectedStand != null)
            {
                var oldWidth = selectedStand.Width;
                var oldHeight = selectedStand.Height;
                var oldX = selectedStand.X;
                var oldY = selectedStand.Y;

                if (decimal.TryParse(txtStandWidth.Text, out decimal newWidth) && newWidth > 0)
                    selectedStand.Width = newWidth;
                if (decimal.TryParse(txtStandHeight.Text, out decimal newHeight) && newHeight > 0)
                    selectedStand.Height = newHeight;
                if (decimal.TryParse(txtStandRotation.Text, out decimal newRotation))
                    selectedStand.Rotation = newRotation;

                double left = (double)selectedStand.X * MetersToPixels;
                double top = (double)selectedStand.Y * MetersToPixels;
                double width = (double)selectedStand.Width * MetersToPixels;
                double height = (double)selectedStand.Height * MetersToPixels;

                if (DoesElementOverlapColumns(left, top, width, height))
                {
                    MessageBox.Show("Невозможно изменить размер стенда — он будет пересекаться с колонной.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    selectedStand.Width = oldWidth;
                    selectedStand.Height = oldHeight;
                    selectedStand.X = oldX;
                    selectedStand.Y = oldY;
                    return;
                }

                if (cmbParticipant.SelectedItem is Participant selectedParticipant)
                    selectedStand.ParticipantId = selectedParticipant.ParticipantId;
                else
                    selectedStand.ParticipantId = null;

                selectedStand.NeedElectricity = chkElectricity.IsChecked == true;
                selectedStand.NeedWater = chkWater.IsChecked == true;
                selectedStand.NeedInternet = chkInternet.IsChecked == true;
            }
            else if (selectedColumn != null)
            {
                if (decimal.TryParse(txtColumnWidth.Text, out decimal newWidth) && newWidth > 0)
                    selectedColumn.Width = newWidth;
                if (decimal.TryParse(txtColumnHeight.Text, out decimal newHeight) && newHeight > 0)
                    selectedColumn.Height = newHeight;
            }
            else if (selectedExit != null)
            {
                if (cmbExitType.SelectedItem is ComboBoxItem typeItem)
                    selectedExit.Type = typeItem.Tag.ToString();
                if (decimal.TryParse(txtExitRotation.Text, out decimal rotation))
                    selectedExit.Rotation = rotation;
            }
            else if (selectedConnectionPoint != null)
            {
                if (cmbConnectionPointType.SelectedItem is ComboBoxItem typeItem)
                    selectedConnectionPoint.Type = typeItem.Tag.ToString();
            }
            else if (selectedFacility != null)
            {
                selectedFacility.Name = txtFacilityName.Text;
                if (decimal.TryParse(txtFacilityWidth.Text, out decimal width) && width > 0)
                    selectedFacility.Width = width;
                if (decimal.TryParse(txtFacilityHeight.Text, out decimal height) && height > 0)
                    selectedFacility.Height = height;
                if (decimal.TryParse(txtFacilityRotation.Text, out decimal rotation))
                    selectedFacility.Rotation = rotation;
                if (cmbFacilityColor.SelectedItem is ComboBoxItem colorItem)
                    selectedFacility.Color = colorItem.Tag.ToString();
            }

            DrawAllObjects();
            ClearSelection();
        }

        private void DeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            if (selectedStand != null)
            {
                stands.Remove(selectedStand);
                _context.Stands.Remove(selectedStand);
            }
            else if (selectedColumn != null)
            {
                columns.Remove(selectedColumn);
                _context.Columns.Remove(selectedColumn);
            }
            else if (selectedExit != null)
            {
                exits.Remove(selectedExit);
                _context.Exits.Remove(selectedExit);
            }
            else if (selectedConnectionPoint != null)
            {
                connectionPoints.Remove(selectedConnectionPoint);
                _context.ConnectionPoints.Remove(selectedConnectionPoint);
            }
            else if (selectedFacility != null)
            {
                facilityElements.Remove(selectedFacility);
                _context.FacilityElements.Remove(selectedFacility);
            }

            DrawAllObjects();
            ClearSelection();
        }

        private void AddStand_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new StandSizeDialog();
            if (dialog.ShowDialog() == true)
            {
                double startX = 10;
                double startY = 10;
                double widthPx = (double)dialog.StandWidth * MetersToPixels;
                double heightPx = (double)dialog.StandHeight * MetersToPixels;

                if (DoesElementOverlapColumns(startX, startY, widthPx, heightPx))
                {
                    MessageBox.Show("Невозможно разместить стенд в этом месте. Он пересекается с колонной.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Stand newStand = new Stand
                {
                    PavilionId = _currentPavilion.PavilionId,
                    Width = dialog.StandWidth,
                    Height = dialog.StandHeight,
                    X = (decimal)(startX / MetersToPixels),
                    Y = (decimal)(startY / MetersToPixels),
                    Rotation = 0,
                    ParticipantId = null
                };

                stands.Add(newStand);
                _context.Stands.Add(newStand);
                DrawAllObjects();
            }
        }

        private void AddColumn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ColumnSizeDialog();
            if (dialog.ShowDialog() == true)
            {
                Column newColumn = new Column
                {
                    PavilionId = _currentPavilion.PavilionId,
                    Width = dialog.ColumnWidth,
                    Height = dialog.ColumnHeight,
                    X = 10,
                    Y = 10
                };

                columns.Add(newColumn);
                _context.Columns.Add(newColumn);
                DrawAllObjects();
            }
        }

        private void AddPassage_Click(object sender, RoutedEventArgs e) => AddExitOfType("Regular");
        private void AddFireExit_Click(object sender, RoutedEventArgs e) => AddExitOfType("FireExit");

        private void AddExitOfType(string type)
        {
            Exit newExit = new Exit
            {
                PavilionId = _currentPavilion.PavilionId,
                Type = type,
                X = 20,
                Y = 20,
                Width = 2,
                Height = 1,
                Rotation = 0
            };

            exits.Add(newExit);
            _context.Exits.Add(newExit);
            DrawAllObjects();
        }

        private void AddElectricity_Click(object sender, RoutedEventArgs e) => AddConnectionPoint("Electricity");
        private void AddWater_Click(object sender, RoutedEventArgs e) => AddConnectionPoint("Water");
        private void AddInternet_Click(object sender, RoutedEventArgs e) => AddConnectionPoint("Internet");

        private void AddConnectionPoint(string type)
        {
            ConnectionPoint newPoint = new ConnectionPoint
            {
                PavilionId = _currentPavilion.PavilionId,
                Type = type,
                X = 20,
                Y = 20
            };
            connectionPoints.Add(newPoint);
            _context.ConnectionPoints.Add(newPoint);
            DrawAllObjects();
        }

        private void AddFacility_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new FacilityDialogWindow();
            if (dialog.ShowDialog() == true)
            {
                var element = new FacilityElement
                {
                    PavilionId = _currentPavilion.PavilionId,
                    Name = dialog.ElementName,
                    X = 20,
                    Y = 20,
                    Width = dialog.ElementWidth,
                    Height = dialog.ElementHeight,
                    Color = dialog.ElementColor,
                    Rotation = 0
                };
                facilityElements.Add(element);
                _context.FacilityElements.Add(element);
                DrawAllObjects();
            }
        }

        private void ResizePavilion_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PavilionResizeDialog(_currentPavilion.Width, _currentPavilion.Height);
            if (dialog.ShowDialog() == true)
            {
                decimal oldWidth = _currentPavilion.Width;
                decimal oldHeight = _currentPavilion.Height;

                _currentPavilion.Width = dialog.NewWidth;
                _currentPavilion.Height = dialog.NewHeight;

                double newWidthPx = (double)_currentPavilion.Width * MetersToPixels;
                double newHeightPx = (double)_currentPavilion.Height * MetersToPixels;

                bool hasOverflow = false;

                foreach (var stand in stands)
                {
                    double right = (double)stand.X * MetersToPixels + (double)stand.Width * MetersToPixels;
                    double bottom = (double)stand.Y * MetersToPixels + (double)stand.Height * MetersToPixels;

                    if (right > newWidthPx || bottom > newHeightPx)
                    {
                        hasOverflow = true;
                        break;
                    }
                }

                foreach (var column in columns)
                {
                    double right = (double)column.X * MetersToPixels + (double)column.Width * MetersToPixels;
                    double bottom = (double)column.Y * MetersToPixels + (double)column.Height * MetersToPixels;

                    if (right > newWidthPx || bottom > newHeightPx)
                    {
                        hasOverflow = true;
                        break;
                    }
                }

                foreach (var exit in exits)
                {
                    double right = (double)exit.X * MetersToPixels + (double)exit.Width * MetersToPixels;
                    double bottom = (double)exit.Y * MetersToPixels + (double)exit.Height * MetersToPixels;

                    if (right > newWidthPx || bottom > newHeightPx)
                    {
                        hasOverflow = true;
                        break;
                    }
                }

                foreach (var point in connectionPoints)
                {
                    double x = (double)point.X * MetersToPixels;
                    double y = (double)point.Y * MetersToPixels;

                    if (x > newWidthPx || y > newHeightPx)
                    {
                        hasOverflow = true;
                        break;
                    }
                }

                foreach (var facility in facilityElements)
                {
                    double right = (double)facility.X * MetersToPixels + (double)facility.Width * MetersToPixels;
                    double bottom = (double)facility.Y * MetersToPixels + (double)facility.Height * MetersToPixels;

                    if (right > newWidthPx || bottom > newHeightPx)
                    {
                        hasOverflow = true;
                        break;
                    }
                }

                if (hasOverflow)
                {
                    MessageBox.Show("Невозможно изменить размер павильона — некоторые объекты выходят за новые границы.\nСначала переместите их или удалите.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    _currentPavilion.Width = oldWidth;
                    _currentPavilion.Height = oldHeight;
                    return;
                }

                DrawAllObjects();

                zoom = 1.0;
                ApplyZoom();
                ZoomFit_Click(null, null);

                MessageBox.Show($"Размер павильона изменён на {_currentPavilion.Width}×{_currentPavilion.Height} м",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private Ellipse FindEllipseAtPoint(Point point)
        {
            foreach (var ellipse in connectionPointEllipses)
            {
                double left = Canvas.GetLeft(ellipse);
                double top = Canvas.GetTop(ellipse);
                if (point.X >= left && point.X <= left + ellipse.Width && point.Y >= top && point.Y <= top + ellipse.Height)
                    return ellipse;
            }
            return null;
        }

        private Rectangle FindRectangleAtPoint(Point point)
        {
            foreach (var rect in standRectangles)
            {
                double left = Canvas.GetLeft(rect);
                double top = Canvas.GetTop(rect);
                if (point.X >= left && point.X <= left + rect.Width && point.Y >= top && point.Y <= top + rect.Height)
                    return rect;
            }
            foreach (var rect in columnRectangles)
            {
                double left = Canvas.GetLeft(rect);
                double top = Canvas.GetTop(rect);
                if (point.X >= left && point.X <= left + rect.Width && point.Y >= top && point.Y <= top + rect.Height)
                    return rect;
            }
            foreach (var rect in exitRectangles)
            {
                double left = Canvas.GetLeft(rect);
                double top = Canvas.GetTop(rect);
                if (point.X >= left && point.X <= left + rect.Width && point.Y >= top && point.Y <= top + rect.Height)
                    return rect;
            }
            foreach (var rect in facilityRectangles)
            {
                double left = Canvas.GetLeft(rect);
                double top = Canvas.GetTop(rect);
                if (point.X >= left && point.X <= left + rect.Width && point.Y >= top && point.Y <= top + rect.Height)
                    return rect;
            }
            return null;
        }

        private object FindObjectAtPoint(Point point)
        {
            foreach (var stand in stands)
            {
                double left = (double)stand.X * MetersToPixels;
                double top = (double)stand.Y * MetersToPixels;
                double width = (double)stand.Width * MetersToPixels;
                double height = (double)stand.Height * MetersToPixels;
                if (point.X >= left && point.X <= left + width && point.Y >= top && point.Y <= top + height)
                    return stand;
            }
            foreach (var column in columns)
            {
                double left = (double)column.X * MetersToPixels;
                double top = (double)column.Y * MetersToPixels;
                double width = (double)column.Width * MetersToPixels;
                double height = (double)column.Height * MetersToPixels;
                if (point.X >= left && point.X <= left + width && point.Y >= top && point.Y <= top + height)
                    return column;
            }
            foreach (var exit in exits)
            {
                double left = (double)exit.X * MetersToPixels;
                double top = (double)exit.Y * MetersToPixels;
                double width = (double)exit.Width * MetersToPixels;
                double height = (double)exit.Height * MetersToPixels;
                if (point.X >= left && point.X <= left + width && point.Y >= top && point.Y <= top + height)
                    return exit;
            }
            foreach (var facility in facilityElements)
            {
                double left = (double)facility.X * MetersToPixels;
                double top = (double)facility.Y * MetersToPixels;
                double width = (double)facility.Width * MetersToPixels;
                double height = (double)facility.Height * MetersToPixels;
                if (point.X >= left && point.X <= left + width && point.Y >= top && point.Y <= top + height)
                    return facility;
            }
            foreach (var pointObj in connectionPoints)
            {
                double left = (double)pointObj.X * MetersToPixels - 7;
                double top = (double)pointObj.Y * MetersToPixels - 7;
                if (point.X >= left && point.X <= left + 14 && point.Y >= top && point.Y <= top + 14)
                    return pointObj;
            }
            return null;
        }

        private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Point clickPoint = e.GetPosition(mainCanvas);

            if (rbDeleteMode.IsChecked == true)
            {
                var hitObject = FindObjectAtPoint(clickPoint);
                if (hitObject != null)
                {
                    string objectType = "";
                    if (hitObject is Stand) objectType = "стенд";
                    else if (hitObject is Column) objectType = "колонну";
                    else if (hitObject is Exit)
                    {
                        Exit exit = (Exit)hitObject;
                        objectType = exit.Type == "FireExit" ? "пожарный выход" : "проход";
                    }
                    else if (hitObject is ConnectionPoint)
                    {
                        ConnectionPoint point = (ConnectionPoint)hitObject;
                        switch (point.Type)
                        {
                            case "Electricity": objectType = "точку электричества"; break;
                            case "Water": objectType = "точку воды"; break;
                            case "Internet": objectType = "точку интернета"; break;
                            default: objectType = "точку подключения"; break;
                        }
                    }
                    else if (hitObject is FacilityElement)
                    {
                        FacilityElement facility = (FacilityElement)hitObject;
                        objectType = $"элемент \"{facility.Name}\"";
                    }

                    var result = MessageBox.Show($"Вы действительно хотите удалить {objectType}?",
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        if (hitObject is Stand stand) { stands.Remove(stand); _context.Stands.Remove(stand); }
                        else if (hitObject is Column column) { columns.Remove(column); _context.Columns.Remove(column); }
                        else if (hitObject is Exit exit) { exits.Remove(exit); _context.Exits.Remove(exit); }
                        else if (hitObject is ConnectionPoint point) { connectionPoints.Remove(point); _context.ConnectionPoints.Remove(point); }
                        else if (hitObject is FacilityElement facility) { facilityElements.Remove(facility); _context.FacilityElements.Remove(facility); }
                        DrawAllObjects();
                    }
                }
                return;
            }

            var clickedRectangle = FindRectangleAtPoint(clickPoint);
            var clickedEllipse = FindEllipseAtPoint(clickPoint);
            ClearSelection();

            if (clickedRectangle != null)
            {
                selectedRectangle = clickedRectangle;
                selectedStand = clickedRectangle.Tag as Stand;
                selectedColumn = clickedRectangle.Tag as Column;
                selectedExit = clickedRectangle.Tag as Exit;
                selectedFacility = clickedRectangle.Tag as FacilityElement;

                HighlightSelectedObject();
                UpdatePropertiesPanel();

                isDragging = true;
                dragStartPoint = clickPoint;
                dragStartX = Canvas.GetLeft(selectedRectangle);
                dragStartY = Canvas.GetTop(selectedRectangle);
            }
            else if (clickedEllipse != null)
            {
                selectedEllipse = clickedEllipse;
                selectedConnectionPoint = clickedEllipse.Tag as ConnectionPoint;

                HighlightSelectedObject();
                UpdatePropertiesPanel();

                isDraggingPoint = true;
                dragStartPoint = clickPoint;
                dragStartX = Canvas.GetLeft(selectedEllipse);
                dragStartY = Canvas.GetTop(selectedEllipse);
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging && selectedRectangle != null && rbSelectMode.IsChecked == true)
            {
                Point currentPoint = e.GetPosition(mainCanvas);
                double newLeft = dragStartX + (currentPoint.X - dragStartPoint.X);
                double newTop = dragStartY + (currentPoint.Y - dragStartPoint.Y);

                // Проверяем, не выходят ли углы повернутого объекта за границы
                bool withinBounds = CheckBoundsAfterMove(newLeft, newTop, currentRotateAngle, selectedRectangle.Width, selectedRectangle.Height);

                bool overlapsColumn = false;
                if (selectedStand != null)
                {
                    overlapsColumn = DoesElementOverlapColumns(newLeft, newTop, selectedRectangle.Width, selectedRectangle.Height);
                }
                else if (selectedExit != null)
                {
                    overlapsColumn = DoesElementOverlapColumns(newLeft, newTop, selectedRectangle.Width, selectedRectangle.Height);
                }
                else if (selectedFacility != null)
                {
                    overlapsColumn = DoesElementOverlapColumns(newLeft, newTop, selectedRectangle.Width, selectedRectangle.Height);
                }

                if ((!overlapsColumn || selectedColumn != null) && withinBounds)
                {
                    Canvas.SetLeft(selectedRectangle, newLeft);
                    Canvas.SetTop(selectedRectangle, newTop);

                    if (selectedStand != null)
                    {
                        selectedStand.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                        selectedStand.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
                    }
                    else if (selectedColumn != null)
                    {
                        selectedColumn.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                        selectedColumn.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
                    }
                    else if (selectedExit != null)
                    {
                        selectedExit.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                        selectedExit.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
                    }
                    else if (selectedFacility != null)
                    {
                        selectedFacility.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                        selectedFacility.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
                    }

                    selectedRectangle.Opacity = 1.0;
                    selectedRectangle.Stroke = Brushes.Orange;

                    UpdateAdornerPositions();
                }
                else
                {
                    selectedRectangle.Opacity = 0.6;
                    selectedRectangle.Stroke = Brushes.Red;
                }
            }
            else if (isDraggingPoint && selectedEllipse != null && rbSelectMode.IsChecked == true)
            {
                Point currentPoint = e.GetPosition(mainCanvas);
                double newLeft = dragStartX + (currentPoint.X - dragStartPoint.X);
                double newTop = dragStartY + (currentPoint.Y - dragStartPoint.Y);

                double maxWidth = (double)_currentPavilion.Width * MetersToPixels - selectedEllipse.Width;
                double maxHeight = (double)_currentPavilion.Height * MetersToPixels - selectedEllipse.Height;

                newLeft = Math.Max(0, Math.Min(newLeft, maxWidth));
                newTop = Math.Max(0, Math.Min(newTop, maxHeight));

                Canvas.SetLeft(selectedEllipse, newLeft);
                Canvas.SetTop(selectedEllipse, newTop);

                if (selectedConnectionPoint != null)
                {
                    selectedConnectionPoint.X = (decimal)Math.Round((newLeft + selectedEllipse.Width / 2) / MetersToPixels, 1);
                    selectedConnectionPoint.Y = (decimal)Math.Round((newTop + selectedEllipse.Height / 2) / MetersToPixels, 1);
                }

                selectedEllipse.Opacity = 1.0;
                selectedEllipse.Stroke = Brushes.Orange;
            }
        }

        private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            isDragging = false;
            isDraggingPoint = false;
            DrawAllObjects();
            if (selectedRectangle != null && selectedExit == null && selectedConnectionPoint == null)
            {
                ShowSelectionAdorner();
            }
        }

        private void Canvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e) => ClearSelection();

        // ==================== МЕТОДЫ ДЛЯ ИНТЕРАКТИВНОГО РЕСАЙЗА И ПОВОРОТА ====================

        private void ShowSelectionAdorner()
        {
            HideSelectionAdorner();

            if (selectedRectangle == null && selectedEllipse == null) return;

            // Не показываем маркеры для проходов/выходов и точек подключения
            if (selectedExit != null || selectedConnectionPoint != null) return;

            FrameworkElement target = selectedRectangle != null ? (FrameworkElement)selectedRectangle : selectedEllipse;
            if (target == null) return;

            double left = Canvas.GetLeft(target);
            double top = Canvas.GetTop(target);
            double width = target.Width;
            double height = target.Height;

            currentRotateAngle = 0;
            if (selectedStand != null)
                currentRotateAngle = (double)selectedStand.Rotation;
            else if (selectedFacility != null)
                currentRotateAngle = (double)selectedFacility.Rotation;

            Rectangle border = new Rectangle
            {
                Width = width,
                Height = height,
                Stroke = Brushes.Black,
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 4, 2 },
                Fill = Brushes.Transparent,
                IsHitTestVisible = false,
                Tag = "selectionBorder"
            };
            Canvas.SetLeft(border, left);
            Canvas.SetTop(border, top);
            border.RenderTransformOrigin = new Point(0.5, 0.5);
            border.RenderTransform = new RotateTransform(currentRotateAngle);
            mainCanvas.Children.Add(border);
            resizeAdorner = border;

            if (selectedEllipse != null) return;

            double handleSize = 8;
            double angleRad = currentRotateAngle * Math.PI / 180;
            double centerX = left + width / 2;
            double centerY = top + height / 2;

            var offsets = new Dictionary<string, (double dx, double dy, Cursor cursor)>
            {
                { "top-left", (-width/2, -height/2, Cursors.SizeNWSE) },
                { "top", (0, -height/2, Cursors.SizeNS) },
                { "top-right", (width/2, -height/2, Cursors.SizeNESW) },
                { "right", (width/2, 0, Cursors.SizeWE) },
                { "bottom-right", (width/2, height/2, Cursors.SizeNWSE) },
                { "bottom", (0, height/2, Cursors.SizeNS) },
                { "bottom-left", (-width/2, height/2, Cursors.SizeNESW) },
                { "left", (-width/2, 0, Cursors.SizeWE) }
            };

            foreach (var offset in offsets)
            {
                double rotatedX = offset.Value.dx * Math.Cos(angleRad) - offset.Value.dy * Math.Sin(angleRad);
                double rotatedY = offset.Value.dx * Math.Sin(angleRad) + offset.Value.dy * Math.Cos(angleRad);

                double markerX = centerX + rotatedX - handleSize / 2;
                double markerY = centerY + rotatedY - handleSize / 2;

                Rectangle handle = new Rectangle
                {
                    Width = handleSize,
                    Height = handleSize,
                    Fill = Brushes.White,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1,
                    Tag = offset.Key,
                    Cursor = offset.Value.cursor,
                    IsHitTestVisible = true
                };
                Canvas.SetLeft(handle, markerX);
                Canvas.SetTop(handle, markerY);
                mainCanvas.Children.Add(handle);
                resizeHandles.Add(handle);

                handle.MouseLeftButtonDown += ResizeHandle_MouseLeftButtonDown;
                handle.MouseMove += ResizeHandle_MouseMove;
                handle.MouseLeftButtonUp += ResizeHandle_MouseLeftButtonUp;
            }

            // Маркер поворота только для стендов и элементов
            if (selectedStand != null || selectedFacility != null)
            {
                double rotateRadius = 10;
                double distanceFromCenter = 35;

                double rotateOffsetX = 0;
                double rotateOffsetY = -distanceFromCenter;

                double rotatedRotateX = rotateOffsetX * Math.Cos(angleRad) - rotateOffsetY * Math.Sin(angleRad);
                double rotatedRotateY = rotateOffsetX * Math.Sin(angleRad) + rotateOffsetY * Math.Cos(angleRad);

                double rotateMarkerX = centerX + rotatedRotateX - rotateRadius;
                double rotateMarkerY = centerY + rotatedRotateY - rotateRadius;

                rotateHandle = new Ellipse
                {
                    Width = rotateRadius * 2,
                    Height = rotateRadius * 2,
                    Fill = Brushes.White,
                    Stroke = Brushes.Blue,
                    StrokeThickness = 2,
                    Cursor = Cursors.Hand,
                    Tag = "rotate"
                };
                Canvas.SetLeft(rotateHandle, rotateMarkerX);
                Canvas.SetTop(rotateHandle, rotateMarkerY);
                mainCanvas.Children.Add(rotateHandle);

                Line rotateLine = new Line
                {
                    X1 = centerX,
                    Y1 = centerY,
                    X2 = centerX + rotatedRotateX,
                    Y2 = centerY + rotatedRotateY,
                    Stroke = Brushes.Blue,
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection { 2, 2 },
                    IsHitTestVisible = false,
                    Tag = "rotateLine"
                };
                mainCanvas.Children.Add(rotateLine);

                rotateHandle.MouseLeftButtonDown += RotateHandle_MouseLeftButtonDown;
                rotateHandle.MouseMove += RotateHandle_MouseMove;
                rotateHandle.MouseLeftButtonUp += RotateHandle_MouseLeftButtonUp;
            }
        }

        private void HideSelectionAdorner()
        {
            if (resizeAdorner != null && mainCanvas.Children.Contains(resizeAdorner))
                mainCanvas.Children.Remove(resizeAdorner);

            foreach (var handle in resizeHandles)
            {
                if (mainCanvas.Children.Contains(handle))
                    mainCanvas.Children.Remove(handle);
            }
            resizeHandles.Clear();

            if (rotateHandle != null && mainCanvas.Children.Contains(rotateHandle))
                mainCanvas.Children.Remove(rotateHandle);

            var toRemove = mainCanvas.Children.OfType<Line>().Where(l => l.Tag?.ToString() == "rotateLine").ToList();
            foreach (var line in toRemove)
                mainCanvas.Children.Remove(line);

            var bordersToRemove = mainCanvas.Children.OfType<Rectangle>().Where(r => r.Tag?.ToString() == "selectionBorder").ToList();
            foreach (var border in bordersToRemove)
                mainCanvas.Children.Remove(border);

            resizeAdorner = null;
            rotateHandle = null;
        }

        private void UpdateAdornerPositions()
        {
            if (selectedRectangle == null) return;

            double left = Canvas.GetLeft(selectedRectangle);
            double top = Canvas.GetTop(selectedRectangle);
            double width = selectedRectangle.Width;
            double height = selectedRectangle.Height;

            double angleRad = currentRotateAngle * Math.PI / 180;
            double centerX = left + width / 2;
            double centerY = top + height / 2;

            double handleSize = 8;

            // Обновляем пунктирную рамку
            var border = mainCanvas.Children.OfType<Rectangle>().FirstOrDefault(r => r.Tag?.ToString() == "selectionBorder");
            if (border != null)
            {
                Canvas.SetLeft(border, left);
                Canvas.SetTop(border, top);
                border.Width = width;
                border.Height = height;
                border.RenderTransform = new RotateTransform(currentRotateAngle);
            }

            // Обновляем позиции маркеров изменения размера
            var offsets = new Dictionary<string, (double dx, double dy)>
            {
                { "top-left", (-width/2, -height/2) },
                { "top", (0, -height/2) },
                { "top-right", (width/2, -height/2) },
                { "right", (width/2, 0) },
                { "bottom-right", (width/2, height/2) },
                { "bottom", (0, height/2) },
                { "bottom-left", (-width/2, height/2) },
                { "left", (-width/2, 0) }
            };

            foreach (var handle in resizeHandles)
            {
                string direction = handle.Tag.ToString();
                if (offsets.ContainsKey(direction))
                {
                    var offset = offsets[direction];
                    double rotatedX = offset.dx * Math.Cos(angleRad) - offset.dy * Math.Sin(angleRad);
                    double rotatedY = offset.dx * Math.Sin(angleRad) + offset.dy * Math.Cos(angleRad);

                    double markerX = centerX + rotatedX - handleSize / 2;
                    double markerY = centerY + rotatedY - handleSize / 2;

                    Canvas.SetLeft(handle, markerX);
                    Canvas.SetTop(handle, markerY);
                }
            }

            // Обновляем маркер поворота и линию
            if (rotateHandle != null && (selectedStand != null || selectedFacility != null))
            {
                double rotateRadius = 10;
                double distanceFromCenter = 35;

                double rotateOffsetX = 0;
                double rotateOffsetY = -distanceFromCenter;

                double rotatedRotateX = rotateOffsetX * Math.Cos(angleRad) - rotateOffsetY * Math.Sin(angleRad);
                double rotatedRotateY = rotateOffsetX * Math.Sin(angleRad) + rotateOffsetY * Math.Cos(angleRad);

                double rotateMarkerX = centerX + rotatedRotateX - rotateRadius;
                double rotateMarkerY = centerY + rotatedRotateY - rotateRadius;

                Canvas.SetLeft(rotateHandle, rotateMarkerX);
                Canvas.SetTop(rotateHandle, rotateMarkerY);

                var rotateLine = mainCanvas.Children.OfType<Line>().FirstOrDefault(l => l.Tag?.ToString() == "rotateLine");
                if (rotateLine != null)
                {
                    rotateLine.X1 = centerX;
                    rotateLine.Y1 = centerY;
                    rotateLine.X2 = centerX + rotatedRotateX;
                    rotateLine.Y2 = centerY + rotatedRotateY;
                }
            }
        }

        private void ResizeHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var handle = sender as Rectangle;
            if (handle == null) return;

            resizeDirection = handle.Tag.ToString();
            isResizing = true;

            FrameworkElement target = selectedRectangle;
            if (target == null) return;

            originalLeft = Canvas.GetLeft(target);
            originalTop = Canvas.GetTop(target);
            originalWidth = target.Width;
            originalHeight = target.Height;

            resizeStartPoint = e.GetPosition(mainCanvas);
            handle.CaptureMouse();
            e.Handled = true;
        }

        private void ResizeHandle_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isResizing || selectedRectangle == null) return;

            Point currentPoint = e.GetPosition(mainCanvas);
            double deltaX = currentPoint.X - resizeStartPoint.X;
            double deltaY = currentPoint.Y - resizeStartPoint.Y;

            double newLeft = originalLeft;
            double newTop = originalTop;
            double newWidth = originalWidth;
            double newHeight = originalHeight;

            switch (resizeDirection)
            {
                case "top-left":
                    newLeft = originalLeft + deltaX;
                    newTop = originalTop + deltaY;
                    newWidth = originalWidth - deltaX;
                    newHeight = originalHeight - deltaY;
                    break;
                case "top":
                    newTop = originalTop + deltaY;
                    newHeight = originalHeight - deltaY;
                    break;
                case "top-right":
                    newTop = originalTop + deltaY;
                    newWidth = originalWidth + deltaX;
                    newHeight = originalHeight - deltaY;
                    break;
                case "right":
                    newWidth = originalWidth + deltaX;
                    break;
                case "bottom-right":
                    newWidth = originalWidth + deltaX;
                    newHeight = originalHeight + deltaY;
                    break;
                case "bottom":
                    newHeight = originalHeight + deltaY;
                    break;
                case "bottom-left":
                    newLeft = originalLeft + deltaX;
                    newWidth = originalWidth - deltaX;
                    newHeight = originalHeight + deltaY;
                    break;
                case "left":
                    newLeft = originalLeft + deltaX;
                    newWidth = originalWidth - deltaX;
                    break;
            }

            double minSize = MetersToPixels;
            if (newWidth < minSize) newWidth = minSize;
            if (newHeight < minSize) newHeight = minSize;

            double maxX = (double)_currentPavilion.Width * MetersToPixels;
            double maxY = (double)_currentPavilion.Height * MetersToPixels;

            if (newLeft < 0) newLeft = 0;
            if (newTop < 0) newTop = 0;
            if (newLeft + newWidth > maxX) newWidth = maxX - newLeft;
            if (newTop + newHeight > maxY) newHeight = maxY - newTop;

            // Проверка на выход за границы после изменения размера для повернутых объектов
            bool withinBounds = CheckBoundsAfterMove(newLeft, newTop, currentRotateAngle, newWidth, newHeight);

            if (selectedStand != null)
            {
                if (DoesElementOverlapColumns(newLeft, newTop, newWidth, newHeight) || !withinBounds)
                {
                    selectedRectangle.Stroke = Brushes.Red;
                    selectedRectangle.Opacity = 0.6;
                    return;
                }
            }
            else if (!withinBounds && selectedColumn == null && selectedFacility == null)
            {
                selectedRectangle.Stroke = Brushes.Red;
                selectedRectangle.Opacity = 0.6;
                return;
            }

            selectedRectangle.Width = newWidth;
            selectedRectangle.Height = newHeight;
            Canvas.SetLeft(selectedRectangle, newLeft);
            Canvas.SetTop(selectedRectangle, newTop);

            if (selectedStand != null)
            {
                selectedStand.Width = (decimal)Math.Round(newWidth / MetersToPixels, 1);
                selectedStand.Height = (decimal)Math.Round(newHeight / MetersToPixels, 1);
                selectedStand.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                selectedStand.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
            }
            else if (selectedColumn != null)
            {
                selectedColumn.Width = (decimal)Math.Round(newWidth / MetersToPixels, 1);
                selectedColumn.Height = (decimal)Math.Round(newHeight / MetersToPixels, 1);
                selectedColumn.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                selectedColumn.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
            }
            else if (selectedFacility != null)
            {
                selectedFacility.Width = (decimal)Math.Round(newWidth / MetersToPixels, 1);
                selectedFacility.Height = (decimal)Math.Round(newHeight / MetersToPixels, 1);
                selectedFacility.X = (decimal)Math.Round(newLeft / MetersToPixels, 1);
                selectedFacility.Y = (decimal)Math.Round(newTop / MetersToPixels, 1);
            }

            currentRotateAngle = 0;
            if (selectedStand != null)
                currentRotateAngle = (double)selectedStand.Rotation;
            else if (selectedFacility != null)
                currentRotateAngle = (double)selectedFacility.Rotation;
            else if (selectedExit != null)
                currentRotateAngle = (double)selectedExit.Rotation;

            selectedRectangle.Stroke = Brushes.Orange;
            selectedRectangle.Opacity = 1.0;

            UpdatePropertiesPanel();
            UpdateAdornerPositions();
        }

        private void ResizeHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            isResizing = false;
            var handle = sender as Rectangle;
            if (handle != null)
                handle.ReleaseMouseCapture();
            DrawAllObjects();
            if (selectedRectangle != null && selectedExit == null && selectedConnectionPoint == null)
                ShowSelectionAdorner();
        }

        private void RotateHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            isRotating = true;
            originalRotation = selectedStand?.Rotation ?? selectedFacility?.Rotation ?? 0;
            resizeStartPoint = e.GetPosition(mainCanvas);
            if (rotateHandle != null)
                rotateHandle.CaptureMouse();
            e.Handled = true;
        }

        private bool CheckBoundsAfterMove(double newLeft, double newTop, double angle, double width, double height)
        {
            double centerX = newLeft + width / 2;
            double centerY = newTop + height / 2;
            double angleRad = angle * Math.PI / 180;

            // Вычисляем все 4 угла после поворота
            double[] cornersX = new double[4];
            double[] cornersY = new double[4];

            double[][] offsets = new double[][]
            {
                new double[] { -width/2, -height/2 }, // top-left
                new double[] { width/2, -height/2 },  // top-right
                new double[] { width/2, height/2 },   // bottom-right
                new double[] { -width/2, height/2 }   // bottom-left
            };

            for (int i = 0; i < 4; i++)
            {
                double rotatedX = offsets[i][0] * Math.Cos(angleRad) - offsets[i][1] * Math.Sin(angleRad);
                double rotatedY = offsets[i][0] * Math.Sin(angleRad) + offsets[i][1] * Math.Cos(angleRad);
                cornersX[i] = centerX + rotatedX;
                cornersY[i] = centerY + rotatedY;
            }

            double maxX = cornersX.Max();
            double minX = cornersX.Min();
            double maxY = cornersY.Max();
            double minY = cornersY.Min();

            double pavilionRight = (double)_currentPavilion.Width * MetersToPixels;
            double pavilionBottom = (double)_currentPavilion.Height * MetersToPixels;

            // Добавляем небольшой допуск (0.1 пикселя) для избежания погрешностей округления
            double epsilon = 0.1;

            // Проверяем, что все углы внутри павильона
            if (minX < -epsilon || maxX > pavilionRight + epsilon || minY < -epsilon || maxY > pavilionBottom + epsilon)
            {
                return false;
            }

            return true;
        }

        private void RotateHandle_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isRotating || selectedRectangle == null) return;

            Point currentPoint = e.GetPosition(mainCanvas);

            double centerX = Canvas.GetLeft(selectedRectangle) + selectedRectangle.Width / 2;
            double centerY = Canvas.GetTop(selectedRectangle) + selectedRectangle.Height / 2;

            double angle = Math.Atan2(currentPoint.Y - centerY, currentPoint.X - centerX) * 180 / Math.PI;
            angle = angle + 90;

            if (angle < 0) angle += 360;
            if (angle > 360) angle -= 360;

            // Проверяем, не выходит ли объект за границы после поворота
            if (CheckBoundsAfterMove(Canvas.GetLeft(selectedRectangle), Canvas.GetTop(selectedRectangle), angle, selectedRectangle.Width, selectedRectangle.Height))
            {
                selectedRectangle.RenderTransform = new RotateTransform(angle);
                currentRotateAngle = angle;

                if (selectedStand != null)
                    selectedStand.Rotation = (decimal)Math.Round(angle, 1);
                else if (selectedFacility != null)
                    selectedFacility.Rotation = (decimal)Math.Round(angle, 1);

                UpdatePropertiesPanel();
                UpdateAdornerPositions();

                // Убираем красную подсветку если была
                selectedRectangle.Stroke = Brushes.Orange;
                selectedRectangle.Opacity = 1.0;
            }
            else
            {
                // Показываем красным, что поворот невозможен
                selectedRectangle.Stroke = Brushes.Red;
                selectedRectangle.Opacity = 0.6;
            }
        }

        private void RotateHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            isRotating = false;
            if (rotateHandle != null)
                rotateHandle.ReleaseMouseCapture();
            DrawAllObjects();
            if (selectedRectangle != null && selectedExit == null && selectedConnectionPoint == null)
                ShowSelectionAdorner();
        }

        // ==================== МЕТОДЫ МАСШТАБИРОВАНИЯ ====================

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            double oldZoom = zoom;
            zoom = Math.Min(maxZoom, zoom + 0.1);
            if (Math.Abs(zoom - oldZoom) < 0.01) return;

            double centerX = scrollViewer.HorizontalOffset + scrollViewer.ViewportWidth / 2;
            double centerY = scrollViewer.VerticalOffset + scrollViewer.ViewportHeight / 2;

            if (double.IsNaN(centerX) || double.IsInfinity(centerX)) centerX = 0;
            if (double.IsNaN(centerY) || double.IsInfinity(centerY)) centerY = 0;

            ApplyZoom();

            if (scrollViewer.ViewportWidth > 0 && scrollViewer.ViewportHeight > 0 && oldZoom > 0)
            {
                double newOffsetX = centerX * (zoom / oldZoom);
                double newOffsetY = centerY * (zoom / oldZoom);

                double maxOffsetX = Math.Max(0, canvasBorder.Width - scrollViewer.ViewportWidth);
                double maxOffsetY = Math.Max(0, canvasBorder.Height - scrollViewer.ViewportHeight);

                newOffsetX = Math.Max(0, Math.Min(newOffsetX, maxOffsetX));
                newOffsetY = Math.Max(0, Math.Min(newOffsetY, maxOffsetY));

                if (!double.IsNaN(newOffsetX) && !double.IsInfinity(newOffsetX))
                    scrollViewer.ScrollToHorizontalOffset(newOffsetX);
                if (!double.IsNaN(newOffsetY) && !double.IsInfinity(newOffsetY))
                    scrollViewer.ScrollToVerticalOffset(newOffsetY);
            }
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            double oldZoom = zoom;
            zoom = Math.Max(minZoom, zoom - 0.1);
            if (Math.Abs(zoom - oldZoom) < 0.01) return;

            double centerX = scrollViewer.HorizontalOffset + scrollViewer.ViewportWidth / 2;
            double centerY = scrollViewer.VerticalOffset + scrollViewer.ViewportHeight / 2;

            if (double.IsNaN(centerX) || double.IsInfinity(centerX)) centerX = 0;
            if (double.IsNaN(centerY) || double.IsInfinity(centerY)) centerY = 0;

            ApplyZoom();

            if (scrollViewer.ViewportWidth > 0 && scrollViewer.ViewportHeight > 0 && oldZoom > 0)
            {
                double newOffsetX = centerX * (zoom / oldZoom);
                double newOffsetY = centerY * (zoom / oldZoom);

                double maxOffsetX = Math.Max(0, canvasBorder.Width - scrollViewer.ViewportWidth);
                double maxOffsetY = Math.Max(0, canvasBorder.Height - scrollViewer.ViewportHeight);

                newOffsetX = Math.Max(0, Math.Min(newOffsetX, maxOffsetX));
                newOffsetY = Math.Max(0, Math.Min(newOffsetY, maxOffsetY));

                if (!double.IsNaN(newOffsetX) && !double.IsInfinity(newOffsetX))
                    scrollViewer.ScrollToHorizontalOffset(newOffsetX);
                if (!double.IsNaN(newOffsetY) && !double.IsInfinity(newOffsetY))
                    scrollViewer.ScrollToVerticalOffset(newOffsetY);
            }
        }

        private void ZoomFit_Click(object sender, RoutedEventArgs e)
        {
            double pavilionWidthPx = (double)_currentPavilion.Width * MetersToPixels;
            double pavilionHeightPx = (double)_currentPavilion.Height * MetersToPixels;

            double availableWidth = scrollViewer.ViewportWidth;
            double availableHeight = scrollViewer.ViewportHeight;

            if (availableWidth <= 0 || availableHeight <= 0)
            {
                availableWidth = Math.Max(100, this.ActualWidth - 200 - 300);
                availableHeight = Math.Max(100, this.ActualHeight - 80);
            }

            if (availableWidth <= 0 || availableHeight <= 0 || pavilionWidthPx <= 0 || pavilionHeightPx <= 0)
                return;

            double zoomX = availableWidth / pavilionWidthPx;
            double zoomY = availableHeight / pavilionHeightPx;
            double newZoom = Math.Min(zoomX, zoomY);
            newZoom = Math.Max(minZoom, Math.Min(maxZoom, newZoom));

            if (Math.Abs(zoom - newZoom) > 0.01)
            {
                zoom = newZoom;
                ApplyZoom();
            }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (scrollViewer.ViewportWidth > 0 && scrollViewer.ViewportHeight > 0 && canvasBorder.Width > 0 && canvasBorder.Height > 0)
                {
                    double targetX = (canvasBorder.Width - scrollViewer.ViewportWidth) / 2;
                    double targetY = (canvasBorder.Height - scrollViewer.ViewportHeight) / 2;

                    targetX = double.IsNaN(targetX) ? 0 : Math.Max(0, targetX);
                    targetY = double.IsNaN(targetY) ? 0 : Math.Max(0, targetY);

                    scrollViewer.ScrollToHorizontalOffset(targetX);
                    scrollViewer.ScrollToVerticalOffset(targetY);
                }
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void ZoomReset_Click(object sender, RoutedEventArgs e)
        {
            double oldZoom = zoom;

            double centerX = scrollViewer.HorizontalOffset + scrollViewer.ViewportWidth / 2;
            double centerY = scrollViewer.VerticalOffset + scrollViewer.ViewportHeight / 2;

            if (double.IsNaN(centerX) || double.IsInfinity(centerX)) centerX = 0;
            if (double.IsNaN(centerY) || double.IsInfinity(centerY)) centerY = 0;

            zoom = 1.0;
            ApplyZoom();

            if (scrollViewer.ViewportWidth > 0 && scrollViewer.ViewportHeight > 0 && oldZoom > 0)
            {
                double newOffsetX = centerX / oldZoom;
                double newOffsetY = centerY / oldZoom;

                double maxOffsetX = Math.Max(0, canvasBorder.Width - scrollViewer.ViewportWidth);
                double maxOffsetY = Math.Max(0, canvasBorder.Height - scrollViewer.ViewportHeight);

                newOffsetX = Math.Max(0, Math.Min(newOffsetX, maxOffsetX));
                newOffsetY = Math.Max(0, Math.Min(newOffsetY, maxOffsetY));

                if (!double.IsNaN(newOffsetX) && !double.IsInfinity(newOffsetX))
                    scrollViewer.ScrollToHorizontalOffset(newOffsetX);
                if (!double.IsNaN(newOffsetY) && !double.IsInfinity(newOffsetY))
                    scrollViewer.ScrollToVerticalOffset(newOffsetY);
            }
        }

        private void ApplyZoom()
        {
            double pavilionWidthPx = (double)_currentPavilion.Width * MetersToPixels;
            double pavilionHeightPx = (double)_currentPavilion.Height * MetersToPixels;

            if (pavilionWidthPx <= 0) pavilionWidthPx = 1;
            if (pavilionHeightPx <= 0) pavilionHeightPx = 1;

            canvasBorder.LayoutTransform = new ScaleTransform(zoom, zoom);

            mainCanvas.Width = pavilionWidthPx;
            mainCanvas.Height = pavilionHeightPx;

            UpdateZoomDisplay();
        }

        private void UpdateZoomDisplay()
        {
            txtZoomPercent.Text = $"{(int)(zoom * 100)}%";
        }

        private void ScrollViewer_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                double oldZoom = zoom;
                if (e.Delta > 0)
                    zoom = Math.Min(maxZoom, zoom + 0.1);
                else
                    zoom = Math.Max(minZoom, zoom - 0.1);

                if (Math.Abs(zoom - oldZoom) < 0.01) return;

                Point mousePos = e.GetPosition(scrollViewer);

                double oldOffsetX = scrollViewer.HorizontalOffset;
                double oldOffsetY = scrollViewer.VerticalOffset;

                if (double.IsNaN(oldOffsetX)) oldOffsetX = 0;
                if (double.IsNaN(oldOffsetY)) oldOffsetY = 0;
                if (double.IsNaN(mousePos.X)) mousePos.X = 0;
                if (double.IsNaN(mousePos.Y)) mousePos.Y = 0;

                ApplyZoom();

                if (scrollViewer.ViewportWidth > 0 && scrollViewer.ViewportHeight > 0 && oldZoom > 0)
                {
                    double newOffsetX = (oldOffsetX + mousePos.X) * (zoom / oldZoom) - mousePos.X;
                    double newOffsetY = (oldOffsetY + mousePos.Y) * (zoom / oldZoom) - mousePos.Y;

                    double maxOffsetX = Math.Max(0, canvasBorder.Width - scrollViewer.ViewportWidth);
                    double maxOffsetY = Math.Max(0, canvasBorder.Height - scrollViewer.ViewportHeight);

                    newOffsetX = Math.Max(0, Math.Min(newOffsetX, maxOffsetX));
                    newOffsetY = Math.Max(0, Math.Min(newOffsetY, maxOffsetY));

                    if (!double.IsNaN(newOffsetX) && !double.IsInfinity(newOffsetX))
                        scrollViewer.ScrollToHorizontalOffset(newOffsetX);
                    if (!double.IsNaN(newOffsetY) && !double.IsInfinity(newOffsetY))
                        scrollViewer.ScrollToVerticalOffset(newOffsetY);
                }

                e.Handled = true;
            }
            else
            {
                if (scrollViewer.ViewportHeight > 0 && canvasBorder.Height > 0)
                {
                    double offset = scrollViewer.VerticalOffset - (e.Delta / 3.0);
                    double maxOffset = Math.Max(0, canvasBorder.Height - scrollViewer.ViewportHeight);
                    offset = Math.Max(0, Math.Min(offset, maxOffset));

                    if (!double.IsNaN(offset) && !double.IsInfinity(offset))
                        scrollViewer.ScrollToVerticalOffset(offset);
                }
                e.Handled = true;
            }
        }

        // ==================== ОСТАЛЬНЫЕ МЕТОДЫ ====================

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _context.SaveChangesAsync();
                _context.Logs.Add(new Log
                {
                    UserId = _currentUser.UserId,
                    ActionType = "SavePavilion",
                    EntityType = "Pavilion",
                    EntityId = _currentPavilion.PavilionId,
                    Details = $"Сохранён павильон '{_currentPavilion.Name}'"
                });
                await _context.SaveChangesAsync();
                MessageBox.Show("Павильон успешно сохранён!", "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportPdf_Click(object sender, RoutedEventArgs e) => ExportToPdf();

        private void ExportToPdf()
        {
            try
            {
                double canvasWidth = mainCanvas.ActualWidth;
                double canvasHeight = mainCanvas.ActualHeight;
                if (canvasWidth <= 0 || canvasHeight <= 0)
                {
                    MessageBox.Show("Область рисования пуста.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                RenderTargetBitmap renderBitmap = new RenderTargetBitmap((int)canvasWidth, (int)canvasHeight, 96, 96, PixelFormats.Pbgra32);
                renderBitmap.Render(mainCanvas);
                PngBitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(renderBitmap));
                string tempImagePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pavilion_export.png");
                using (FileStream fs = new FileStream(tempImagePath, FileMode.Create, FileAccess.Write)) encoder.Save(fs);

                string pdfPath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), $"{_currentPavilion.Name}_{DateTime.Now:yyyy-MM-dd_HH-mm}.pdf");

                using (PdfDocument document = new PdfDocument())
                {
                    document.Info.Title = $"План павильона {_currentPavilion.Name}";
                    document.Info.Author = "ExpoPlanner";

                    PdfPage page = document.AddPage();
                    page.Width = XUnit.FromMillimeter(297);
                    page.Height = XUnit.FromMillimeter(210);

                    using (XGraphics gfx = XGraphics.FromPdfPage(page))
                    {
                        XFont titleFont = new XFont("Arial", 12, XFontStyleEx.Bold);
                        XFont normalFont = new XFont("Arial", 8, XFontStyleEx.Regular);

                        double pageWidth = page.Width.Point;
                        double pageHeight = page.Height.Point;
                        double yOffset = 8;

                        gfx.DrawString($"План павильона: {_currentPavilion.Name}", titleFont, XBrushes.Black,
                            new XRect(0, yOffset, pageWidth, 14), XStringFormats.TopCenter);
                        yOffset += 14;

                        gfx.DrawString($"{_currentPavilion.Width}×{_currentPavilion.Height} м | {DateTime.Now:dd.MM.yyyy HH:mm}",
                            normalFont, XBrushes.Black, new XRect(10, yOffset, pageWidth - 20, 10), XStringFormats.TopLeft);
                        yOffset += 14;

                        XImage planImage = XImage.FromFile(tempImagePath);

                        double legendHeight = 60;
                        double imageTop = yOffset;
                        double imageBottom = pageHeight - legendHeight - 5;
                        double availableHeight = imageBottom - imageTop;
                        double availableWidth = pageWidth - 20;

                        double imageWidth = planImage.PixelWidth;
                        double imageHeight = planImage.PixelHeight;

                        double scaleX = availableWidth / imageWidth;
                        double scaleY = availableHeight / imageHeight;
                        double scale = Math.Min(scaleX, scaleY);

                        double drawWidth = imageWidth * scale;
                        double drawHeight = imageHeight * scale;

                        double imageX = (pageWidth - drawWidth) / 2;
                        double imageY = imageTop;

                        gfx.DrawImage(planImage, imageX, imageY, drawWidth, drawHeight);

                        double legendY = pageHeight - 85;
                        double legendX = 10;
                        double cellSize = 10;
                        double currentY = legendY;

                        // Заголовок легенды на отдельной строке
                        gfx.DrawString("УСЛОВНЫЕ ОБОЗНАЧЕНИЯ:", titleFont, XBrushes.Black,
                            new XRect(legendX, currentY, pageWidth - 20, 12), XStringFormats.TopLeft);
                        currentY += 16;

                        // Первая строка элементов
                        legendX = 10;

                        // Стенд свободный
                        double standWidth = cellSize * 2;
                        double standHeight = cellSize;
                        gfx.DrawRectangle(XBrushes.LightBlue, legendX, currentY, standWidth, standHeight);
                        gfx.DrawRectangle(XPens.Blue, legendX, currentY, standWidth, standHeight);
                        gfx.DrawString("Стенд (свободный)", normalFont, XBrushes.Black,
                            new XRect(legendX + standWidth + 5, currentY, 100, cellSize), XStringFormats.TopLeft);
                        legendX += standWidth + 5 + 100 + 10;

                        // Стенд занятый
                        double standWidth2 = cellSize * 2;
                        double standHeight2 = cellSize;
                        gfx.DrawRectangle(XBrushes.LightGreen, legendX, currentY, standWidth2, standHeight2);
                        gfx.DrawRectangle(XPens.Blue, legendX, currentY, standWidth2, standHeight2);
                        gfx.DrawString("Стенд (занят)", normalFont, XBrushes.Black,
                            new XRect(legendX + standWidth2 + 5, currentY, 90, cellSize), XStringFormats.TopLeft);
                        legendX += standWidth2 + 5 + 90 + 10;

                        // Колонна
                        gfx.DrawRectangle(XBrushes.LightGray, legendX, currentY, cellSize, cellSize);
                        gfx.DrawRectangle(XPens.Black, legendX, currentY, cellSize, cellSize);
                        gfx.DrawString("Колонна", normalFont, XBrushes.Black,
                            new XRect(legendX + cellSize + 5, currentY, 60, cellSize), XStringFormats.TopLeft);
                        legendX += 80;

                        // Проход
                        double passageWidth = cellSize * 2;
                        double passageHeight = cellSize;
                        gfx.DrawRectangle(XBrushes.LightCyan, legendX, currentY, passageWidth, passageHeight);
                        XPen dashedPenPassage = new XPen(XColors.Teal, 1.5) { DashStyle = XDashStyle.Dash };
                        gfx.DrawRectangle(dashedPenPassage, legendX, currentY, passageWidth, passageHeight);
                        gfx.DrawString("Вход/Выход", normalFont, XBrushes.Black,
                            new XRect(legendX + passageWidth + 5, currentY, 60, cellSize), XStringFormats.TopLeft);
                        legendX += passageWidth + 5 + 60 + 10;

                        // Пожарный выход
                        double fireExitWidth = cellSize * 2;
                        double fireExitHeight = cellSize;
                        gfx.DrawRectangle(XBrushes.LightGreen, legendX, currentY, fireExitWidth, fireExitHeight);
                        XPen dashedPenFireExit = new XPen(XColors.Green, 1.5) { DashStyle = XDashStyle.Dash };
                        gfx.DrawRectangle(dashedPenFireExit, legendX, currentY, fireExitWidth, fireExitHeight);
                        gfx.DrawString("Пожарный выход", normalFont, XBrushes.Black,
                            new XRect(legendX + fireExitWidth + 5, currentY, 90, cellSize), XStringFormats.TopLeft);
                        legendX += fireExitWidth + 5 + 90 + 10;

                        // Орг. элемент
                        double facilityWidth = cellSize * 2;
                        double facilityHeight = cellSize;
                        gfx.DrawRectangle(XBrushes.LightGray, legendX, currentY, facilityWidth, facilityHeight);
                        XPen dashedPen = new XPen(XColors.DarkGray, 1.5) { DashStyle = XDashStyle.Dash };
                        gfx.DrawRectangle(dashedPen, legendX, currentY, facilityWidth, facilityHeight);
                        gfx.DrawString("Орг. элемент", normalFont, XBrushes.Black,
                            new XRect(legendX + facilityWidth + 5, currentY, 80, cellSize), XStringFormats.TopLeft);

                        // Вторая строка
                        legendX = 10;
                        currentY += cellSize + 6;

                        // Электричество
                        gfx.DrawEllipse(XBrushes.Yellow, legendX, currentY, cellSize, cellSize);
                        gfx.DrawEllipse(XPens.Black, legendX, currentY, cellSize, cellSize);
                        gfx.DrawString("Э", new XFont("Arial", 7, XFontStyleEx.Bold), XBrushes.Black,
                            new XRect(legendX + 2, currentY, cellSize, cellSize), XStringFormats.TopLeft);
                        gfx.DrawString("Электричество", normalFont, XBrushes.Black,
                            new XRect(legendX + cellSize + 5, currentY, 85, cellSize), XStringFormats.TopLeft);
                        legendX += 100;

                        // Вода
                        gfx.DrawEllipse(XBrushes.DodgerBlue, legendX, currentY, cellSize, cellSize);
                        gfx.DrawEllipse(XPens.Black, legendX, currentY, cellSize, cellSize);
                        gfx.DrawString("В", new XFont("Arial", 7, XFontStyleEx.Bold), XBrushes.Black,
                            new XRect(legendX + 2, currentY, cellSize, cellSize), XStringFormats.TopLeft);
                        gfx.DrawString("Вода", normalFont, XBrushes.Black,
                            new XRect(legendX + cellSize + 5, currentY, 50, cellSize), XStringFormats.TopLeft);
                        legendX += 65;

                        // Интернет
                        gfx.DrawEllipse(XBrushes.LimeGreen, legendX, currentY, cellSize, cellSize);
                        gfx.DrawEllipse(XPens.Black, legendX, currentY, cellSize, cellSize);
                        gfx.DrawString("И", new XFont("Arial", 7, XFontStyleEx.Bold), XBrushes.Black,
                            new XRect(legendX + 2, currentY, cellSize, cellSize), XStringFormats.TopLeft);
                        gfx.DrawString("Интернет", normalFont, XBrushes.Black,
                            new XRect(legendX + cellSize + 5, currentY, 65, cellSize), XStringFormats.TopLeft);

                        // Третья строка
                        currentY += cellSize + 6;
                        legendX = 10;

                        gfx.DrawString($"Всего стендов: {stands.Count} | Занято: {stands.Count(s => s.ParticipantId.HasValue)} | Свободно: {stands.Count(s => !s.ParticipantId.HasValue)}",
                            normalFont, XBrushes.Black, new XRect(legendX, currentY, pageWidth - 20, cellSize), XStringFormats.TopLeft);
                    }
                    document.Save(pdfPath);
                }

                if (File.Exists(tempImagePath)) File.Delete(tempImagePath);

                var result = MessageBox.Show($"PDF-документ создан!\n\nПуть: {pdfPath}\n\nОткрыть папку?", "Экспорт PDF", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (result == MessageBoxResult.Yes) System.Diagnostics.Process.Start("explorer.exe", System.IO.Path.GetDirectoryName(pdfPath));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportDxf_Click(object sender, RoutedEventArgs e) => ExportToDxf();

        private void ExportToDxf()
        {
            try
            {
                string dxfPath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), $"{_currentPavilion.Name}_{DateTime.Now:yyyy-MM-dd_HH-mm}.dxf");

                netDxf.DxfDocument doc = new netDxf.DxfDocument();

                double pavilionWidth = (double)_currentPavilion.Width * MetersToPixels;
                double pavilionHeight = (double)_currentPavilion.Height * MetersToPixels;

                doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(0, 0), new netDxf.Vector2(pavilionWidth, 0)));
                doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(pavilionWidth, 0), new netDxf.Vector2(pavilionWidth, pavilionHeight)));
                doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(pavilionWidth, pavilionHeight), new netDxf.Vector2(0, pavilionHeight)));
                doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(0, pavilionHeight), new netDxf.Vector2(0, 0)));

                for (double x = 0; x <= pavilionWidth; x += MetersToPixels)
                {
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(x, 0), new netDxf.Vector2(x, pavilionHeight)));
                }
                for (double y = 0; y <= pavilionHeight; y += MetersToPixels)
                {
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(0, y), new netDxf.Vector2(pavilionWidth, y)));
                }

                foreach (var stand in stands)
                {
                    double left = (double)stand.X * MetersToPixels;
                    double top = (double)stand.Y * MetersToPixels;
                    double right = left + (double)stand.Width * MetersToPixels;
                    double bottom = top + (double)stand.Height * MetersToPixels;

                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, top), new netDxf.Vector2(right, top)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, top), new netDxf.Vector2(right, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, bottom), new netDxf.Vector2(left, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, bottom), new netDxf.Vector2(left, top)));
                }

                foreach (var column in columns)
                {
                    double left = (double)column.X * MetersToPixels;
                    double top = (double)column.Y * MetersToPixels;
                    double right = left + (double)column.Width * MetersToPixels;
                    double bottom = top + (double)column.Height * MetersToPixels;

                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, top), new netDxf.Vector2(right, top)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, top), new netDxf.Vector2(right, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, bottom), new netDxf.Vector2(left, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, bottom), new netDxf.Vector2(left, top)));
                }

                foreach (var exit in exits)
                {
                    double left = (double)exit.X * MetersToPixels;
                    double top = (double)exit.Y * MetersToPixels;
                    double right = left + (double)exit.Width * MetersToPixels;
                    double bottom = top + (double)exit.Height * MetersToPixels;

                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, top), new netDxf.Vector2(right, top)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, top), new netDxf.Vector2(right, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, bottom), new netDxf.Vector2(left, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, bottom), new netDxf.Vector2(left, top)));
                }

                foreach (var facility in facilityElements)
                {
                    double left = (double)facility.X * MetersToPixels;
                    double top = (double)facility.Y * MetersToPixels;
                    double right = left + (double)facility.Width * MetersToPixels;
                    double bottom = top + (double)facility.Height * MetersToPixels;

                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, top), new netDxf.Vector2(right, top)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, top), new netDxf.Vector2(right, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(right, bottom), new netDxf.Vector2(left, bottom)));
                    doc.Entities.Add(new netDxf.Entities.Line(new netDxf.Vector2(left, bottom), new netDxf.Vector2(left, top)));
                }

                doc.Save(dxfPath);

                var result = MessageBox.Show($"DXF-документ создан!\n\nПуть: {dxfPath}\n\nОткрыть папку?", "Экспорт DXF", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (result == MessageBoxResult.Yes) System.Diagnostics.Process.Start("explorer.exe", System.IO.Path.GetDirectoryName(dxfPath));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте DXF: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Back_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вернуться к списку павильонов?\n\nВсе изменения будут сохранены.", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _context.SaveChangesAsync();
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e) => await _context.SaveChangesAsync();
    }
}