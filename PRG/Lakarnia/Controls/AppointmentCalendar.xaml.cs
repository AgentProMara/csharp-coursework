using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lakarnia.Controls
{
    public partial class AppointmentCalendar : UserControl
    {
        // Стандартное событие с правильной сигнатурой
        public event EventHandler<DateTime> DateSelected;

        private DateTime _currentDate;
        private DateTime? _selectedDate;
        private HashSet<DateTime> _availableDates;
        private HashSet<DateTime> _fullyBookedDates;

        public DateTime? SelectedDate
        {
            get => _selectedDate;
            set
            {
                _selectedDate = value;
                if (value.HasValue)
                {
                    _currentDate = new DateTime(value.Value.Year, value.Value.Month, 1);
                    GenerateCalendar();
                }
            }
        }

        public AppointmentCalendar()
        {
            InitializeComponent();
            _currentDate = DateTime.Today;
            _availableDates = new HashSet<DateTime>();
            _fullyBookedDates = new HashSet<DateTime>();
            _selectedDate = null;
            GenerateCalendar();
        }

        public void SetAvailableDates(HashSet<DateTime> availableDates)
        {
            _availableDates = availableDates ?? new HashSet<DateTime>();
            GenerateCalendar();
        }

        public void SetFullyBookedDates(HashSet<DateTime> fullyBookedDates)
        {
            _fullyBookedDates = fullyBookedDates ?? new HashSet<DateTime>();
            GenerateCalendar();
        }

        public void SetCurrentMonth(DateTime date)
        {
            _currentDate = new DateTime(date.Year, date.Month, 1);
            GenerateCalendar();
        }

        private void GenerateCalendar()
        {
            daysGrid.Children.Clear();

            var firstDayOfMonth = new DateTime(_currentDate.Year, _currentDate.Month, 1);
            int daysInMonth = DateTime.DaysInMonth(_currentDate.Year, _currentDate.Month);

            int startOffset = ((int)firstDayOfMonth.DayOfWeek + 6) % 7;

            monthYearText.Text = GetMonthName(_currentDate.Month) + " " + _currentDate.Year;

            for (int i = startOffset - 1; i >= 0; i--)
            {
                var date = firstDayOfMonth.AddDays(-i - 1);
                CreateDayButton(date, true);
            }

            for (int day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(_currentDate.Year, _currentDate.Month, day);
                CreateDayButton(date, false);
            }

            int remainingCells = 42 - daysGrid.Children.Count;
            for (int day = 1; day <= remainingCells; day++)
            {
                var date = firstDayOfMonth.AddMonths(1).AddDays(day - 1);
                CreateDayButton(date, true);
            }
        }

        private void CreateDayButton(DateTime date, bool isOtherMonth)
        {
            var button = new Button
            {
                Content = date.Day.ToString(),
                Tag = date,
                Style = (Style)FindResource("CalendarDayButton"),
                IsEnabled = !isOtherMonth
            };

            bool isFullyBooked = _fullyBookedDates.Contains(date.Date);
            bool isAvailable = _availableDates.Contains(date.Date);

            // Определяем цвет и доступность
            if (isOtherMonth)
            {
                // Дни другого месяца - серые и неактивные
                button.Foreground = Brushes.LightGray;
                button.IsEnabled = false;
            }
            else if (isFullyBooked)
            {
                // Полностью занятые дни - красные с зачёркиванием, неактивные
                button.Foreground = Brushes.Red;
                button.IsEnabled = false;
                button.Content = new TextBlock
                {
                    Text = date.Day.ToString(),
                    TextDecorations = TextDecorations.Strikethrough,
                    Foreground = Brushes.Red
                };
            }
            else if (!isAvailable)
            {
                // Нерабочие дни - тусклые серые, неактивные
                button.Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180));
                button.Background = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                button.IsEnabled = false;
            }
            else
            {
                // Рабочие дни - активные, чёрный текст
                button.Foreground = Brushes.Black;
                button.Background = Brushes.Transparent;
                button.IsEnabled = true;
            }

            // Подсветка выбранной даты (только для активных дней)
            if (_selectedDate.HasValue && _selectedDate.Value.Date == date.Date && !isOtherMonth && isAvailable && !isFullyBooked)
            {
                button.Background = new SolidColorBrush(Color.FromRgb(44, 83, 100));
                button.Foreground = Brushes.White;
            }

            button.Click += (s, e) =>
            {
                if (isAvailable && !isOtherMonth && !isFullyBooked)
                {
                    _selectedDate = date;
                    DateSelected?.Invoke(this, date);
                    GenerateCalendar();
                }
            };

            daysGrid.Children.Add(button);
        }

        private string GetMonthName(int month)
        {
            string[] months = { "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
                                "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь" };
            return months[month - 1];
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _currentDate.AddMonths(-1);
            GenerateCalendar();
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _currentDate.AddMonths(1);
            GenerateCalendar();
        }
    }
}