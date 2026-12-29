using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using QRCoder;
using Lakarnia.Models;

namespace Lakarnia.Dialogs
{
    public partial class QrCodeDialog : Window
    {
        private Appointment _appointment;

        public QrCodeDialog(Appointment appointment)
        {
            InitializeComponent();
            _appointment = appointment;

            GenerateQrCode();
            DisplayInfo();
        }

        private void GenerateQrCode()
        {
            string qrText = $"🏥 ЛЯКАРНЯ\n" +
                            $"Пациент: {_appointment.Patient?.FullName}\n" +
                            $"Врач: {_appointment.Doctor?.FullName}\n" +
                            $"Дата: {_appointment.AppointmentDate:dd.MM.yyyy}\n" +
                            $"Время: {_appointment.StartTime}";

            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrText, QRCodeGenerator.ECCLevel.Q);
                using (QRCode qrCode = new QRCode(qrCodeData))
                {
                    var bitmap = qrCode.GetGraphic(20);
                    var bitmapImage = BitmapToBitmapImage(bitmap);
                    qrCodeImage.Source = bitmapImage;
                }
            }
        }

        private BitmapImage BitmapToBitmapImage(System.Drawing.Bitmap bitmap)
        {
            using (MemoryStream memory = new MemoryStream())
            {
                bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Png);
                memory.Position = 0;
                BitmapImage bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memory;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                return bitmapImage;
            }
        }

        private void DisplayInfo()
        {
            patientText.Text = _appointment.Patient?.FullName;
            doctorText.Text = _appointment.Doctor?.FullName;
            dateText.Text = _appointment.AppointmentDate.ToString("dd.MM.yyyy");
            timeText.Text = _appointment.StartTime;
            cabinetText.Text = _appointment.Doctor?.CabinetNumber ?? "не указан";
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаём PrintDialog
                PrintDialog printDialog = new PrintDialog();

                // Показываем диалог выбора принтера
                if (printDialog.ShowDialog() == true)
                {
                    // Создаём контейнер для печати
                    var printGrid = CreatePrintDocument();

                    // Масштабируем под размер страницы
                    printGrid.Measure(new Size(printDialog.PrintableAreaWidth, printDialog.PrintableAreaHeight));
                    printGrid.Arrange(new Rect(new Point(0, 0), printGrid.DesiredSize));

                    // Печатаем
                    printDialog.PrintVisual(printGrid, "Талон на приём - Лякарня");

                    MessageBox.Show("Талон отправлен на печать!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка печати: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private StackPanel CreatePrintDocument()
        {
            // Создаём документ для печати
            var printPanel = new StackPanel
            {
                Width = 380,
                Margin = new Thickness(20),
                Background = Brushes.White
            };

            // Логотип
            printPanel.Children.Add(new TextBlock
            {
                Text = "🏥 ЛЯКАРНЯ",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(44, 83, 100)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5)
            });

            printPanel.Children.Add(new TextBlock
            {
                Text = "Учреждение здравоохранения",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(107, 165, 201)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 15)
            });

            // Разделитель
            printPanel.Children.Add(new Separator { Background = Brushes.LightGray, Margin = new Thickness(0, 5, 0, 10), Height = 1 });

            // Информация о записи
            var infoGrid = new Grid { Margin = new Thickness(0, 0, 0, 15) };
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddPrintRow(infoGrid, 0, "Пациент:", _appointment.Patient?.FullName);
            AddPrintRow(infoGrid, 1, "Врач:", _appointment.Doctor?.FullName);
            AddPrintRow(infoGrid, 2, "Дата:", _appointment.AppointmentDate.ToString("dd.MM.yyyy"));
            AddPrintRow(infoGrid, 3, "Время:", _appointment.StartTime);
            AddPrintRow(infoGrid, 4, "Кабинет:", _appointment.Doctor?.CabinetNumber ?? "не указан");

            printPanel.Children.Add(infoGrid);

            // Разделитель
            printPanel.Children.Add(new Separator { Background = Brushes.LightGray, Margin = new Thickness(0, 5, 0, 10), Height = 1 });

            // QR-код
            printPanel.Children.Add(new TextBlock
            {
                Text = "📱 QR-код для сканирования",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(107, 165, 201)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var qrImage = new Image
            {
                Source = qrCodeImage.Source,
                Width = 140,
                Height = 140,
                Margin = new Thickness(0, 0, 0, 5),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            printPanel.Children.Add(qrImage);

            // Примечание
            printPanel.Children.Add(new TextBlock
            {
                Text = "* При себе иметь документ, удостоверяющий личность",
                FontSize = 9,
                Foreground = Brushes.Gray,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 0)
            });

            return printPanel;
        }

        private void AddPrintRow(Grid grid, int row, string label, string value)
        {
            var labelBlock = new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(32, 58, 67)),
                Margin = new Thickness(0, 8, 0, 0)
            };
            Grid.SetRow(labelBlock, row);
            Grid.SetColumn(labelBlock, 0);
            grid.Children.Add(labelBlock);

            var valueBlock = new TextBlock
            {
                Text = value ?? "—",
                Foreground = new SolidColorBrush(Color.FromRgb(44, 83, 100)),
                Margin = new Thickness(0, 8, 0, 0)
            };
            Grid.SetRow(valueBlock, row);
            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(valueBlock);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}