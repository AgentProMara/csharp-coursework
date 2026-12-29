using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Lakarnia.Models;

namespace Lakarnia
{
    public partial class SplashScreen : Window
    {
        private string[] loadingMessages = new string[]
        {
            "Инициализация базы данных Лякарни...",
            "Загрузка медицинской конфигурации...",
            "Проверка подключения к системе...",
            "Загрузка модулей учреждения...",
            "Подготовка рабочего пространства...",
            "Лякарня готова к приёму пациентов!"
        };

        private DispatcherTimer _progressTimer;
        private int _currentPercent = 0;

        public SplashScreen()
        {
            InitializeComponent();
            Loaded += SplashScreen_Loaded;
        }

        private async void SplashScreen_Loaded(object sender, RoutedEventArgs e)
        {
            // Запускаем таймер для процентов
            StartProgressTimer();

            // Инициализация базы данных в фоне
            await Task.Run(() =>
            {
                try
                {
                    using (var context = new LakarniaContext())
                    {
                        context.Database.EnsureCreated();
                        DatabaseInitializer.EnsureDoctorScheduleTableExists(context);
                    }
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show($"Ошибка базы данных Лякарни: {ex.Message}", "Ошибка",
                                       MessageBoxButton.OK, MessageBoxImage.Error);
                    });
                }
            });

            // Ждём пока прогресс дойдёт до 100%
            while (_currentPercent < 100)
            {
                await Task.Delay(50);
            }

            await Task.Delay(300);

            // Открываем главное окно
            var mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }

        private void StartProgressTimer()
        {
            _progressTimer = new DispatcherTimer();
            _progressTimer.Interval = TimeSpan.FromMilliseconds(30);
            _progressTimer.Tick += (s, e) =>
            {
                if (_currentPercent < 100)
                {
                    _currentPercent++;

                    // Обновляем текстовый процент
                    if (progressText != null)
                        progressText.Text = $"{_currentPercent}%";

                    // Обновляем прогресс-бар
                    if (progressBar != null)
                        progressBar.Value = _currentPercent;

                    // Обновляем статусное сообщение
                    int messageIndex = _currentPercent * loadingMessages.Length / 100;
                    if (messageIndex < loadingMessages.Length && messageIndex >= 0)
                    {
                        if (statusText != null)
                            statusText.Text = loadingMessages[messageIndex];
                    }

                    // Когда дошли до 100%
                    if (_currentPercent == 100)
                    {
                        if (progressBar != null)
                            progressBar.Foreground = new System.Windows.Media.SolidColorBrush(
                                System.Windows.Media.Color.FromRgb(76, 175, 80));
                        if (statusText != null)
                            statusText.Text = "Лякарня готова к работе!";
                        _progressTimer.Stop();
                    }
                }
            };
            _progressTimer.Start();
        }
    }
}