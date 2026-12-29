using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class DoctorScheduleViewDialog : Window
    {
        private DataService _dataService;
        private int _doctorId;

        public DoctorScheduleViewDialog(DataService dataService, int doctorId)
        {
            InitializeComponent();
            _dataService = dataService;
            _doctorId = doctorId;

            Loaded += async (s, e) => await LoadSchedule();
        }

        private async System.Threading.Tasks.Task LoadSchedule()
        {
            try
            {
                var doctor = await _dataService.GetDoctorByIdAsync(_doctorId);
                if (doctor != null)
                {
                    TitleText.Text = $"📅 Расписание - {doctor.FullName}";
                }

                var schedules = await _dataService.GetDoctorSchedulesAsync(_doctorId);
                CreateScheduleControls(schedules);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки расписания: {ex.Message}", "Ошибка");
            }
        }

        private void CreateScheduleControls(List<DoctorSchedule> schedules)
        {
            schedulePanel.Children.Clear();

            var scheduleByDay = schedules.ToDictionary(s => s.DayOfWeek, s => s);

            var days = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
            };

            var dayNames = new Dictionary<DayOfWeek, string>
            {
                { DayOfWeek.Monday, "Понедельник" },
                { DayOfWeek.Tuesday, "Вторник" },
                { DayOfWeek.Wednesday, "Среда" },
                { DayOfWeek.Thursday, "Четверг" },
                { DayOfWeek.Friday, "Пятница" },
                { DayOfWeek.Saturday, "Суббота" },
                { DayOfWeek.Sunday, "Воскресенье" }
            };

            // Заголовки таблицы - на всю ширину окна
            var headerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(232, 240, 248)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 6)
            };

            var headerGrid = new Grid();
            // Распределяем всю доступную ширину
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) }); // День недели
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Работает
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Начало
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Конец

            var dayHeader = new TextBlock
            {
                Text = "День недели",
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dayHeader, 0);
            headerGrid.Children.Add(dayHeader);

            var workHeader = new TextBlock
            {
                Text = "Работает",
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(workHeader, 1);
            headerGrid.Children.Add(workHeader);

            var startHeader = new TextBlock
            {
                Text = "Начало",
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(startHeader, 2);
            headerGrid.Children.Add(startHeader);

            var endHeader = new TextBlock
            {
                Text = "Конец",
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(endHeader, 3);
            headerGrid.Children.Add(endHeader);

            headerBorder.Child = headerGrid;
            schedulePanel.Children.Add(headerBorder);

            // Строки для каждого дня - на всю ширину
            foreach (var day in days)
            {
                bool isWorking = scheduleByDay.ContainsKey(day);
                TimeSpan start = isWorking ? scheduleByDay[day].StartTime : TimeSpan.Zero;
                TimeSpan end = isWorking ? scheduleByDay[day].EndTime : TimeSpan.Zero;

                var border = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(245, 249, 252)),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8),
                    Margin = new Thickness(0, 0, 0, 3)
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) }); // День недели
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Работает
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Начало
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Конец

                var dayLabel = new TextBlock
                {
                    Text = dayNames[day],
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(44, 83, 100)),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(dayLabel, 0);
                grid.Children.Add(dayLabel);

                var checkBox = new CheckBox
                {
                    IsChecked = isWorking,
                    IsEnabled = false,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(checkBox, 1);
                grid.Children.Add(checkBox);

                var startBox = new TextBox
                {
                    Text = isWorking ? start.ToString(@"hh\:mm") : "—",
                    IsEnabled = false,
                    TextAlignment = TextAlignment.Center,
                    Height = 28,
                    Background = new SolidColorBrush(Color.FromRgb(240, 240, 240)),
                    BorderThickness = new Thickness(0),
                    FontSize = 12,
                    Width = 60,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(startBox, 2);
                grid.Children.Add(startBox);

                var endBox = new TextBox
                {
                    Text = isWorking ? end.ToString(@"hh\:mm") : "—",
                    IsEnabled = false,
                    TextAlignment = TextAlignment.Center,
                    Height = 28,
                    Background = new SolidColorBrush(Color.FromRgb(240, 240, 240)),
                    BorderThickness = new Thickness(0),
                    FontSize = 12,
                    Width = 60,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(endBox, 3);
                grid.Children.Add(endBox);

                border.Child = grid;
                schedulePanel.Children.Add(border);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}