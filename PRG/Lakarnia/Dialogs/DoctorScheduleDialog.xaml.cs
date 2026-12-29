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
    public partial class DoctorScheduleDialog : Window
    {
        private DataService _dataService;
        private int _doctorId;
        private Dictionary<DayOfWeek, Tuple<TimeSpan, TimeSpan>> _schedules;
        private List<ScheduleRowControl> _scheduleRows;

        public DoctorScheduleDialog(DataService dataService, int doctorId)
        {
            InitializeComponent();
            _dataService = dataService;
            _doctorId = doctorId;
            _scheduleRows = new List<ScheduleRowControl>();

            Loaded += async (s, e) => await LoadSchedule();
        }

        private async System.Threading.Tasks.Task LoadSchedule()
        {
            try
            {
                var schedules = await _dataService.GetDoctorSchedulesAsync(_doctorId);
                _schedules = schedules.ToDictionary(
                    s => s.DayOfWeek,
                    s => Tuple.Create(s.StartTime, s.EndTime)
                );

                CreateScheduleControls();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки расписания: {ex.Message}", "Ошибка");
            }
        }

        private void CreateScheduleControls()
        {
            schedulePanel.Children.Clear();
            _scheduleRows.Clear();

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

            // Заголовки
            var headerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(232, 240, 248)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });

            var dayHeader = new TextBlock
            {
                Text = "День недели",
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dayHeader, 0);
            headerGrid.Children.Add(dayHeader);

            var workHeader = new TextBlock
            {
                Text = "Работает",
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(workHeader, 1);
            headerGrid.Children.Add(workHeader);

            var startHeader = new TextBlock
            {
                Text = "Начало",
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(startHeader, 2);
            headerGrid.Children.Add(startHeader);

            var endHeader = new TextBlock
            {
                Text = "Конец",
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(endHeader, 3);
            headerGrid.Children.Add(endHeader);

            headerBorder.Child = headerGrid;
            schedulePanel.Children.Add(headerBorder);

            // Строки с днями
            foreach (var day in days)
            {
                var row = new ScheduleRowControl(day, dayNames[day], _schedules?.ContainsKey(day) == true);

                if (_schedules != null && _schedules.ContainsKey(day))
                {
                    row.SetStartTime(_schedules[day].Item1);
                    row.SetEndTime(_schedules[day].Item2);
                }

                _scheduleRows.Add(row);
                schedulePanel.Children.Add(row);
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var scheduleItems = new List<DoctorSchedule>();

                var days = new[]
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
                };

                for (int i = 0; i < _scheduleRows.Count; i++)
                {
                    var row = _scheduleRows[i];

                    if (row.IsChecked)
                    {
                        if (!row.TryGetTimes(out TimeSpan start, out TimeSpan end))
                        {
                            MessageBox.Show($"Неверный формат времени для {row.DayName}", "Ошибка");
                            return;
                        }

                        if (start >= end)
                        {
                            MessageBox.Show($"Время начала должно быть меньше времени окончания для {row.DayName}", "Ошибка");
                            return;
                        }

                        scheduleItems.Add(new DoctorSchedule
                        {
                            DoctorId = _doctorId,
                            DayOfWeek = days[i],
                            StartTime = start,
                            EndTime = end,
                            AppointmentDuration = 30
                        });
                    }
                }

                bool success = await _dataService.SaveDoctorSchedulesAsync(_doctorId, scheduleItems);
                if (success)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при сохранении расписания", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    // Отдельный класс для строки расписания (UserControl)
    public class ScheduleRowControl : Border
    {
        private CheckBox _checkBox;
        private TextBox _startBox;
        private TextBox _endBox;
        private string _dayName;

        public bool IsChecked => _checkBox.IsChecked == true;
        public string DayName => _dayName;

        public ScheduleRowControl(DayOfWeek day, string dayName, bool isChecked)
        {
            _dayName = dayName;

            Background = new SolidColorBrush(Color.FromRgb(245, 249, 252));
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(8);
            Margin = new Thickness(0, 0, 0, 6);  // Уменьшен отступ между строками

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });  // Уменьшено
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });

            var dayLabel = new TextBlock
            {
                Text = dayName,
                FontSize = 12,  // Уменьшен шрифт
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(44, 83, 100)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dayLabel, 0);
            grid.Children.Add(dayLabel);

            _checkBox = new CheckBox
            {
                IsChecked = isChecked,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Grid.SetColumn(_checkBox, 1);
            grid.Children.Add(_checkBox);

            _startBox = new TextBox
            {
                Width = 60,
                Text = "09:00",
                IsEnabled = isChecked,
                TextAlignment = TextAlignment.Center,
                Height = 28  // Уменьшена высота
            };
            Grid.SetColumn(_startBox, 2);
            grid.Children.Add(_startBox);

            _endBox = new TextBox
            {
                Width = 60,
                Text = "17:00",
                IsEnabled = isChecked,
                TextAlignment = TextAlignment.Center,
                Height = 28  // Уменьшена высота
            };
            Grid.SetColumn(_endBox, 3);
            grid.Children.Add(_endBox);

            _checkBox.Checked += (s, e) => { _startBox.IsEnabled = true; _endBox.IsEnabled = true; };
            _checkBox.Unchecked += (s, e) => { _startBox.IsEnabled = false; _endBox.IsEnabled = false; };

            Child = grid;
        }

        public void SetStartTime(TimeSpan time)
        {
            _startBox.Text = time.ToString(@"hh\:mm");
        }

        public void SetEndTime(TimeSpan time)
        {
            _endBox.Text = time.ToString(@"hh\:mm");
        }

        public bool TryGetTimes(out TimeSpan start, out TimeSpan end)
        {
            start = TimeSpan.Zero;
            end = TimeSpan.Zero;

            return TimeSpan.TryParse(_startBox.Text, out start) &&
                   TimeSpan.TryParse(_endBox.Text, out end);
        }
    }
}